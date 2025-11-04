using BizOptimizer.Domain.Models;
using ClosedXML.Excel;
using CsvHelper;
using CsvHelper.Configuration;
using Microsoft.Extensions.Logging;
using System.Globalization;

namespace BizOptimizer.Infra.Services;

public sealed class ExportService
{
    private readonly ILogger<ExportService>? _logger;

    public ExportService(ILogger<ExportService>? logger = null)
    {
        _logger = logger;
    }

    public async Task ExportExpensesToCsvAsync(IEnumerable<Expense> expenses, string filePath, CancellationToken cancellationToken = default)
    {
        var directory = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        await using var writer = new StreamWriter(filePath);
        var config = new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            Delimiter = ";",
            HasHeaderRecord = true,
        };

        await using var csv = new CsvWriter(writer, config);
        await csv.WriteRecordsAsync(expenses.Select(e => new ExpenseExportRow(e)), cancellationToken);
        await writer.FlushAsync();

        _logger?.LogInformation("Expenses exported to CSV at {FilePath}", filePath);
    }

    public Task ExportExpensesToXlsxAsync(IEnumerable<Expense> expenses, string filePath, CancellationToken cancellationToken = default)
    {
        var directory = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        using var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add("Expenses");

        var headers = new[]
        {
            "Дата",
            "Товар",
            "Количество",
            "Ед.",
            "Коэфф.",
            "Цена",
            "Сумма",
            "Источник"
        };

        for (var i = 0; i < headers.Length; i++)
        {
            worksheet.Cell(1, i + 1).Value = headers[i];
        }

        var row = 2;
        foreach (var expense in expenses)
        {
            worksheet.Cell(row, 1).Value = expense.Ts;
            worksheet.Cell(row, 2).Value = expense.Product?.Name ?? string.Empty;
            worksheet.Cell(row, 3).Value = expense.Qty;
            worksheet.Cell(row, 4).Value = expense.Unit;
            worksheet.Cell(row, 5).Value = expense.Coef;
            worksheet.Cell(row, 6).Value = expense.UnitPrice;
            worksheet.Cell(row, 7).Value = expense.Total;
            worksheet.Cell(row, 8).Value = expense.Source;
            row++;
        }

        worksheet.Columns().AdjustToContents();

        workbook.SaveAs(filePath);
        _logger?.LogInformation("Expenses exported to XLSX at {FilePath}", filePath);

        return Task.CompletedTask;
    }

    private sealed record ExpenseExportRow
    {
        public ExpenseExportRow(Expense expense)
        {
            Date = expense.Ts.ToString("yyyy-MM-dd");
            Product = expense.Product?.Name ?? string.Empty;
            Qty = expense.Qty;
            Unit = expense.Unit;
            Coef = expense.Coef;
            UnitPrice = expense.UnitPrice;
            Total = expense.Total;
            Source = expense.Source;
        }

        public string Date { get; }

        public string Product { get; }

        public decimal Qty { get; }

        public string Unit { get; }

        public decimal Coef { get; }

        public decimal UnitPrice { get; }

        public decimal Total { get; }

        public string Source { get; }
    }
}
