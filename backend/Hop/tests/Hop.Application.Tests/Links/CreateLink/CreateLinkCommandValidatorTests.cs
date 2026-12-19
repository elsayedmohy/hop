using Hop.Application.Features.Links.Commands.CreateLink;
using Hop.Application.Tests.Fakes;

namespace Hop.Application.Tests.Links.CreateLink;

public class CreateLinkCommandValidatorTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);
    private readonly CreateLinkCommandValidator _validator = new(new FixedTimeProvider(Now));

    private IReadOnlyList<string> ErrorCodes(CreateLinkCommand command) =>
        _validator.Validate(command).Errors.Select(e => e.ErrorCode).ToList();

    [Fact]
    public void Minimal_valid_command_passes()
    {
        Assert.Empty(ErrorCodes(new CreateLinkCommand("https://example.com")));
    }

    [Fact]
    public void Full_valid_command_passes()
    {
        Assert.Empty(ErrorCodes(new CreateLinkCommand("https://example.com", "my-alias_1", Now.AddDays(1))));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Empty_url_fails(string url)
    {
        Assert.Contains("LongUrl.Required", ErrorCodes(new CreateLinkCommand(url)));
    }

    [Fact]
    public void Url_over_2048_characters_fails()
    {
        var url = "https://example.com/" + new string('a', 2048);

        Assert.Contains("LongUrl.TooLong", ErrorCodes(new CreateLinkCommand(url)));
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("abcdefghijklmnopq")]
    public void Alias_with_wrong_length_fails(string alias)
    {
        Assert.Contains("CustomAlias.Length", ErrorCodes(new CreateLinkCommand("https://example.com", alias)));
    }

    [Theory]
    [InlineData("has space")]
    [InlineData("slash/no")]
    [InlineData("مرحبا12")]
    public void Alias_with_bad_characters_fails(string alias)
    {
        Assert.Contains("CustomAlias.Characters", ErrorCodes(new CreateLinkCommand("https://example.com", alias)));
    }

    [Theory]
    [InlineData("admin")]
    [InlineData("HEALTH")]   // reserved words are case-insensitive
    [InlineData("login")]
    public void Reserved_alias_fails(string alias)
    {
        Assert.Contains("CustomAlias.Reserved", ErrorCodes(new CreateLinkCommand("https://example.com", alias)));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Missing_alias_is_not_validated(string? alias)
    {
        Assert.Empty(ErrorCodes(new CreateLinkCommand("https://example.com", alias)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-60)]
    public void Expiry_not_in_future_fails(int minutes)
    {
        Assert.Contains("ExpiresAt.Past", ErrorCodes(new CreateLinkCommand("https://example.com", null, Now.AddMinutes(minutes))));
    }

    [Fact]
    public void All_problems_are_reported_together()
    {
        var codes = ErrorCodes(new CreateLinkCommand("", "a b", Now.AddDays(-1)));

        Assert.Contains("LongUrl.Required", codes);
        Assert.Contains("CustomAlias.Characters", codes);
        Assert.Contains("ExpiresAt.Past", codes);
    }
}
