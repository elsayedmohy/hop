using Hop.Application.Abstractions;
using Hop.Domain.Links;

namespace Hop.Infrastructure.Ids;

// TEMPORARY until Redis ranges. Random, so a clash is unlikely but possible.
internal sealed class RandomLinkIdGenerator : ILinkIdGenerator
{
    private const long Min = 56_800_235_584;
    private const long Max = 3_521_614_606_208;

    public ValueTask<LinkId> NextAsync(CancellationToken cancellationToken = default) =>
        ValueTask.FromResult(new LinkId(Random.Shared.NextInt64(Min, Max)));
}

// TEMPORARY until Sqids. Plain Base62.
internal sealed class Base62ShortCodeGenerator : IShortCodeGenerator
{
    private const string Alphabet = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz";

    public ShortCode Generate(LinkId id)
    {
        var chars = new Stack<char>();
        for (var n = id.Value; n > 0; n /= 62)
            chars.Push(Alphabet[(int)(n % 62)]);

        return ShortCode.Create(new string(chars.ToArray())).Value;
    }
}