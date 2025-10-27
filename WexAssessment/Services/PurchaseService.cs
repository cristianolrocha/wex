using Microsoft.EntityFrameworkCore;
using WexAssessment.Data;
using WexAssessment.DTOs;
using WexAssessment.Models;

namespace WexAssessment.Services;

public class PurchaseService
{
    private readonly AppDbContext _db;
    private readonly ExchangeRateService _rateService;

    public PurchaseService(AppDbContext db, ExchangeRateService rateService)
    {
        _db = db;
        _rateService = rateService;
    }

    public async Task<PurchaseDto> CreatePurchaseAsync(PurchaseCreateDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Description) || dto.Description.Length > 50)
            throw new ArgumentException("Description invalid");
        if (dto.AmountUsd <= 0)
            throw new ArgumentException("Amount must be positive");

        // round to cents
        var cents = DecimalToCents(dto.AmountUsd);

        var purchase = new Purchase
        {
            Description = dto.Description.Trim(),
            TransactionDate = dto.TransactionDate,
            AmountUsdCents = cents
        };

        _db.Purchases.Add(purchase);
        await _db.SaveChangesAsync();

        return ToDto(purchase);
    }

    public async Task<PurchaseDto?> GetPurchaseAsync(Guid id)
    {
        var p = await _db.Purchases.FindAsync(id);
        return p is null ? null : ToDto(p);
    }

    public async Task<PurchaseConvertedDto> GetPurchaseConvertedAsync(Guid id, string targetCurrency)
    {
        if (string.IsNullOrWhiteSpace(targetCurrency) || targetCurrency.Length != 3)
            throw new ArgumentException("Invalid target currency code");
        var p = await _db.Purchases.FindAsync(id);
        if (p == null) throw new KeyNotFoundException();

        var rate = await _rateService.GetRateForDateAsync(targetCurrency.ToUpperInvariant(), p.TransactionDate);
        if (rate is null)
            throw new InvalidOperationException($"Conversion not possible: no exchange rate <= transaction date within 6 months for {targetCurrency}");

        // compute: amountUsd (decimal) = cents / 100
        var amountUsd = CentsToDecimal(p.AmountUsdCents);
        var amountTarget = Math.Round(amountUsd * rate.Rate, 2, MidpointRounding.AwayFromZero);

        return new PurchaseConvertedDto
        {
            Id = p.Id,
            Description = p.Description,
            TransactionDate = p.TransactionDate,
            AmountUsd = amountUsd,
            TargetCurrency = rate.CurrencyCode,
            ExchangeRateDate = rate.RateDate,
            ExchangeRate = rate.Rate,
            AmountTarget = amountTarget
        };
    }

    private static long DecimalToCents(decimal v) => (long)Math.Round(v * 100m, 0, MidpointRounding.AwayFromZero);
    private static decimal CentsToDecimal(long cents) => cents / 100m;
    private static PurchaseDto ToDto(Purchase p) => new PurchaseDto
    {
        Id = p.Id,
        Description = p.Description,
        TransactionDate = p.TransactionDate,
        AmountUsd = p.AmountUsdCents / 100m,
        CreatedAt = p.CreatedAt
    };
}
