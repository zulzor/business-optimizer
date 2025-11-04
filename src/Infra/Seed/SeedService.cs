using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using BizOptimizer.Domain.Constants;
using BizOptimizer.Domain.Models;
using BizOptimizer.Domain.Services;
using CsvHelper;
using CsvHelper.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace BizOptimizer.Infra.Seed;

public sealed class SeedService
{
    private static readonly Encoding CsvEncoding = new UTF8Encoding(false); // UTF-8 без BOM
    private readonly BizoptDbContext _dbContext;
    private readonly ILogger<SeedService>? _logger;
    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    public SeedService(BizoptDbContext dbContext, ILogger<SeedService>? logger = null)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task<SeedResult> EnsureSeedDataAsync(
        string? dataDirectory = null,
        bool force = false,
        bool preserveExistingValues = false,
        CancellationToken cancellationToken = default)
    {
        dataDirectory ??= Path.Combine(AppContext.BaseDirectory, "data");
        Directory.CreateDirectory(dataDirectory);

        var missingFiles = new List<string>();
        var errors = new List<string>();
        var utcNow = DateTime.UtcNow;

        var productsFile = Path.Combine(dataDirectory, "products_seed.json");
        var expensesFile = Path.Combine(dataDirectory, "expenses_seed.csv");

        if (!File.Exists(productsFile))
        {
            missingFiles.Add(productsFile);
        }

        if (!File.Exists(expensesFile))
        {
            missingFiles.Add(expensesFile);
        }

        if (missingFiles.Count > 0)
        {
            _logger?.LogWarning("Seed files are missing: {Files}", string.Join(", ", missingFiles));
            return SeedResult.FromMissingFiles(missingFiles);
        }

        if (force && !preserveExistingValues)
        {
            await ResetSeedDataAsync(cancellationToken);
        }

        if (force || !await _dbContext.Products.AnyAsync(cancellationToken))
        {
            await ImportProductsAsync(productsFile, utcNow, errors, preserveExistingValues, cancellationToken);
        }

        if (!await _dbContext.Expenses.AnyAsync(cancellationToken))
        {
            await ImportExpensesAsync(expensesFile, utcNow, errors, cancellationToken);
        }
        else if (force && !preserveExistingValues)
        {
            // Мы уже очистили таблицу при ResetSeedDataAsync и повторный импорт выполнится выше
            _logger?.LogInformation("Повторный импорт расходов пропущен — существующие записи сохранены.");
        }

        if (errors.Count > 0)
        {
            return SeedResult.FromErrors(errors);
        }

        return SeedResult.Ok();
    }

    private async Task ResetSeedDataAsync(CancellationToken cancellationToken)
    {
        await _dbContext.PriceHistory.ExecuteDeleteAsync(cancellationToken);
        await _dbContext.Expenses.ExecuteDeleteAsync(cancellationToken);
        await _dbContext.Products.ExecuteDeleteAsync(cancellationToken);
    }

