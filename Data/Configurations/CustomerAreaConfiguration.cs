using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public class CustomerAreaConfiguration : IEntityTypeConfiguration<CustomerArea>
{
    public void Configure(EntityTypeBuilder<CustomerArea> builder)
    {
        builder.ToTable("CustomerAreas");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Name).IsRequired().HasMaxLength(150);

        // La unicidad (case-insensitive) también se valida en código; el índice es la red de seguridad.
        builder.HasIndex(x => new { x.CustomerSiteId, x.Name }).IsUnique();
    }
}
