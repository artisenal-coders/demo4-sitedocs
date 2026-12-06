using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SiteDocs.Domain;

namespace SiteDocs.Infrastructure.Persistence;

/// <summary>Mapping lives here, not as attributes on the entity: the domain stays persistence-ignorant.</summary>
internal sealed class DocumentConfiguration : IEntityTypeConfiguration<Document>
{
    public void Configure(EntityTypeBuilder<Document> e)
    {
        e.ToTable("Documents");
        e.HasKey(d => d.Id);
        e.Property(d => d.Id).ValueGeneratedNever();

        e.Property(d => d.Title).HasMaxLength(Document.TitleMaxLength).IsRequired();
        e.Property(d => d.OriginalFileName).HasMaxLength(Document.FileNameMaxLength).IsRequired();
        e.Property(d => d.ContentType).HasMaxLength(Document.ContentTypeMaxLength).IsUnicode(false).IsRequired();
        e.Property(d => d.Sha256).HasMaxLength(Document.Sha256Length).IsFixedLength().IsUnicode(false).IsRequired();
        e.Property(d => d.StoragePath).HasMaxLength(Document.StoragePathMaxLength).IsUnicode(false).IsRequired();
        e.Property(d => d.Category).HasConversion<string>().HasMaxLength(20).IsUnicode(false);
        e.Property(d => d.Status).HasConversion<string>().HasMaxLength(20).IsUnicode(false);
        e.Property(d => d.UploadedAtUtc).HasColumnType("datetime2(3)");

        e.Ignore(d => d.AllowedNextStatuses);

        e.HasIndex(d => d.StoragePath).IsUnique(); // one row per stored file
        e.HasIndex(d => new { d.Category, d.UploadedAtUtc });
        e.HasIndex(d => d.Status);
    }
}
