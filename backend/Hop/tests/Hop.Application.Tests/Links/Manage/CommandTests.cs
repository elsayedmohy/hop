using Hop.Application.Features.Links.Commands.DeleteLink;
using Hop.Application.Features.Links.Commands.UpdateLink;
using Hop.Domain.Links;
using Hop.Domain.Links.Events;

namespace Hop.Application.Tests.Links.Manage;

public class UpdateLinkCommandHandlerTests : LinkTestBase
{
    private UpdateLinkCommandHandler Handler() => new(Links, UnitOfWork, User, Clock);

    private Task<Domain.Common.Result> Send(UpdateLinkCommand c) => Handler().Handle(c, CancellationToken.None);

    [Fact]
    public async Task Changes_target_and_saves_once()
    {
        var link = Seed(1);

        var result = await Send(new UpdateLinkCommand(1, LongUrl: "https://new.example.com/x"));

        Assert.True(result.IsSuccess);
        Assert.Equal("https://new.example.com/x", link.Target.Value);
        Assert.IsType<LinkTargetChanged>(Assert.Single(link.DomainEvents));
        Assert.Equal(1, UnitOfWork.SaveCalls);
    }

    [Fact]
    public async Task Sets_and_removes_expiry()
    {
        var link = Seed(1);

        await Send(new UpdateLinkCommand(1, ExpiresAt: Now.AddDays(3)));
        Assert.Equal(Now.AddDays(3), link.ExpiresAt);

        await Send(new UpdateLinkCommand(1, RemoveExpiry: true));
        Assert.Null(link.ExpiresAt);
    }

    [Fact]
    public async Task Disables_and_enables()
    {
        var link = Seed(1);

        await Send(new UpdateLinkCommand(1, IsActive: false));
        Assert.False(link.IsActive);

        await Send(new UpdateLinkCommand(1, IsActive: true));
        Assert.True(link.IsActive);
    }

    [Fact]
    public async Task Several_fields_change_together()
    {
        var link = Seed(1);

        await Send(new UpdateLinkCommand(1, LongUrl: "https://new.example.com", ExpiresAt: Now.AddDays(1), IsActive: false));

        Assert.Equal(3, link.DomainEvents.Count);
        Assert.Equal(1, UnitOfWork.SaveCalls);
    }

    [Fact]
    public async Task Same_values_again_do_not_save()
    {
        Seed(1, url: "https://example.com/same");

        var result = await Send(new UpdateLinkCommand(1, LongUrl: "https://example.com/same", IsActive: true));

        Assert.True(result.IsSuccess);
        Assert.Equal(0, UnitOfWork.SaveCalls);
    }

    [Fact]
    public async Task Invalid_url_fails_and_changes_nothing()
    {
        var link = Seed(1);

        var result = await Send(new UpdateLinkCommand(1, LongUrl: "javascript:alert(1)"));

        Assert.Equal(LinkErrors.UrlSchemeNotAllowed, result.Error);
        Assert.Equal("https://example.com/1", link.Target.Value);
        Assert.Equal(0, UnitOfWork.SaveCalls);
    }

    [Fact]
    public async Task Someone_elses_link_is_not_found_and_unchanged()
    {
        var link = Seed(1, owner: Stranger);

        var result = await Send(new UpdateLinkCommand(1, IsActive: false));

        Assert.Equal(LinkErrors.NotFound, result.Error);
        Assert.True(link.IsActive);
    }

    [Fact]
    public async Task Anonymous_caller_must_sign_in()
    {
        User.UserId = null;

        Assert.Equal(LinkErrors.SignInRequired, (await Send(new UpdateLinkCommand(1, IsActive: false))).Error);
    }
}

public class UpdateLinkCommandValidatorTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);

    private static IReadOnlyList<string> Codes(UpdateLinkCommand c) =>
        new UpdateLinkCommandValidator(new Fakes.FixedTimeProvider(Now)).Validate(c).Errors.Select(e => e.ErrorCode).ToList();

    [Fact]
    public void Empty_update_fails() => Assert.Contains("Update.Empty", Codes(new UpdateLinkCommand(1)));

    [Fact]
    public void Single_field_is_enough() => Assert.Empty(Codes(new UpdateLinkCommand(1, IsActive: false)));

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void Blank_url_fails(string url) => Assert.Contains("LongUrl.Required", Codes(new UpdateLinkCommand(1, LongUrl: url)));

    [Fact]
    public void Past_expiry_fails() => Assert.Contains("ExpiresAt.Past", Codes(new UpdateLinkCommand(1, ExpiresAt: Now.AddMinutes(-1))));

    [Fact]
    public void Setting_and_removing_expiry_together_fails() =>
        Assert.Contains("Expiry.Conflict", Codes(new UpdateLinkCommand(1, ExpiresAt: Now.AddDays(1), RemoveExpiry: true)));
}

public class DeleteLinkCommandHandlerTests : LinkTestBase
{
    private DeleteLinkCommandHandler Handler() => new(Links, UnitOfWork, User, Clock);

    [Fact]
    public async Task Deletes_own_link_and_raises_LinkDeleted()
    {
        var link = Seed(1);

        var result = await Handler().Handle(new DeleteLinkCommand(1), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Contains(link, Links.Removed);
        Assert.IsType<LinkDeleted>(Assert.Single(link.DomainEvents));
        Assert.Equal(1, UnitOfWork.SaveCalls);
        Assert.Null(await Links.GetByIdAsync(new LinkId(1)));
    }

    [Fact]
    public async Task Someone_elses_link_is_not_found_and_kept()
    {
        var link = Seed(1, owner: Stranger);

        var result = await Handler().Handle(new DeleteLinkCommand(1), CancellationToken.None);

        Assert.Equal(LinkErrors.NotFound, result.Error);
        Assert.Empty(Links.Removed);
        Assert.Equal(0, UnitOfWork.SaveCalls);
    }

    [Fact]
    public async Task Deleting_twice_is_not_found_the_second_time()
    {
        Seed(1);

        await Handler().Handle(new DeleteLinkCommand(1), CancellationToken.None);
        var again = await Handler().Handle(new DeleteLinkCommand(1), CancellationToken.None);

        Assert.Equal(LinkErrors.NotFound, again.Error);
    }

    [Fact]
    public async Task Anonymous_caller_must_sign_in()
    {
        User.UserId = null;

        Assert.Equal(LinkErrors.SignInRequired, (await Handler().Handle(new DeleteLinkCommand(1), CancellationToken.None)).Error);
    }
}
