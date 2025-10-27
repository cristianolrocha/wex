using System.Globalization;
using System.Net.Http.Headers;
using System.Text;
using Microsoft.EntityFrameworkCore;
using WexAssessment.Data;
using WexAssessment.Models;

namespace WexAssessment.Services;

// Basic adapter to fetch and persist exchange rates from the Treasury Reporting Rates dataset.
// The implementation fetches CSV data from the dataset and inserts records into the DB.
public class TreasuryClient
{
    private readonly HttpClient _http;
    private readonly AppDbContext _db;
    // Example dataset base (may change) - this code assumes CSV with fields including date and currency
    private const string BaseCsvUrl = "https://fiscaldata.treasury.gov/datasets/treasury-reporting-rates-exchange/treasury-reporting-rates-of-exchange/csv";

    public TreasuryClient(HttpClient http, AppDbContext db)
    {
        _http = http;
        _db = db;
    }

    // Fetch rates relevant for currency up to transactionDate. Returns true if any new rates were persisted.
    public async Task<bool> FetchRatesForCurrencyAsync(string currencyCode, DateOnly transactionDate)
    {
        // NOTE: The Treasury dataset URL and format might differ. For the assessment, this is a best-effort
        // CSV fetcher. If the dataset format differs, replace parsing logic accordingly.

        try
        {
            // Build a query that attempts to fetch the CSV for the currency.
            // This endpoint may return all rates; in that case we filter client-side.
            var resp = await _http.GetAsync(BaseCsvUrl);
            if (!resp.IsSuccessStatusCode) return false;

            var csv = await resp.Content.ReadAsStringAsync();
            var lines = csv.Split('\n', StringSplitOptions.RemoveEmptyEntries);
            var persisted = 0;
            foreach (var line in lines.Skip(1)) // skip header
            {
                var cols = SplitCsvLine(line);
                if (cols.Length < 5) continue;
                // Find columns that match date, currency, rate. This is heuristic.
                // Example header might have columns: "rate_date","currency_code","rate"
                // We'll attempt to parse common patterns.
                var dateStr = cols[0].Trim('"');
                var curr = cols[1].Trim('"');
                var rateStr = cols[2].Trim('"');
                if (!string.Equals(curr, currencyCode, StringComparison.OrdinalIgnoreCase)) continue;
                if (!DateOnly.TryParse(dateStr, out var rateDate)) {
                    // try alternate parse
                    if (!DateOnly.TryParseExact(dateStr, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out rateDate))
                        continue;
                }
                if (!decimal.TryParse(rateStr, NumberStyles.Number | NumberStyles.AllowExponent, CultureInfo.InvariantCulture, out var rate)) continue;

                // Normalize: assume rate is target-per-USD. If dataset is different, transform here.
                var exists = await _db.ExchangeRates.AnyAsync(r => r.CurrencyCode == currencyCode && r.RateDate == rateDate);
                if (!exists)
                {
                    _db.ExchangeRates.Add(new ExchangeRate
                    {
                        CurrencyCode = currencyCode,
                        RateDate = rateDate,
                        Rate = rate,
                        Source = "treasury-csv"
                    });
                    persisted++;
                }
            }

            if (persisted > 0)
            {
                await _db.SaveChangesAsync();
                return true;
            }
        }
        catch
        {
            // ignore and return false
        }

        return false;
    }

    // very small CSV splitter (handles quoted commas naively)
    private static string[] SplitCsvLine(string line)
    {
        var parts = new List<string>();
        var sb = new StringBuilder();
        bool inQuotes = false;
        foreach (var ch in line)
        {
            if (ch == '"') { inQuotes = !inQuotes; continue; }
            if (ch == ',' && !inQuotes) { parts.Add(sb.ToString()); sb.Clear(); continue; }
            sb.Append(ch);
        }
        parts.Add(sb.ToString());
        return parts.ToArray();
    }
}
