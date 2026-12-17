using Hop.Domain.Common;
using Hop.Domain.Links;
using Hop.Domain.Users;

namespace Hop.Domain.Tests.Common;

public class ResultTests
{
    private static readonly Error SomeError = Error.Validation("Test.Error", "Something is wrong.");

    [Fact]
    public void Success_has_no_error()
    {
        var result = Result.Success();

        Assert.True(result.IsSuccess);
        Assert.Equal(Error.None, result.Error);
    }

    [Fact]
    public void Error_converts_to_failed_result()
    {
        Result result = SomeError;
        Result<int> typed = SomeError;

        Assert.True(result.IsFailure);
        Assert.Equal(SomeError, typed.Error);
    }

    [Fact]
    public void Value_converts_to_successful_result()
    {
        Result<int> result = 5;

        Assert.True(result.IsSuccess);
        Assert.Equal(5, result.Value);
    }

    [Fact]
    public void Reading_value_of_failure_throws()
    {
        Result<int> result = SomeError;

        Assert.Throws<InvalidOperationException>(() => result.Value);
        Assert.False(result.TryGetValue(out _));
    }

    [Fact]
    public void Map_and_Bind_run_only_on_success()
    {
        Result<int> ok = 2;
        Result<int> failed = SomeError;

        Assert.Equal(4, ok.Map(x => x * 2).Value);
        Assert.Equal(SomeError, failed.Map(x => x * 2).Error);
        Assert.Equal(SomeError, ok.Bind<int>(_ => SomeError).Error);
    }

    [Fact]
    public void Match_picks_the_right_branch()
    {
        Result<int> ok = 2;
        Result<int> failed = SomeError;

        Assert.Equal("2", ok.Match(v => v.ToString(), e => e.Code));
        Assert.Equal("Test.Error", failed.Match(v => v.ToString(), e => e.Code));
    }
}

public class EntityTests
{
    private sealed class Thing(int id) : Entity<int>(id);
    private sealed class OtherThing(int id) : Entity<int>(id);

    [Fact]
    public void Entities_with_same_type_and_id_are_equal()
    {
        Assert.Equal(new Thing(1), new Thing(1));
        Assert.True(new Thing(1) == new Thing(1));
        Assert.Equal(new Thing(1).GetHashCode(), new Thing(1).GetHashCode());
    }

    [Fact]
    public void Entities_with_different_ids_or_types_are_not_equal()
    {
        Assert.NotEqual(new Thing(1), new Thing(2));
        Assert.False(new Thing(1).Equals(new OtherThing(1)));
    }
}

public class ValueObjectBaseTests
{
    private sealed class Money(decimal amount, string currency) : ValueObject
    {
        protected override IEnumerable<object?> GetEqualityComponents()
        {
            yield return amount;
            yield return currency.ToUpperInvariant();
        }
    }

    [Fact]
    public void Equal_components_mean_equal_objects()
    {
        Assert.Equal(new Money(10, "sar"), new Money(10, "SAR"));
        Assert.Equal(new Money(10, "sar").GetHashCode(), new Money(10, "SAR").GetHashCode());
        Assert.NotEqual(new Money(10, "SAR"), new Money(11, "SAR"));
    }
}

public class IdTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void LinkId_must_be_positive(long value)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new LinkId(value));
    }

    [Fact]
    public void UserId_cannot_be_empty()
    {
        Assert.Throws<ArgumentException>(() => new UserId(Guid.Empty));
    }

    [Fact]
    public void UserId_New_is_unique_and_version_7()
    {
        var a = UserId.New();
        var b = UserId.New();

        Assert.NotEqual(a, b);
        Assert.Equal(7, a.Value.Version);
    }

    [Theory]
    [InlineData("0193d5a0-0000-7000-8000-000000000001", true)]
    [InlineData("00000000-0000-0000-0000-000000000000", false)]
    [InlineData("not-a-guid", false)]
    [InlineData(null, false)]
    public void UserId_TryParse(string? value, bool expected)
    {
        Assert.Equal(expected, UserId.TryParse(value, out _));
    }
}
