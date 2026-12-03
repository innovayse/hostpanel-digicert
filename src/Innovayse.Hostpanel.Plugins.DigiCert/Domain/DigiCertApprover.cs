namespace Innovayse.Hostpanel.Plugins.DigiCert.Domain;

/// <summary>The approver address chosen for one name of an e-mail validated order. Personal data: it prints masked.</summary>
/// <param name="Name">The common name or SAN the address approves.</param>
/// <param name="Email">The approver address.</param>
public sealed record DigiCertApprover(string Name, string Email)
{
    /// <summary>Describes the approver without its address.</summary>
    /// <returns>The description.</returns>
    public override string ToString()
    {
        return $"DigiCertApprover {{ Name = {Name}, Email = *** }}";
    }
}
