using Hop.Domain.Links;
using Hop.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Hop.Infrastructure.Persistence;

internal sealed class LinkConfiguration : IEntityTypeConfiguration<Link>
{
    public const string CodeIndexName = "UX_Links_Code";
    public const string ClickCount = nameof(ClickCount);

    public void Configure(EntityTypeBuilder<Link> builder)
    {
        builder.ToTable("Links");

        builder.HasKey(l => l.Id);
        builder.Property(l => l.Id)
            .HasConversion(id => id.Value, value => new LinkId(value))
            .ValueGeneratedNever();

        builder.Property(l => l.Code)
            .HasColumnName("ShortCode")
            .HasConversion(code => code.Value, value => ShortCode.FromTrusted(value))
            .HasMaxLength(ShortCode.MaxLength)
            .IsUnicode(false)
            .UseCollation("Latin1_General_100_BIN2")
            .IsRequired();

        builder.Property(l => l.Target)
            .HasColumnName("LongUrl")
            .HasConversion(url => url.Value, value => LongUrl.FromTrusted(value))
            .HasMaxLength(LongUrl.MaxLength)
            .IsRequired();

        builder.Property(l => l.OwnerId)
            .HasConversion(id => id!.Value.Value, value => new UserId(value));

        builder.Property(l => l.IsCustomAlias);
        builder.Property(l => l.IsActive);
        builder.Property(l => l.ExpiresAt);
        builder.Property(l => l.CreatedAt);

        // Counted by the AnalyticsWorker; the aggregate never reads it, only ILinkQueries does.
        builder.Property<long>(ClickCount).HasDefaultValue(0L);

        builder.Ignore(l => l.DomainEvents);

        builder.HasIndex(l => l.Code).IsUnique().HasDatabaseName(CodeIndexName);
        builder.HasIndex(l => new { l.OwnerId, l.CreatedAt })
            .IsDescending(false, true)
            .HasDatabaseName("IX_Links_OwnerId_CreatedAt");
    }
}