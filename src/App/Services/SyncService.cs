using System.Collections.Generic;
using System.Linq;
using BizOptimizer.App.Configuration;
using BizOptimizer.App.Resources;
using BizOptimizer.Domain.Models;
using BizOptimizer.Infra;
using BizOptimizer.Interop;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace BizOptimizer.App.Services;

public sealed record SyncSummary(
    bool Success,
    string Message,
    int Pulled,
    int CreatedLocal,
    int UpdatedLocal,
    int Pushed,
    int CreatedRemote,
    int UpdatedRemote);

public interface ISyncService
{
    Task<SyncSummary> SyncProductsAsync(CancellationToken cancellationToken = default);
    Task<SyncSummary> SyncExpensesAsync(CancellationToken cancellationToken = default);
}

public sealed class SyncService : ISyncService
{
    private readonly BizoptDbContext _context;
    private readonly IBackendClient _backendClient;
    private readonly AppConfig _config;
    private readonly ILogger<SyncService>? _logger;

    public SyncService(
        BizoptDbContext context,
        IBackendClient backendClient,
        AppConfig config,
        ILogger<SyncService>? logger = null)
    {
        _context = context;
        _backendClient = backendClient;
        _config = config;
        _logger = logger;
    }

    public async Task<SyncSummary> SyncProductsAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var backendError = await EnsureBackendAsync(cancellationToken);
            if (backendError is not null)
            {
                return new SyncSummary(false, backendError, 0, 0, 0, 0, 0, 0);
            }

            var remoteProducts = await _backendClient.GetProductsAsync(cancellationToken);
            var remoteById = remoteProducts.ToDictionary(p => p.Id);
            var remoteByName = remoteProducts.ToDictionary(p => p.Name.Trim(), StringComparer.OrdinalIgnoreCase);

            var localProducts = await _context.Products.ToListAsync(cancellationToken);
            var localByRemoteId = localProducts
                .Where(p => p.RemoteId.HasValue)
                .ToDictionary(p => p.RemoteId!.Value);
            var localByName = localProducts.ToDictionary(p => p.Name.Trim(), StringComparer.OrdinalIgnoreCase);

            var pulled = remoteProducts.Count;
            var createdLocal = 0;
            var updatedLocal = 0;

            foreach (var remote in remoteProducts)
            {
                Product? local = null;
                if (localByRemoteId.TryGetValue(remote.Id, out var byId))
                {
                    local = byId;
                }
                else if (localByName.TryGetValue(remote.Name.Trim(), out var byName))
                {
                    local = byName;
                }

                if (local is not null)
                {
                    if (ToUtc(remote.UpdatedAt) > ToUtc(local.UpdatedAt))
                    {
                        local.Unit = remote.Unit;
                        local.Coef = remote.Coef;
                        local.BasePrice = remote.BasePrice;
                        local.Supplier = remote.Supplier;
                        local.Note = remote.Note;
                        local.UpdatedAt = ToUtc(remote.UpdatedAt);
                        updatedLocal++;
                    }

                    local.RemoteId = remote.Id;
                    localByRemoteId[remote.Id] = local;
                }
                else
                {
                    var product = new Product
                    {
                        Name = remote.Name,
                        Unit = remote.Unit,
                        Coef = remote.Coef,
                        BasePrice = remote.BasePrice,
                        Supplier = remote.Supplier,
                        Note = remote.Note,
                        RemoteId = remote.Id,
                        UpdatedAt = ToUtc(remote.UpdatedAt)
                    };
                    await _context.Products.AddAsync(product, cancellationToken);
                    localByRemoteId[remote.Id] = product;
                    localByName[remote.Name.Trim()] = product;
                    createdLocal++;
                }
            }

            if (createdLocal > 0 || updatedLocal > 0)
            {
                await _context.SaveChangesAsync(cancellationToken);
            }

            var pushed = 0;
            var createdRemote = 0;
            var updatedRemote = 0;

