using Hop.Domain.Links;
using Hop.Domain.Links.Events;
using static Hop.Domain.Tests.TestData;

namespace Hop.Domain.Tests.Links;

public class LinkTests
{
    // ---------- Create ----------

    [Fact]
    public void Create_with_valid_data_succeeds_and_is_active()
    {
        var result = Link.Create(new LinkId(1), Code(), Url(), Owner, false, Now.AddDays(7), Now);

        Assert.True(result.IsSuccess);
        var link = result.Value;
        Assert.Equal(new LinkId(1), link.Id);
        Assert.True(link.IsActive);
        Assert.Equal(Now, link.CreatedAt);
        Assert.Equal(Now.AddDays(7), link.ExpiresAt);
        Assert.Equal(Owner, link.OwnerId);
    }

    [Fact]
    public void Create_raises_LinkCreated()
    {
        var link = Link.Create(new LinkId(1), Code(), Url(), Owner, false, null, Now).Value;

        var e = Assert.IsType<LinkCreated>(Assert.Single(link.DomainEvents));
        Assert.Equal(new LinkId(1), e.LinkId);
        Assert.Equal(Code(), e.Code);
        Assert.Equal(Now, e.OccurredAt);
    }

    [Fact]
    public void Create_anonymous_link_without_owner_succeeds()
    {
        var result = Link.Create(new LinkId(1), Code(), Url(), owner: null, isCustomAlias: false, null, Now);

        Assert.True(result.IsSuccess);
        Assert.Null(result.Value.OwnerId);
    }

    [Theory]
    [InlineData(0)]     // expiring exactly now counts as past
    [InlineData(-1)]
    public void Create_with_expiry_not_in_future_fails(int minutes)
    {
        var result = Link.Create(new LinkId(1), Code(), Url(), Owner, false, Now.AddMinutes(minutes), Now);

        Assert.True(result.IsFailure);
        Assert.Equal(LinkErrors.ExpiryInPast, result.Error);
    }

    [Fact]
    public void Create_custom_alias_without_owner_fails()
    {
        var result = Link.Create(new LinkId(1), Code("my-alias"), Url(), owner: null, isCustomAlias: true, null, Now);

        Assert.True(result.IsFailure);
        Assert.Equal(LinkErrors.AliasRequiresOwner, result.Error);
    }

    // ---------- CanRedirect / IsExpired ----------

    [Fact]
    public void Active_link_without_expiry_can_redirect()
    {
        Assert.True(NewLink().CanRedirect(Now.AddYears(10)));
    }

    [Fact]
    public void Link_can_redirect_until_expiry_but_not_at_or_after_it()
    {
        var link = NewLink(expiresAt: Now.AddHours(1));

        Assert.True(link.CanRedirect(Now.AddMinutes(59)));
        Assert.False(link.CanRedirect(Now.AddHours(1)));
        Assert.True(link.IsExpired(Now.AddHours(2)));
    }

    [Fact]
    public void Disabled_link_cannot_redirect()
    {
        var link = NewLink();
        link.Disable(Now);

        Assert.False(link.CanRedirect(Now));
    }

    // ---------- SetExpiry ----------

    [Fact]
    public void SetExpiry_in_future_updates_and_raises_event()
    {
        var link = NewLink();

        var result = link.SetExpiry(Now.AddDays(1), Now);

        Assert.True(result.IsSuccess);
        Assert.Equal(Now.AddDays(1), link.ExpiresAt);
        var e = Assert.IsType<LinkExpiryChanged>(Assert.Single(link.DomainEvents));
        Assert.Equal(Now.AddDays(1), e.ExpiresAt);
    }

    [Fact]
    public void SetExpiry_in_past_fails_and_changes_nothing()
    {
        var link = NewLink(expiresAt: Now.AddDays(1));

        var result = link.SetExpiry(Now.AddMinutes(-1), Now);

        Assert.Equal(LinkErrors.ExpiryInPast, result.Error);
        Assert.Equal(Now.AddDays(1), link.ExpiresAt);
        Assert.Empty(link.DomainEvents);
    }

    [Fact]
    public void SetExpiry_to_same_value_raises_no_event()
    {
        var link = NewLink(expiresAt: Now.AddDays(1));

        Assert.True(link.SetExpiry(Now.AddDays(1), Now).IsSuccess);
        Assert.Empty(link.DomainEvents);
    }

    [Fact]
    public void SetExpiry_null_removes_expiry()
    {
        var link = NewLink(expiresAt: Now.AddDays(1));

        Assert.True(link.SetExpiry(null, Now).IsSuccess);
        Assert.Null(link.ExpiresAt);
        Assert.IsType<LinkExpiryChanged>(Assert.Single(link.DomainEvents));
    }

    [Fact]
    public void Expired_link_comes_back_after_new_expiry()
    {
        var link = NewLink(expiresAt: Now.AddHours(1));
        var later = Now.AddHours(2);
        Assert.False(link.CanRedirect(later));

        link.SetExpiry(later.AddDays(1), later);

        Assert.True(link.CanRedirect(later));
    }

    // ---------- ChangeTarget ----------

    [Fact]
    public void ChangeTarget_updates_and_raises_event()
    {
        var link = NewLink();
        var newUrl = Url("https://example.org/new");

        Assert.True(link.ChangeTarget(newUrl, Now).IsSuccess);
        Assert.Equal(newUrl, link.Target);
        Assert.IsType<LinkTargetChanged>(Assert.Single(link.DomainEvents));
    }

    [Fact]
    public void ChangeTarget_to_same_url_raises_no_event()
    {
        var link = NewLink();

        link.ChangeTarget(Url(), Now);

        Assert.Empty(link.DomainEvents);
    }

    // ---------- Disable / Enable ----------

    [Fact]
    public void Disable_twice_raises_one_event()
    {
        var link = NewLink();

        link.Disable(Now);
        link.Disable(Now);

        Assert.False(link.IsActive);
        Assert.IsType<LinkDisabled>(Assert.Single(link.DomainEvents));
    }

    [Fact]
    public void Enable_after_disable_reactivates()
    {
        var link = NewLink();
        link.Disable(Now);
        link.ClearDomainEvents();

        link.Enable(Now);

        Assert.True(link.IsActive);
        Assert.IsType<LinkEnabled>(Assert.Single(link.DomainEvents));
    }

    [Fact]
    public void Enable_active_link_raises_no_event()
    {
        var link = NewLink();

        link.Enable(Now);

        Assert.Empty(link.DomainEvents);
    }

    // ---------- Ownership ----------

    [Fact]
    public void IsOwnedBy_matches_only_the_owner()
    {
        var link = NewLink(owner: Owner);

        Assert.True(link.IsOwnedBy(Owner));
        Assert.False(link.IsOwnedBy(Users.UserId.New()));
    }
}

public class LinkDeleteTests
{
    [Fact]
    public void Delete_deactivates_and_raises_LinkDeleted()
    {
        var link = Hop.Domain.Tests.TestData.NewLink();

        link.Delete(Hop.Domain.Tests.TestData.Now);

        Assert.False(link.IsActive);
        var e = Assert.IsType<LinkDeleted>(Assert.Single(link.DomainEvents));
        Assert.Equal(link.Code, e.Code);
    }
}
