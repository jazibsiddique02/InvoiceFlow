using InvoiceFlow.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceFlow.Infrastructure.Data.Configurations;

public class InvoiceAttachmentConfiguration : IEntityTypeConfiguration<InvoiceAttachment>
{
    public void Configure(EntityTypeBuilder<InvoiceAttachment> builder)
    {
        builder.HasKey(a => a.Id);

        builder.Property(a => a.FileName).HasMaxLength(255).IsRequired();
        builder.Property(a => a.BlobName).HasMaxLength(300).IsRequired();
        builder.Property(a => a.ContentType).HasMaxLength(100).IsRequired();

        // One invoice has many attachments. Delete invoice → delete attachment rows.
        builder.HasOne(a => a.Invoice)
               .WithMany(i => i.Attachments)
               .HasForeignKey(a => a.InvoiceId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}