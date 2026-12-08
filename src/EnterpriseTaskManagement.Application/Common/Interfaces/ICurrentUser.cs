namespace EnterpriseTaskManagement.Application.Common.Interfaces;

/// <summary>
/// Read-only view of the authenticated caller for infrastructure concerns such
/// as audit stamping. Implementations derive the identity from the validated
/// request principal, never from a request body.
/// </summary>
public interface ICurrentUser
{
    /// <summary>Stable public identifier carried by the access token, if any.</summary>
    Guid? PublicId { get; }

    /// <summary>Display name carried by the access token, if any.</summary>
    string? Name { get; }
}
