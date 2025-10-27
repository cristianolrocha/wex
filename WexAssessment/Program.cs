using Microsoft.EntityFrameworkCore;
using WexAssessment.Data;
using WexAssessment.Services;
using WexAssessment.DTOs;
using WexAssessment.Models;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// DB: SQLite file in project folder (embedded, no external installation)
var dbPath = Path.Combine(AppContext.BaseDirectory, "wex.db");
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite($"Data Source={dbPath}"));

builder.Services.AddScoped<PurchaseService>();
builder.Services.AddScoped<ExchangeRateService>();
builder.Services.AddHttpClient<TreasuryClient>();
builder.Services.AddScoped<TreasuryClient>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapPost("/api/v1/purchases", async (PurchaseCreateDto dto, PurchaseService svc) =>
{
    try
    {
        var purchase = await svc.CreatePurchaseAsync(dto);
        return Results.Created($"/api/v1/purchases/{purchase.Id}", purchase);
    }
    catch (ArgumentException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.MapGet("/api/v1/purchases/{id:guid}", async (Guid id, PurchaseService svc) =>
{
    var p = await svc.GetPurchaseAsync(id);
    return p is null ? Results.NotFound() : Results.Ok(p);
});

app.MapGet("/api/v1/purchases/{id:guid}/convert", async (Guid id, string targetCurrency, PurchaseService svc) =>
{
    try
    {
        var result = await svc.GetPurchaseConvertedAsync(id, targetCurrency);
        return Results.Ok(result);
    }
    catch (KeyNotFoundException)
    {
        return Results.NotFound();
    }
    catch (InvalidOperationException ex)
    {
        return Results.UnprocessableEntity(new { error = ex.Message });
    }
    catch (ArgumentException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.Run();
