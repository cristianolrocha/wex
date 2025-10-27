using Microsoft.EntityFrameworkCore;
using WexAssessment.Data;
using WexAssessment.Models;

namespace WexAssessment.Services;

public class ExchangeRateService
{
    private readonly AppDbContext _db;
    private readonly TreasuryClient _client;

    public ExchangeRateService(AppDbContext db, TreasuryClient client)
    {
        _db = db;
        _client = client;
    }

    // returns the best rate (most recent <= transactionDate) and ensures it's within 6 months
    public async Task<ExchangeRate?> GetRateForDateAsync(string currencyCode, DateOnly transactionDate)
    {
        var code = currencyCode.ToUpperInvariant();

        var rate = await _db.ExchangeRates
            .Where(r => r.CurrencyCode == code && r.RateDate <= transactionDate)
            .OrderByDescending(r => r.RateDate)
            .FirstOrDefaultAsync();

        if (rate != null)
        {
            if (IsWithinSixMonths(rate.RateDate, transactionDate)) return rate;
            // otherwise consider it not found (fallthrough to fetch)
        }

        // attempt to fetch from treasury (on-demand). The client will persist any found rates.
        var fetched = await _client.FetchRatesForCurrencyAsync(code, transactionDate);
        if (fetched)
        {
            // try again
            rate = await _db.ExchangeRates
                .Where(r => r.CurrencyCode == code && r.RateDate <= transactionDate)
                .OrderByDescending(r => r.RateDate)
                .FirstOrDefaultAsync();

            if (rate != null && IsWithinSixMonths(rate.RateDate, transactionDate)) return rate;
        }

        return null;
    }

    private bool IsWithinSixMonths(DateOnly rateDate, DateOnly transactionDate)
    {
        var sixMonthsBefore = transactionDate.AddMonths(-6);
        return rateDate >= sixMonthsBefore;
    }
}
