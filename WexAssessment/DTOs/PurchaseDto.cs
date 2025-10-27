namespace WexAssessment.DTOs;

public class PurchaseDto
{
    public Guid Id { get; set; }
    public string Description { get; set; } = string.Empty;
    public DateOnly TransactionDate { get; set; }
    public decimal AmountUsd { get; set; }
    public DateTime CreatedAt { get; set; }
}
