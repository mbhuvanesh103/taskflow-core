using EnterpriseTaskManagement.Domain.Exceptions;

namespace EnterpriseTaskManagement.Application.Common.Security;

/// <summary>
/// Parses a closed Domain enum from the string sent by the API. Validation
/// already rejects unknown values, but the use cases parse defensively so a
/// handler can never apply an undefined state.
/// </summary>
public static class EnumValue
{
    public static TEnum Parse<TEnum>(string? value, string label)
        where TEnum : struct, Enum
    {
        if (!Enum.TryParse(value, ignoreCase: true, out TEnum parsed) || !Enum.IsDefined(parsed))
        {
            throw new DomainException($"{label} '{value}' is not a recognised value.");
        }

        return parsed;
    }
}