    private async Task ImportProductsAsync(string productsFile, DateTime utcNow, List<string> errors, bool preserveExistingValues, CancellationToken cancellationToken)
    {
        try
        {
            var jsonText = await File.ReadAllTextAsync(productsFile, CsvEncoding, cancellationToken);
            var items = JsonSerializer.Deserialize<List<ProductSeedDto>>(jsonText, _jsonOptions);
            if (items is null)
            {
                _logger?.LogWarning("Products seed JSON is empty.");
                return;
            }

            var comparer = StringComparer.OrdinalIgnoreCase;
            var productsByName = await _dbContext.Products
                .ToDictionaryAsync(p => p.Name.Trim(), comparer, cancellationToken);
            var pendingByName = new Dictionary<string, Product>(comparer);

            foreach (var item in items)
            {
                if (string.IsNullOrWhiteSpace(item.Name) || string.IsNullOrWhiteSpace(item.Unit))
                {
                    errors.Add($"Product seed skipped: invalid name/unit. Raw: {JsonSerializer.Serialize(item, _jsonOptions)}");
                    continue;
                }

                var trimmedName = item.Name.Trim();
                var trimmedUnit = item.Unit.Trim();
                var supplier = string.IsNullOrWhiteSpace(item.Supplier) ? null : item.Supplier.Trim();
                var note = string.IsNullOrWhiteSpace(item.Note) ? null : item.Note.Trim();
                var normalizedPrice = decimal.Round(item.BasePrice, 2, MidpointRounding.AwayFromZero);
                var coefSource = item.Coef <= 0 ? 1m : item.Coef;
                var normalizedCoef = decimal.Round(coefSource, 4, MidpointRounding.AwayFromZero);
                productsByName.TryGetValue(trimmedName, out var existing);
                if (existing is null && pendingByName.TryGetValue(trimmedName, out var pending))
                {
                    existing = pending;
                }

                if (existing is null)
                {
                    var product = new Product
                    {
                        Name = trimmedName,
                        Unit = trimmedUnit,
                        Coef = normalizedCoef,
                        BasePrice = normalizedPrice,
                        Supplier = supplier,
                        Note = note,
                        UpdatedAt = utcNow,
                    };

                    await _dbContext.Products.AddAsync(product, cancellationToken);
                    pendingByName[trimmedName] = product;
                    productsByName[trimmedName] = product;
                }
                else
                {
                    if (!preserveExistingValues)
                    {
                        if (normalizedPrice != existing.BasePrice)
                        {
                            _dbContext.PriceHistory.Add(new PriceHistory
                            {
                                ProductId = existing.Id,
                                OldPrice = existing.BasePrice,
                                NewPrice = normalizedPrice,
                                Source = ExpenseSources.DesktopCatalog,
                                ChangedAt = utcNow,
                            });
                            existing.BasePrice = normalizedPrice;
                        }

                        existing.Coef = normalizedCoef;
                        existing.Unit = trimmedUnit;
                        existing.Supplier = supplier;
                        existing.Note = note;
                    }
                    else
                    {
                        if (string.IsNullOrWhiteSpace(existing.Unit))
                        {
                            existing.Unit = trimmedUnit;
                        }

                        if (existing.Coef <= 0 && normalizedCoef > 0)
                        {
                            existing.Coef = normalizedCoef;
                        }

                        if (existing.BasePrice <= 0 && normalizedPrice > 0)
                        {
                            existing.BasePrice = normalizedPrice;
                        }

                        if (string.IsNullOrWhiteSpace(existing.Supplier) && supplier is not null)
                        {
                            existing.Supplier = supplier;
                        }

                        if (string.IsNullOrWhiteSpace(existing.Note) && note is not null)
                        {
                            existing.Note = note;
                        }
                    }

                    existing.UpdatedAt = utcNow;
                }
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Failed to import products from {File}", productsFile);
            var inner = ex.InnerException;
            var details = ex.Message;
            if (inner != null)
            {
                details += $" | Inner: {inner.GetType().Name}: {inner.Message}";
            }
            errors.Add($"Products import error: {details}");
        }
    }

    private async Task ImportExpensesAsync(string expensesFile, DateTime utcNow, List<string> errors, CancellationToken cancellationToken)
    {
        try
        {
            using var reader = new StreamReader(expensesFile, CsvEncoding, detectEncodingFromByteOrderMarks: true);
            var csvConfig = new CsvConfiguration(CultureInfo.InvariantCulture)
            {
                BadDataFound = context =>
                {
                    errors.Add($"Bad CSV data: {context.RawRecord}");
                },
                MissingFieldFound = null,
                HeaderValidated = null,
                DetectDelimiter = true,
                Delimiter = ",",
            };

            using var csv = new CsvReader(reader, csvConfig);
            csv.Context.RegisterClassMap<ExpenseSeedMap>();
            await foreach (var record in csv.GetRecordsAsync<ExpenseSeedDto>().WithCancellation(cancellationToken))
            {
                var rowNumber = csv.Context.Parser.Row;

                if (string.IsNullOrWhiteSpace(record.Name))
                {
                    errors.Add($"Expense row skipped: product name is empty (row {rowNumber}).");
                    continue;
                }

                var productName = record.Name.Trim();
                var product = await _dbContext.Products.FirstOrDefaultAsync(p => p.Name == productName, cancellationToken);
                if (product is null)
                {
                    errors.Add($"Expense row skipped: product \"{productName}\" not found (row {rowNumber}).");
                    continue;
                }

                var qtyProvided = TryParseDecimal(record.Qty, out var qty) && qty > 0;
                var unitPriceProvided = TryParseDecimal(record.UnitPrice, out var unitPrice);
                var totalProvided = TryParseDecimal(record.Total, out var total);
                var coef = TryParseDecimal(record.Coef, out var coefValue) && coefValue > 0
                    ? coefValue
                    : 1m;

                if (!qtyProvided)
                {
                    if (unitPriceProvided && unitPrice > 0 && totalProvided && total > 0)
                    {
                        var divisor = unitPrice * (coef <= 0 ? 1m : coef);
                        if (divisor > 0)
                        {
                            qty = decimal.Round(total / divisor, 3, MidpointRounding.AwayFromZero);
                            qtyProvided = qty > 0;
                        }
                    }

                    if (!qtyProvided)
                    {
                        qty = 1m;
                        qtyProvided = true;
                    }
                }

                if (!qtyProvided)
                {
                    errors.Add($"Expense row skipped: invalid qty \"{record.Qty}\" (row {rowNumber}).");
                    continue;
                }

                qty = decimal.Round(qty, 3, MidpointRounding.AwayFromZero);

                if (unitPriceProvided)
                {
                    unitPrice = decimal.Round(unitPrice, 2, MidpointRounding.AwayFromZero);
                }

                if (totalProvided)
                {
                    total = decimal.Round(total, 2, MidpointRounding.AwayFromZero);
                }

                if (!unitPriceProvided)
                {
                    if (totalProvided && total > 0 && qty > 0)
                    {
                        var divisor = qty * (coef <= 0 ? 1m : coef);
                        if (divisor <= 0)
                        {
                            divisor = qty;
                        }

                        unitPrice = divisor == 0
                            ? 0
                            : decimal.Round(total / divisor, 2, MidpointRounding.AwayFromZero);
                    }
                    else
                    {
                        unitPrice = decimal.Round(
                            PricingService.EffectivePrice(product.BasePrice, product.Unit, coef),
                            2,
                            MidpointRounding.AwayFromZero);
                    }
                }

                var totalCalculated = decimal.Round(qty * unitPrice * (coef <= 0 ? 1m : coef), 2, MidpointRounding.AwayFromZero);
                total = totalCalculated;

                var unit = !string.IsNullOrWhiteSpace(record.Unit) ? record.Unit.Trim() : product.Unit;
                var timestamp = ParseDate(record.Date) ?? utcNow;

                var expense = new Expense
                {
                    Ts = timestamp,
                    ProductId = product.Id,
                    Qty = qty,
                    Unit = unit,
                    Coef = coef,
                    UnitPrice = unitPrice,
                    Total = total,
                    Source = ExpenseSources.Desktop,
                    UpdatedAt = utcNow,
                };

                await _dbContext.Expenses.AddAsync(expense, cancellationToken);

                if (unitPrice > 0 && unitPrice != product.BasePrice)
                {
                    _dbContext.PriceHistory.Add(new PriceHistory
                    {
                        ProductId = product.Id,
                        OldPrice = product.BasePrice,
                        NewPrice = unitPrice,
                        Source = ExpenseSources.DesktopManual,
                        ChangedAt = timestamp,
                    });
                }
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Failed to import expenses from {File}", expensesFile);
            errors.Add($"Expenses import error: {ex.Message}");
        }
    }

    private static bool TryParseDecimal(string? value, out decimal result)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            result = 0;
            return false;
        }

        var normalized = value.Replace(',', '.');
        return decimal.TryParse(
            normalized,
            NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture,
            out result);
    }

