using System;
using System.Collections.Generic;
using BizOptimizer.App.Configuration;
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
            if (!await _backendClient.PingAsync(cancellationToken))
            {
                return new SyncSummary(false, "Backend API Р Р…Р ВµР Т‘Р С•РЎРѓРЎвЂљРЎС“Р С—Р ВµР Р…. Р СџРЎР‚Р С•Р Р†Р ВµРЎР‚РЎРЉРЎвЂљР Вµ, РЎвЂЎРЎвЂљР С• РЎРѓР ВµРЎР‚Р Р†Р ВµРЎР‚ Р В·Р В°Р С—РЎС“РЎвЂ°Р ВµР Р….", 0, 0, 0, 0, 0, 0);
            }

            if (!await _backendClient.EnsureAuthenticatedAsync(
                    _config.BackendUserEmail,
                    _config.BackendUserPassword,
                    cancellationToken))
            {
                return new SyncSummary(false, "Р СњР Вµ РЎС“Р Т‘Р В°Р В»Р С•РЎРѓРЎРЉ Р С—РЎР‚Р С•Р в„–РЎвЂљР С‘ Р В°Р Р†РЎвЂљР С•РЎР‚Р С‘Р В·Р В°РЎвЂ Р С‘РЎР‹ Р Р…Р В° Backend API. Р СџРЎР‚Р С•Р Р†Р ВµРЎР‚РЎРЉРЎвЂљР Вµ Р В»Р С•Р С–Р С‘Р Р… Р С‘ Р С—Р В°РЎР‚Р С•Р В»РЎРЉ.", 0, 0, 0, 0, 0, 0);
            }

            var remoteProducts = await _backendClient.GetProductsAsync(cancellationToken);
            var remoteByName = remoteProducts.ToDictionary(
                p => p.Name.Trim(),
                StringComparer.OrdinalIgnoreCase);

            var localProducts = await _context.Products.ToListAsync(cancellationToken);
            var localByName = localProducts.ToDictionary(
                p => p.Name.Trim(),
                StringComparer.OrdinalIgnoreCase);

            var pulled = remoteProducts.Count;
            var createdLocal = 0;
            var updatedLocal = 0;

            foreach (var remote in remoteProducts)
            {
                var name = remote.Name.Trim();
                if (localByName.TryGetValue(name, out var local))
                {
                    var remoteUpdated = ToUtc(remote.UpdatedAt);
                    var localUpdated = ToUtc(local.UpdatedAt);
                    if (remoteUpdated > localUpdated)
                    {
                        local.Unit = remote.Unit;
                        local.Coef = remote.Coef;
                        local.BasePrice = remote.BasePrice;
                        local.Supplier = remote.Supplier;
                        local.Note = remote.Note;
                        local.UpdatedAt = remoteUpdated;
                        updatedLocal++;
                    }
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
                        UpdatedAt = ToUtc(remote.UpdatedAt),
                    };
                    await _context.Products.AddAsync(product, cancellationToken);
                    localByName[name] = product;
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
                var name = local.Name.Trim();
                var localUpdated = ToUtc(local.UpdatedAt);

                if (!remoteByName.TryGetValue(name, out var remote))
                {
                    var payload = new DesktopProductCreate
                    {
                        Name = local.Name,
                        Unit = local.Unit,
                        Coef = local.Coef,
                        BasePrice = local.BasePrice,
                        Supplier = local.Supplier,
                        Note = local.Note,
                    };

                    var created = await _backendClient.CreateProductAsync(payload, cancellationToken);
                    if (created is not null)
                    {
                        createdRemote++;
                        remoteByName[name] = created;
                    }
                    pushed++;
                    continue;
                }

                var remoteUpdated = ToUtc(remote.UpdatedAt);
                if (localUpdated > remoteUpdated)
                {
                    var payload = new DesktopProductCreate
                    {
                        Name = local.Name,
                        Unit = local.Unit,
                        Coef = local.Coef,
                        BasePrice = local.BasePrice,
                        Supplier = local.Supplier,
                        Note = local.Note,
                    };

                    var updated = await _backendClient.UpdateProductAsync(remote.Id, payload, cancellationToken);
                    if (updated is not null)
                    {
                        updatedRemote++;
                        remoteByName[name] = updated;
                    }
                    pushed++;
                }
            }

            var message = $"Р РЋР С‘Р Р…РЎвЂ¦РЎР‚Р С•Р Р…Р С‘Р В·Р В°РЎвЂ Р С‘РЎРЏ Р В·Р В°Р Р†Р ВµРЎР‚РЎв‚¬Р ВµР Р…Р В°. Р СџР С•Р В»РЎС“РЎвЂЎР ВµР Р…Р С•: {pulled}, Р Т‘Р С•Р В±Р В°Р Р†Р В»Р ВµР Р…Р С• Р В»Р С•Р С”Р В°Р В»РЎРЉР Р…Р С•: {createdLocal}, Р С•Р В±Р Р…Р С•Р Р†Р В»Р ВµР Р…Р С• Р В»Р С•Р С”Р В°Р В»РЎРЉР Р…Р С•: {updatedLocal}, " +
                          $"Р С•РЎвЂљР С—РЎР‚Р В°Р Р†Р В»Р ВµР Р…Р С•: {pushed}, РЎРѓР С•Р В·Р Т‘Р В°Р Р…Р С• Р Р…Р В° РЎРѓР ВµРЎР‚Р Р†Р ВµРЎР‚Р Вµ: {createdRemote}, Р С•Р В±Р Р…Р С•Р Р†Р В»Р ВµР Р…Р С• Р Р…Р В° РЎРѓР ВµРЎР‚Р Р†Р ВµРЎР‚Р Вµ: {updatedRemote}.";
            return new SyncSummary(true, message, pulled, createdLocal, updatedLocal, pushed, createdRemote, updatedRemote);
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Р СњР Вµ РЎС“Р Т‘Р В°Р В»Р С•РЎРѓРЎРЉ Р Р†РЎвЂ№Р С—Р С•Р В»Р Р…Р С‘РЎвЂљРЎРЉ РЎРѓР С‘Р Р…РЎвЂ¦РЎР‚Р С•Р Р…Р С‘Р В·Р В°РЎвЂ Р С‘РЎР‹ РЎвЂљР С•Р Р†Р В°РЎР‚Р С•Р Р†");
            return new SyncSummary(false, $"Р С›РЎв‚¬Р С‘Р В±Р С”Р В° РЎРѓР С‘Р Р…РЎвЂ¦РЎР‚Р С•Р Р…Р С‘Р В·Р В°РЎвЂ Р С‘Р С‘: {ex.Message}", 0, 0, 0, 0, 0, 0);
        }
    }

    private static DateTime ToUtc(DateTime value)
    {
        return value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc),
        };
    }
}

