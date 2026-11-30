using System.ComponentModel.DataAnnotations;

// Área dentro de una sede de cliente empresa (CustomerSite).
public class CustomerArea
{
    public long Id { get; set; }

    public long CustomerSiteId { get; set; }

    public CustomerSite CustomerSite { get; set; } = null!;

    [MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}
