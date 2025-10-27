namespace WexAssessment.DTOs;

public class PurchaseConvertedDto
{
    public Guid Id { get; set; }
    public string Description { get; set; } = string.Empty;
    public DateOnly TransactionDate { get; set; }
    public decimal AmountUsd { get; set; }
    public string TargetCurrency { get; set; } = string.Empty;
    public DateOnly ExchangeRateDate { get; set; }
    public decimal ExchangeRate { get; set; }
    public decimal AmountTarget { get; set; }
}
