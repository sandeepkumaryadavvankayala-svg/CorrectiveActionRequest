using CARManagement.Domain.Modules.CARs;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CARManagement.Infrastructure.Persistence.Configurations;

public sealed class CARRequestConfiguration : IEntityTypeConfiguration<CARRequest>
{
    public void Configure(EntityTypeBuilder<CARRequest> builder)
    {
        builder.ToTable("CARRequests");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ReferenceNumber).HasMaxLength(30).IsRequired();
        builder.HasIndex(x => x.ReferenceNumber).IsUnique();
        builder.Property(x => x.Title).HasMaxLength(250).IsRequired();
        builder.Property(x => x.Description).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
        builder.Property(x => x.RowVersion).IsRowVersion();
    }
}