            foreach (var local in localByName.Values)
            {
                if (local.RemoteId.HasValue && remoteById.TryGetValue(local.RemoteId.Value, out var remote))
                {
                    if (ToUtc(local.UpdatedAt) > ToUtc(remote.UpdatedAt))
                    {
                        var payload = BuildProductPayload(local);
                        var updated = await _backendClient.UpdateProductAsync(remote.Id, payload, cancellationToken);
                        if (updated is not null)
                        {
                            local.RemoteId = updated.Id;
                            local.UpdatedAt = ToUtc(updated.UpdatedAt);
                            remoteById[updated.Id] = updated;
                            updatedRemote++;
                        }
                        pushed++;
                    }
                    continue;
                }

                var newPayload = BuildProductPayload(local);
                var created = await _backendClient.CreateProductAsync(newPayload, cancellationToken);
                if (created is not null)
                {
                    local.RemoteId = created.Id;
                    local.UpdatedAt = ToUtc(created.UpdatedAt);
                    createdRemote++;
                }
                pushed++;
            }

            if (pushed > 0)
            {
                await _context.SaveChangesAsync(cancellationToken);
            }

            var message = string.Format(
                Strings.SyncSummaryFormat,
                pulled,
                createdLocal,
                updatedLocal,
                pushed,
                createdRemote,
                updatedRemote);

