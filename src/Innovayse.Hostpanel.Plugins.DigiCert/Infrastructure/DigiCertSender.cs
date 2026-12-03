using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Http;
using Innovayse.Hostpanel.Plugins.DigiCert.Domain;
using Innovayse.Hostpanel.Plugins.DigiCert.Domain.Enums;
using Innovayse.Hostpanel.Plugins.DigiCert.Domain.Exceptions;
using Innovayse.Hostpanel.Plugins.DigiCert.Infrastructure.Configuration;
using Innovayse.Hostpanel.Plugins.DigiCert.Infrastructure.Dtos;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.DigiCert.Infrastructure;

/// <summary>
/// Sends one call on the client the host's transport provides and reads its answer within <see cref="DigiCertLimits"/>,
/// which <see cref="PluginHttp"/> keeps. A success is the body the caller asked for. An error answer is decided from its
/// HTTP status and the first <c>errors[].code</c> of its body alone (<see cref="DigiCertErrors.Classify"/>): a clear,
/// final refusal comes back as a failure; everything else (a rate limit, a server error, an error without CertCentral's
/// body, a redirect, an answer from another address, a body that is too large or too slow, an API that cannot be reached)
/// is thrown as a <see cref="DigiCertApiException"/> with a kind and no inner exception. It logs the label of the call,
/// the HTTP status and the error code, never the key, the request body or CertCentral's message.
/// </summary>
internal sealed class DigiCertSender
{
    /// <summary>The media type of the JSON the plugin sends and reads.</summary>
    private const string JsonMediaType = "application/json";

    /// <summary>The longest error code the plugin accepts, in characters.</summary>
    private const int MaxCodeLength = 64;

    /// <summary>The client from the host's transport; the host owns its connection pool.</summary>
    private readonly HttpClient _client;

    /// <summary>Sends a request under a deadline and reads a body up to a limit.</summary>
    private readonly PluginHttp _http;

    /// <summary>Where the API answers and the key requests carry.</summary>
    private readonly DigiCertEndpoint _endpoint;

    /// <summary>Structured logger; it never receives the key, a body or CertCentral's message.</summary>
    private readonly ILogger _logger;

    /// <summary>How much of an answer is read and for how long.</summary>
    private readonly DigiCertLimits _limits;

    /// <summary>Initializes the sender.</summary>
    /// <param name="http">The client created by the host's transport for this operation.</param>
    /// <param name="endpoint">Where the API answers and the key.</param>
    /// <param name="logger">Structured logger.</param>
    /// <param name="limits">How much of an answer is read and for how long.</param>
    /// <param name="time">The clock the deadline of a call is measured on.</param>
    public DigiCertSender(HttpClient http, DigiCertEndpoint endpoint, ILogger logger, DigiCertLimits limits, TimeProvider time)
    {
        _client = http;
        _http = new PluginHttp(time);
        _endpoint = endpoint;
        _logger = logger;
        _limits = limits;
    }

    /// <summary>Sends a call and reads the JSON it answers.</summary>
    /// <typeparam name="TWire">The shape of the answer.</typeparam>
    /// <param name="call">The call.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The answer, or a clear, final failure.</returns>
    /// <exception cref="DigiCertApiException">The outcome is unknown.</exception>
    public async Task<DigiCertResult<TWire>> SendAsync<TWire>(DigiCertCall call, CancellationToken ct)
        where TWire : class
    {
        var exchange = await ExchangeAsync(call, ct);
        return exchange.Value is { } reply
            ? DigiCertResult<TWire>.Accept(Read<TWire>(call, reply))
            : DigiCertResult<TWire>.Fail(Unwrap(exchange.Failure));
    }

    /// <summary>Sends a call and answers the raw successful reply.</summary>
    /// <param name="call">The call.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The reply, or a clear, final failure.</returns>
    /// <exception cref="DigiCertApiException">The outcome is unknown.</exception>
    public Task<DigiCertResult<DigiCertReply>> SendForReplyAsync(DigiCertCall call, CancellationToken ct)
    {
        return ExchangeAsync(call, ct);
    }

