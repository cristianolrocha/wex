using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using WexAssessment.Data;
using WexAssessment.Models;
using WexAssessment.Services;
using Xunit;

namespace WexAssessment.Tests;

public class ExchangeRateServiceTests
{
    private AppDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new AppDbContext(options);
    }

    [Fact]
    public async Task GetRateForDate_ReturnsRateWithinSixMonths()
    {
        var db = CreateDbContext();
        db.ExchangeRates.Add(new ExchangeRate
        {
            CurrencyCode = "EUR",
            RateDate = DateOnly.FromDateTime(DateTime.UtcNow.AddMonths(-1)),
            Rate = 0.9m
        });
        await db.SaveChangesAsync();

        var client = new TreasuryClient(new System.Net.Http.HttpClient(), db);
        var svc = new ExchangeRateService(db, client);

        var rate = await svc.GetRateForDateAsync("EUR", DateOnly.FromDateTime(DateTime.UtcNow));
        Assert.NotNull(rate);
        Assert.Equal(0.9m, rate!.Rate);
    }

    [Fact]
    public async Task GetRateForDate_ReturnsNullWhenOlderThanSixMonths()
    {
        var db = CreateDbContext();
        db.ExchangeRates.Add(new ExchangeRate
        {
            CurrencyCode = "JPY",
            RateDate = DateOnly.FromDateTime(DateTime.UtcNow.AddMonths(-7)),
            Rate = 150m
        });
        await db.SaveChangesAsync();

        var client = new TreasuryClient(new System.Net.Http.HttpClient(), db);
        var svc = new ExchangeRateService(db, client);

        var rate = await svc.GetRateForDateAsync("JPY", DateOnly.FromDateTime(DateTime.UtcNow));
        Assert.Null(rate);
    }
}
