using Hop.Domain.Common;

namespace Hop.Application.Common.Errors;

public sealed record FieldError(string Field, string Message, string Code);

public sealed record ValidationError(IReadOnlyList<FieldError> Errors)
    : Error("Validation.Failed", "One or more validation errors occurred.", ErrorType.Validation)
{
    public IDictionary<string, string[]> ToDictionary() =>
        Errors.GroupBy(e => e.Field)
              .ToDictionary(g => g.Key, g => g.Select(e => e.Message).Distinct().ToArray());

    public bool Equals(ValidationError? other) =>
        other is not null && base.Equals(other) && Errors.SequenceEqual(other.Errors);

    public override int GetHashCode() => HashCode.Combine(base.GetHashCode(), Errors.Count);
}
