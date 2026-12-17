namespace Hop.Domain.Links;


public readonly record struct LinkId
{
    public long Value { get; }

    public LinkId(long value)
    {
        if (value <= 0)
            throw new ArgumentOutOfRangeException(nameof(value), value, "LinkId must be positive.");
        Value = value;
    }

    public static implicit operator long(LinkId id) => id.Value;

    public override string ToString() => Value.ToString();
}