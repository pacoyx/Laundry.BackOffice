using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public class CustomerSiteConfiguration : IEntityTypeConfiguration<CustomerSite>
{
    public void Configure(EntityTypeBuilder<CustomerSite> builder)
    {
        builder.ToTable("CustomerSites");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Name).IsRequired().HasMaxLength(150);
        builder.Property(x => x.Address).HasMaxLength(300);

        // La unicidad (case-insensitive) también se valida en código; el índice es la red de seguridad.
        builder.HasIndex(x => new { x.CustomerId, x.Name }).IsUnique();

        builder.HasOne(x => x.Customer)
            .WithMany()
            .HasForeignKey(x => x.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(x => x.Areas)
            .WithOne(x => x.CustomerSite)
            .HasForeignKey(x => x.CustomerSiteId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
