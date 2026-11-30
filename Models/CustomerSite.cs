using System.ComponentModel.DataAnnotations;

// Sede de un cliente tipo empresa (CustomerType.Company). Cada sede puede tener áreas.
public class CustomerSite
{
    public long Id { get; set; }

    public int CustomerId { get; set; }

    public Customer Customer { get; set; } = null!;

    [MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(300)]
    public string? Address { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public ICollection<CustomerArea> Areas { get; set; } = new List<CustomerArea>();
}
