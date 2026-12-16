using FluentValidation;

namespace GigLog.Application.Common;

internal static class TextRules
{
    /// <summary>Rejects the null character, which is valid in JSON but cannot be stored in a PostgreSQL text column.</summary>
    public static IRuleBuilderOptions<T, string?> WithoutNullCharacters<T>(this IRuleBuilder<T, string?> rule) =>
        rule.Must(text => text is null || !text.Contains('\0', StringComparison.Ordinal))
            .WithMessage("'{PropertyName}' must not contain null characters.");
}
