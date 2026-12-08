using System;

namespace EnterpriseTaskManagement.Domain.Exceptions;

/// <summary>
/// Base exception for domain layer errors.
/// </summary>
public class DomainException : Exception
{
    public DomainException(string message) : base(message) { }
}
