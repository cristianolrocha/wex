using System.ComponentModel.DataAnnotations;

namespace WexAssessment.Models;

public class Purchase
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    [MaxLength(50)]
    public string Description { get; set; } = string.Empty;

    public DateOnly TransactionDate { get; set; }

    // store cents to avoid floating rounding issues
    public long AmountUsdCents { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
