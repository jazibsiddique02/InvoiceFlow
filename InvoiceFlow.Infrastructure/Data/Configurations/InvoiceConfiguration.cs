using InvoiceFlow.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Text;

namespace InvoiceFlow.Infrastructure.Data.Configurations
{
    public class InvoiceConfiguration : IEntityTypeConfiguration<Invoice>
    {
        public void Configure(EntityTypeBuilder<Invoice> builder)
        {
            builder.HasKey(i => i.Id);
            builder.Property(i=>i.InvoiceNumber).HasMaxLength(50).IsRequired();
            builder.HasIndex(i => i.InvoiceNumber).IsUnique();

            builder.Property(i => i.CustomerName).HasMaxLength(200).IsRequired();
            builder.Property(i => i.CustomerVatNumber).HasMaxLength(20);
            builder.Property(i => i.Currency).HasMaxLength(3).IsRequired();

            builder.Property(i => i.SubTotal).HasPrecision(18, 2);
            builder.Property(i => i.VatAmount).HasPrecision(18, 2);
            builder.Property(i => i.TotalAmount).HasPrecision(18, 2);

            // Save the status as text ("Pending") instead of a number (0) — easier to read in the DB
            builder.Property(i => i.Status).HasConversion<string>().HasMaxLength(20);

            builder.Property(i => i.FailureReason).HasMaxLength(1000);
            builder.Property(i => i.XmlBlobName).HasMaxLength(200);
            builder.Property(i => i.PdfBlobName).HasMaxLength(200);

            // One invoice has many lines. Delete invoice → delete its lines.
            builder.HasMany(i => i.Lines)
                   .WithOne(l => l.Invoice)
                   .HasForeignKey(l => l.InvoiceId)
                   .OnDelete(DeleteBehavior.Cascade);
            // Each invoice belongs to one user
            builder.HasOne<User>()
                   .WithMany()
                   .HasForeignKey(i => i.CreatedByUserId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(i => i.CreatedByUserId);   // fast "show my invoices" queries
        }
    }
}
