using Hop.Application.Common.Options;
using Hop.Application.Features.Links.Commands.CreateLink;
using Hop.Application.Tests.Fakes;
using Hop.Domain.Links;
using Hop.Domain.Users;
using Microsoft.Extensions.Options;

namespace Hop.Application.Tests.Links.CreateLink;

public class CreateLinkCommandHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);
    private static readonly UserId Owner = new(Guid.Parse("0193d5a0-0000-7000-8000-000000000001"));

    private readonly InMemoryLinkRepository _links = new();
    private readonly SequentialLinkIdGenerator _ids = new(start: 1000);
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly FakeCurrentUser _user = new(Owner);

    private CreateLinkCommandHandler Handler() => new(
        _links, _ids, new FakeShortCodeGenerator(), _unitOfWork, _user,
        new FixedTimeProvider(Now),
        Options.Create(new ShortLinkOptions { ShortDomain = "https://hop.test/" }));

    private Task<Domain.Common.Result<CreateLinkResponse>> Send(CreateLinkCommand command) =>
        Handler().Handle(command, CancellationToken.None);

    [Fact]
    public async Task Valid_url_creates_link_with_generated_code()
    {
        var result = await Send(new CreateLinkCommand("https://example.com/a?b=1"));

        Assert.True(result.IsSuccess);
        var response = result.Value;
        Assert.Equal(1000, response.Id);
        Assert.Equal("gen1000", response.Code);
        Assert.Equal("https://hop.test/gen1000", response.ShortUrl);
        Assert.Equal("https://example.com/a?b=1", response.LongUrl);
        Assert.Equal(Now, response.CreatedAt);

        var saved = Assert.Single(_links.Added);
        Assert.Equal(Owner, saved.OwnerId);
        Assert.False(saved.IsCustomAlias);
        Assert.Equal(1, _unitOfWork.SaveCalls);
    }

    [Fact]
    public async Task Anonymous_user_can_create_link_without_alias()
    {
        _user.UserId = null;

        var result = await Send(new CreateLinkCommand("https://example.com"));

        Assert.True(result.IsSuccess);
        Assert.Null(Assert.Single(_links.Added).OwnerId);
    }

    [Fact]
    public async Task Invalid_url_fails_and_saves_nothing()
    {
        var result = await Send(new CreateLinkCommand("javascript:alert(1)"));

        Assert.Equal(LinkErrors.UrlSchemeNotAllowed, result.Error);
        AssertNothingHappened();
    }

    [Fact]
    public async Task Free_alias_is_used_as_the_code()
    {
        var result = await Send(new CreateLinkCommand("https://example.com", "my-alias"));

        Assert.True(result.IsSuccess);
        Assert.Equal("my-alias", result.Value.Code);
        Assert.Equal("https://hop.test/my-alias", result.Value.ShortUrl);
        Assert.True(Assert.Single(_links.Added).IsCustomAlias);
    }

    [Fact]
    public async Task Taken_alias_fails_with_conflict_and_uses_no_id()
    {
        _links.ExistingCodes.Add("my-alias");

        var result = await Send(new CreateLinkCommand("https://example.com", "my-alias"));

        Assert.Equal(LinkErrors.AliasTaken, result.Error);
        Assert.Equal(Domain.Common.ErrorType.Conflict, result.Error.Type);
        AssertNothingHappened();
    }

    [Fact]
    public async Task Alias_is_case_sensitive()
    {
        _links.ExistingCodes.Add("My-Alias");

        var result = await Send(new CreateLinkCommand("https://example.com", "my-alias"));

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task Anonymous_user_cannot_choose_alias()
    {
        _user.UserId = null;

        var result = await Send(new CreateLinkCommand("https://example.com", "my-alias"));

        Assert.Equal(LinkErrors.AliasRequiresOwner, result.Error);
        AssertNothingHappened();
    }

    [Fact]
    public async Task Expiry_in_past_fails_and_saves_nothing()
    {
        var result = await Send(new CreateLinkCommand("https://example.com", null, Now.AddMinutes(-1)));

        Assert.Equal(LinkErrors.ExpiryInPast, result.Error);
        Assert.Empty(_links.Added);
        Assert.Equal(0, _unitOfWork.SaveCalls);
    }

    [Fact]
    public async Task Future_expiry_is_kept()
    {
        var result = await Send(new CreateLinkCommand("https://example.com", null, Now.AddDays(30)));

        Assert.Equal(Now.AddDays(30), result.Value.ExpiresAt);
    }

    [Fact]
    public async Task Each_link_gets_a_new_id_and_code()
    {
        var first = await Send(new CreateLinkCommand("https://example.com/1"));
        var second = await Send(new CreateLinkCommand("https://example.com/2"));

        Assert.NotEqual(first.Value.Code, second.Value.Code);
        Assert.Equal(2, _unitOfWork.SaveCalls);
    }

    [Fact]
    public async Task Created_link_raises_LinkCreated()
    {
        await Send(new CreateLinkCommand("https://example.com"));

        var link = Assert.Single(_links.Added);
        Assert.IsType<Domain.Links.Events.LinkCreated>(Assert.Single(link.DomainEvents));
    }

    private void AssertNothingHappened()
    {
        Assert.Empty(_links.Added);
        Assert.Equal(0, _ids.Calls);
        Assert.Equal(0, _unitOfWork.SaveCalls);
    }
}
