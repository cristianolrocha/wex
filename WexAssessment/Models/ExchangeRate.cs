using System.ComponentModel.DataAnnotations;

namespace WexAssessment.Models;

public class ExchangeRate
{
    public long Id { get; set; }
    [Required]
    [MaxLength(3)]
    public string CurrencyCode { get; set; } = string.Empty;
    public DateOnly RateDate { get; set; }
    public decimal Rate { get; set; } // target currency units per 1 USD
    public DateTime FetchedAt { get; set; } = DateTime.UtcNow;
    public string? Source { get; set; }
}