    private static bool IsWeightOrVolume(string unit)
    {
        var normalized = unit?.Trim() ?? string.Empty;
        return normalized.Equals("\u043A\u0433", StringComparison.OrdinalIgnoreCase)
               || normalized.Equals("kg", StringComparison.OrdinalIgnoreCase)
               || normalized.Equals("\u043B", StringComparison.OrdinalIgnoreCase)
               || normalized.Equals("l", StringComparison.OrdinalIgnoreCase);
    }

    private static DateTime? ParseDate(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        if (DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out var result))
        {
            return result;
        }

        if (DateTime.TryParse(value, out result))
        {
            return result;
        }

        return null;
    }

    private sealed class ProductSeedDto
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("unit")]
        public string Unit { get; set; } = string.Empty;

        [JsonPropertyName("coef")]
        public decimal Coef { get; set; } = 1.0m;

        [JsonPropertyName("base_price")]
        public decimal BasePrice { get; set; }

        [JsonPropertyName("supplier")]
        public string? Supplier { get; set; }

        [JsonPropertyName("note")]
        public string? Note { get; set; }
    }

    private sealed class ExpenseSeedMap : ClassMap<ExpenseSeedDto>
    {
        public ExpenseSeedMap()
        {
            Map(x => x.Date).Name("date");
            Map(x => x.Name).Name("name");
            Map(x => x.Qty).Name("qty");
            Map(x => x.Unit).Name("unit");
            Map(x => x.UnitPrice).Name("unit_price");
            Map(x => x.Coef).Name("coef");
            Map(x => x.Total).Name("total");
        }
    }

    private sealed class ExpenseSeedDto
    {
        public string? Date { get; set; }

        public string Name { get; set; } = string.Empty;

        public string? Qty { get; set; }

        public string? Unit { get; set; }

        public string? UnitPrice { get; set; }

        public string? Coef { get; set; }

        public string? Total { get; set; }
    }
}