            return new SyncSummary(true, message, pulled, createdLocal, updatedLocal, pushed, createdRemote, updatedRemote);
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Unexpected error while synchronizing products.");
            return new SyncSummary(false, string.Format(Strings.SyncUnexpectedErrorFormat, ex.Message), 0, 0, 0, 0, 0, 0);
        }
    }

    public async Task<SyncSummary> SyncExpensesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var backendError = await EnsureBackendAsync(cancellationToken);
            if (backendError is not null)
            {
                return new SyncSummary(false, backendError, 0, 0, 0, 0, 0, 0);
            }

            var remoteExpenses = await _backendClient.GetExpensesAsync(includeDeleted: true, cancellationToken: cancellationToken);
            var remoteById = remoteExpenses.ToDictionary(e => e.Id);

            var localProducts = await _context.Products.ToListAsync(cancellationToken);
            var productsById = localProducts.ToDictionary(p => p.Id);
            var productsByRemoteId = localProducts.Where(p => p.RemoteId.HasValue).ToDictionary(p => p.RemoteId!.Value);

            var localExpenses = await _context.Expenses.ToListAsync(cancellationToken);
            var localByRemoteId = localExpenses.Where(e => e.RemoteId.HasValue).ToDictionary(e => e.RemoteId!.Value);

            var pulled = remoteExpenses.Count;
            var createdLocal = 0;
            var updatedLocal = 0;

            foreach (var remote in remoteExpenses)
            {
                if (!productsByRemoteId.TryGetValue(remote.ProductId, out var localProduct))
                {
                    continue;
                }

                if (localByRemoteId.TryGetValue(remote.Id, out var localExpense))
                {
                    if (ToUtc(remote.UpdatedAt) > ToUtc(localExpense.UpdatedAt))
                    {
                        ApplyRemoteExpense(localExpense, localProduct, remote);
                        updatedLocal++;
                    }
                }
                else
                {
                    var expense = new Expense
                    {
                        ProductId = localProduct.Id,
                        Ts = ToUtc(remote.Ts),
                        Qty = remote.Qty,
                        Unit = remote.Unit,
                        UnitPrice = remote.UnitPrice,
                        Coef = remote.Coef,
                        Total = remote.Total,
                        Source = remote.Source,
                        RemoteId = remote.Id,
                        UpdatedAt = ToUtc(remote.UpdatedAt),
                    };
                    await _context.Expenses.AddAsync(expense, cancellationToken);
                    localByRemoteId[remote.Id] = expense;
                    createdLocal++;
                }
            }

            if (createdLocal > 0 || updatedLocal > 0)
            {
                await _context.SaveChangesAsync(cancellationToken);
            }

            var pushed = 0;
            var createdRemote = 0;
            var updatedRemote = 0;

        foreach (var local in localExpenses)
        {
            if (!productsById.TryGetValue(local.ProductId, out var localProduct) || !localProduct.RemoteId.HasValue)
            {
                continue;
            }

            if (local.RemoteId.HasValue && remoteById.TryGetValue(local.RemoteId.Value, out var remote))
            {
                if (local.IsDeleted)
                {
                    if (!remote.IsDeleted)
                    {
                        if (await _backendClient.DeleteExpenseAsync(remote.Id, cancellationToken))
                        {
                            updatedRemote++;
                        }
                        pushed++;
                    }
                    continue;
                }

                if (remote.IsDeleted && !local.IsDeleted)
                {
                    var restored = await _backendClient.RestoreExpenseAsync(remote.Id, cancellationToken);
                    if (restored is not null)
                    {
                        remote = restored;
                        remoteById[restored.Id] = restored;
                    }
                }

                if (ToUtc(local.UpdatedAt) > ToUtc(remote.UpdatedAt))
                {
                    var payload = BuildExpensePayload(local, localProduct.RemoteId.Value);
                    var updated = await _backendClient.UpdateExpenseAsync(remote.Id, payload, cancellationToken);
                    if (updated is not null)
                        {
                            local.RemoteId = updated.Id;
                            local.UpdatedAt = ToUtc(updated.UpdatedAt);
                            updatedRemote++;
                    }
                    pushed++;
                }
                continue;
            }

            if (local.IsDeleted)
            {
                continue;
            }

            var createPayload = BuildExpensePayload(local, localProduct.RemoteId.Value);
            var created = await _backendClient.CreateExpenseAsync(createPayload, cancellationToken);
            if (created is not null)
            {
                local.RemoteId = created.Id;
                local.UpdatedAt = ToUtc(created.UpdatedAt);
                createdRemote++;
            }
            pushed++;
        }

            if (pushed > 0)
            {
                await _context.SaveChangesAsync(cancellationToken);
            }

            var message = string.Format(
                Strings.SyncExpensesSummaryFormat,
                pulled,
                createdLocal,
                updatedLocal,
                pushed,
                createdRemote,
                updatedRemote);

            return new SyncSummary(true, message, pulled, createdLocal, updatedLocal, pushed, createdRemote, updatedRemote);
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Unexpected error while synchronizing expenses.");
            return new SyncSummary(false, string.Format(Strings.SyncUnexpectedErrorFormat, ex.Message), 0, 0, 0, 0, 0, 0);
        }
    }

    private async Task<string?> EnsureBackendAsync(CancellationToken cancellationToken)
    {
        if (!await _backendClient.PingAsync(cancellationToken))
        {
            return Strings.SyncBackendUnavailableMessage;
        }

        var authenticated = await _backendClient.EnsureAuthenticatedAsync(
            _config.BackendUserEmail,
            _config.BackendUserPassword,
            cancellationToken);

        if (!authenticated)
        {
            return Strings.SyncAuthFailedMessage;
        }

        return null;
    }

    private static DesktopProductCreate BuildProductPayload(Product local) => new()
    {
        Name = local.Name,
        Unit = local.Unit,
        Coef = local.Coef,
        BasePrice = local.BasePrice,
        Supplier = local.Supplier,
        Note = local.Note
    };

    private static DesktopExpenseCreate BuildExpensePayload(Expense local, int remoteProductId) => new()
    {
        ProductId = remoteProductId,
        Ts = ToUtc(local.Ts),
        Qty = local.Qty,
        Unit = local.Unit,
        UnitPrice = local.UnitPrice,
        Coef = local.Coef,
        Source = local.Source
    };

    private static void ApplyRemoteExpense(Expense target, Product product, DesktopExpense remote)
    {
        target.ProductId = product.Id;
        target.Ts = ToUtc(remote.Ts);
        target.Qty = remote.Qty;
        target.Unit = remote.Unit;
        target.UnitPrice = remote.UnitPrice;
        target.Coef = remote.Coef;
        target.Total = remote.Total;
        target.Source = remote.Source;
        target.RemoteId = remote.Id;
        target.UpdatedAt = ToUtc(remote.UpdatedAt);
        target.IsDeleted = remote.IsDeleted;
        target.DeletedAt = remote.DeletedAt.HasValue ? ToUtc(remote.DeletedAt.Value) : null;
    }

    private static DateTime ToUtc(DateTime value) =>
        value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
        };
}
