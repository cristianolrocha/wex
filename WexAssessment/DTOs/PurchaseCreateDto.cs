using System.ComponentModel.DataAnnotations;

namespace WexAssessment.DTOs;

public class PurchaseCreateDto
{
    [Required]
    [MaxLength(50)]
    public string Description { get; set; } = string.Empty;

    [Required]
    public DateOnly TransactionDate { get; set; }

    [Required]
    [Range(0.01, double.MaxValue)]
    public decimal AmountUsd { get; set; }
}
