using System.ComponentModel.DataAnnotations;

namespace TaskTracker.Api.Validation;

// Limits how many tags a request may carry and how long each one may be.
[AttributeUsage(AttributeTargets.Property)]
public sealed class TagListAttribute : ValidationAttribute
{
    public const int MaxCount = 10;
    public const int MaxLength = 24;

    protected override ValidationResult? IsValid(object? value, ValidationContext context)
    {
        // The elements are nullable here because JSON such as ["a", null] can still contain null.
        if (value is not IReadOnlyCollection<string?> tags)
        {
            return ValidationResult.Success;
        }

        if (tags.Count > MaxCount)
        {
            return new ValidationResult($"At most {MaxCount} tags are allowed.", [context.MemberName!]);
        }

        return tags.Any(t => string.IsNullOrWhiteSpace(t) || t.Trim().Length > MaxLength)
            ? new ValidationResult($"Each tag must have 1 to {MaxLength} characters.", [context.MemberName!])
            : ValidationResult.Success;
    }

    // Tags are stored trimmed, in lower case and without duplicates, so "Docs" and "docs" are the same tag.
    public static List<string> Normalize(IEnumerable<string>? tags) =>
        (tags ?? []).Select(t => t.Trim().ToLowerInvariant()).Distinct().ToList();
}