    /// <summary>Unwraps the failure of an exchange without a reply.</summary>
    /// <param name="failure">The failure.</param>
    /// <returns>The failure.</returns>
    /// <exception cref="InvalidOperationException">The exchange has neither.</exception>
    private static DigiCertFailure Unwrap(DigiCertFailure? failure)
    {
        return failure ?? throw new InvalidOperationException("An exchange without a reply carries a failure.");
    }

    /// <summary>Reads the first error code of an error body.</summary>
    /// <param name="text">The body, which may be anything: a proxy can answer in its own words.</param>
    /// <returns>The code, or <see langword="null"/> when the body is not CertCentral's error shape.</returns>
    private static string? ReadErrorCode(string text)
    {
        try
        {
            var code = JsonSerializer.Deserialize<DigiCertErrorsWire>(text, DigiCertJson.Options)?.Errors?.FirstOrDefault()?.Code;
            // Only a code in CertCentral's own vocabulary (lower case words joined by "_" and "|") counts, so free text
            // from a proxy can neither steer the classification nor reach a log line.
            return code is { Length: > 0 and <= MaxCodeLength } && code.All(IsCodeCharacter) ? code : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>Tells whether a character may appear in an error code: a lower case ASCII letter, a digit, <c>_</c> or <c>|</c>.</summary>
    /// <param name="character">The character.</param>
    /// <returns><see langword="true"/> for a character of the code vocabulary.</returns>
    private static bool IsCodeCharacter(char character)
    {
        return char.IsAsciiLetterLower(character) || char.IsAsciiDigit(character) || character is '_' or '|';
    }

    /// <summary>Reads the JSON of a successful answer.</summary>
    /// <typeparam name="TWire">The shape of the answer.</typeparam>
    /// <param name="call">The call it answers.</param>
    /// <param name="reply">The answer.</param>
    /// <returns>The deserialized answer.</returns>
    /// <exception cref="DigiCertApiException">The body is not the expected JSON.</exception>
    private static TWire Read<TWire>(DigiCertCall call, DigiCertReply reply)
        where TWire : class
    {
        try
        {
            return JsonSerializer.Deserialize<TWire>(reply.Text, DigiCertJson.Options)
                ?? throw new DigiCertApiException(DigiCertApiFailureKind.Unexpected, call.Operation, reply.Status, "the answer is empty");
        }
        catch (JsonException)
        {
            throw new DigiCertApiException(DigiCertApiFailureKind.Unexpected, call.Operation, reply.Status, "the answer is not the expected JSON");
        }
    }

    /// <summary>Turns a fault of the HTTP helper into the plugin's exception. The one place the faults are mapped.</summary>
    /// <param name="call">The call.</param>
    /// <param name="status">The HTTP status, or <see langword="null"/> when no answer had arrived.</param>
    /// <param name="exception">The fault; it holds no address, and nothing of it is logged.</param>
    /// <returns>The exception to throw.</returns>
    private static DigiCertApiException Translate(DigiCertCall call, HttpStatusCode? status, PluginHttpException exception)
    {
        return exception.Fault switch
        {
            PluginHttpFault.TooLarge => Unexpected(call, status, "the answer is larger than the plugin reads"),
            PluginHttpFault.UnexpectedHost => Unexpected(call, status, "the answer did not come from the API address"),
            PluginHttpFault.TimedOut => new DigiCertApiException(DigiCertApiFailureKind.TimedOut, call.Operation, "CertCentral did not answer within the deadline"),
            PluginHttpFault.Transport => new DigiCertApiException(DigiCertApiFailureKind.Unreachable, call.Operation, "CertCentral could not be reached"),
            _ => throw new InvalidOperationException("Unknown HTTP fault."),
        };
    }

    /// <summary>Builds the exception for a fault that concerns an answer, naming its HTTP status when there is one.</summary>
    /// <param name="call">The call.</param>
    /// <param name="status">The HTTP status, or <see langword="null"/>.</param>
    /// <param name="problem">The short problem.</param>
    /// <returns>The exception.</returns>
    private static DigiCertApiException Unexpected(DigiCertCall call, HttpStatusCode? status, string problem)
    {
        return status is { } code
            ? new DigiCertApiException(DigiCertApiFailureKind.Unexpected, call.Operation, code, problem)
            : new DigiCertApiException(DigiCertApiFailureKind.Unexpected, call.Operation, problem);
    }

    /// <summary>Sends a call and reads the whole answer within the limits.</summary>
    /// <param name="call">The call.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The reply of a success, or a clear, final failure.</returns>
    /// <exception cref="DigiCertApiException">The outcome is unknown.</exception>
    private async Task<DigiCertResult<DigiCertReply>> ExchangeAsync(DigiCertCall call, CancellationToken ct)
    {
        using var message = BuildMessage(call);
        HttpResponseMessage response;
        try
        {
            response = await _http.SendAsync(_client, message, _limits.Deadline, ct);
        }
        catch (PluginHttpException exception)
        {
            throw Translate(call, null, exception);
        }

        using (response)
        {
            try
            {
                RequireApiAnswer(call, response);
                var bytes = await _http.ReadBoundedAsync(response, _limits.MaxBodyBytes, _limits.Deadline, ct);
                return Classify(call, response.StatusCode, Encoding.UTF8.GetString(bytes));
            }
            catch (PluginHttpException exception)
            {
                throw Translate(call, response.StatusCode, exception);
            }
        }
    }

    /// <summary>Refuses a redirect and an answer from another address; the host's transport may follow redirects.</summary>
    /// <param name="call">The call it answers.</param>
    /// <param name="response">The answer, whose headers have been read.</param>
    /// <exception cref="DigiCertApiException">The answer is a redirect.</exception>
    /// <exception cref="PluginHttpException">The answer came from another address.</exception>
    private void RequireApiAnswer(DigiCertCall call, HttpResponseMessage response)
    {
        if (response.StatusCode is >= HttpStatusCode.MultipleChoices and < HttpStatusCode.BadRequest)
        {
            throw new DigiCertApiException(DigiCertApiFailureKind.Unexpected, call.Operation, response.StatusCode, "CertCentral answered with a redirect");
        }

        PluginHttp.EnsureFinalHost(response, _endpoint.BaseAddress);
    }

    /// <summary>Classifies an answer: a success, a clear and final failure, or an unknown outcome.</summary>
    /// <param name="call">The call it answers.</param>
    /// <param name="status">The HTTP status.</param>
    /// <param name="text">The body.</param>
    /// <returns>The reply of a success, or a clear, final failure.</returns>
    /// <exception cref="DigiCertApiException">The answer is not a clear failure.</exception>
    private DigiCertResult<DigiCertReply> Classify(DigiCertCall call, HttpStatusCode status, string text)
    {
        if ((int)status is >= 200 and < 300)
        {
            return DigiCertResult<DigiCertReply>.Accept(new DigiCertReply(status, text));
        }

        if (DigiCertErrors.Classify(status, ReadErrorCode(text)) is { } failure)
        {
            _logger.LogWarning("DigiCert {Operation} answered HTTP {Status} with code {Code}.", call.Operation, (int)status, failure.Code);
            return DigiCertResult<DigiCertReply>.Fail(failure);
        }

        throw new DigiCertApiException(DigiCertErrors.KindOf(status), call.Operation, status, "unexpected answer");
    }

    /// <summary>Builds the request of a call, carrying the key.</summary>
    /// <param name="call">The call.</param>
    /// <returns>The request.</returns>
    private HttpRequestMessage BuildMessage(DigiCertCall call)
    {
        var message = new HttpRequestMessage(call.Method, _endpoint.Resolve(call.Path, []));
        _endpoint.Sign(message);
        if (call.ExpectsJson)
        {
            message.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue(JsonMediaType));
        }

        if (call.Body is { } body)
        {
            message.Content = new StringContent(body, Encoding.UTF8, JsonMediaType);
        }

        return message;
    }
}
