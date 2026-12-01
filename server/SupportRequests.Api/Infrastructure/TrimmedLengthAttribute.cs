using System.ComponentModel.DataAnnotations;

namespace SupportRequests.Api.Infrastructure;

/// <summary>
/// Validates the length of a string after trimming. Null is considered valid
/// (combine with <see cref="RequiredAttribute"/> when the value is mandatory).
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter | AttributeTargets.Field)]
public sealed class TrimmedLengthAttribute(int minimumLength, int maximumLength) : ValidationAttribute
{
    public int MinimumLength { get; } = minimumLength;

    public int MaximumLength { get; } = maximumLength;

    public override bool IsValid(object? value)
    {
        if (value is null)
        {
            return true;
        }

        if (value is not string text)
        {
            return false;
        }

        var length = text.Trim().Length;
        return length >= MinimumLength && length <= MaximumLength;
    }
}
