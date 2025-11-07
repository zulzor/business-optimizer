using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;

namespace BizOptimizer.Interop;

// DTO модели для API
public class DesktopProduct
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public decimal Coef { get; set; } = 1.0m;
    public decimal BasePrice { get; set; }
    public string? Supplier { get; set; }
    public string? Note { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class DesktopProductCreate
{
    public string Name { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public decimal Coef { get; set; } = 1.0m;
    public decimal BasePrice { get; set; }
    public string? Supplier { get; set; }
    public string? Note { get; set; }
}

public class DesktopExpense
{
    public int Id { get; set; }
    public DateTime Ts { get; set; }
    public int ProductId { get; set; }
    public decimal Qty { get; set; }
    public string Unit { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public decimal Coef { get; set; }
    public decimal Total { get; set; }
    public string Source { get; set; } = string.Empty;
    public DateTime UpdatedAt { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
}

public class DesktopExpenseCreate
{
    public int ProductId { get; set; }
    public DateTime Ts { get; set; } = DateTime.UtcNow;
    public decimal Qty { get; set; }
    public string Unit { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public decimal Coef { get; set; } = 1.0m;
    public string Source { get; set; } = "desktop";
}

public class DesktopPriceHistory
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public decimal OldPrice { get; set; }
    public decimal NewPrice { get; set; }
    public string Source { get; set; } = string.Empty;
    public DateTime ChangedAt { get; set; }
}

public class AuthToken
{
    public string AccessToken { get; set; } = string.Empty;
    public string TokenType { get; set; } = string.Empty;
}

public class DesktopCategory
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public int OwnerId { get; set; }
}

public class DesktopIngredient
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public decimal CurrentStock { get; set; }
    public int OwnerId { get; set; }
}

public class SyncResult
{
    public string Status { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
    public SyncStatistics? Statistics { get; set; }
}

public class SyncStatistics
{
    public int Products { get; set; }
    public int Expenses { get; set; }
    public int Categories { get; set; }
    public int Ingredients { get; set; }
}

public interface IBackendClient
{
    Task<bool> PingAsync(CancellationToken cancellationToken = default);
    Task<string?> AuthenticateAsync(string email, string password, CancellationToken cancellationToken = default);
    Task<bool> EnsureAuthenticatedAsync(string email, string password, CancellationToken cancellationToken = default);

    
    // Products
    Task<List<DesktopProduct>> GetProductsAsync(CancellationToken cancellationToken = default);
    Task<DesktopProduct?> CreateProductAsync(DesktopProductCreate product, CancellationToken cancellationToken = default);
    Task<DesktopProduct?> UpdateProductAsync(int id, DesktopProductCreate product, CancellationToken cancellationToken = default);
    Task<bool> DeleteProductAsync(int id, CancellationToken cancellationToken = default);
    
    // Expenses
    Task<List<DesktopExpense>> GetExpensesAsync(bool includeDeleted = false, DateTime? updatedAfter = null, CancellationToken cancellationToken = default);
    Task<DesktopExpense?> CreateExpenseAsync(DesktopExpenseCreate expense, CancellationToken cancellationToken = default);
    Task<DesktopExpense?> UpdateExpenseAsync(int id, DesktopExpenseCreate expense, CancellationToken cancellationToken = default);
    Task<bool> DeleteExpenseAsync(int id, CancellationToken cancellationToken = default);
    Task<DesktopExpense?> RestoreExpenseAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> PurgeExpenseAsync(int id, CancellationToken cancellationToken = default);
    
    // Categories
    Task<List<DesktopCategory>> GetCategoriesAsync(CancellationToken cancellationToken = default);
    
    // Ingredients
    Task<List<DesktopIngredient>> GetIngredientsAsync(CancellationToken cancellationToken = default);
    
    // Price History
    Task<List<DesktopPriceHistory>> GetPriceHistoryAsync(int productId, CancellationToken cancellationToken = default);
    
    // Sync
    Task<SyncResult?> SyncDataAsync(CancellationToken cancellationToken = default);
    
    // Health
    Task<bool> CheckDesktopHealthAsync(CancellationToken cancellationToken = default);
}

public class BackendClient : IBackendClient
{
    private readonly HttpClient _httpClient;
    private string? _authToken;
    private static readonly JsonSerializerOptions SnakeCaseJsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        DictionaryKeyPolicy = JsonNamingPolicy.SnakeCaseLower,
    };

    public BackendClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<bool> PingAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _httpClient.GetAsync("/health", cancellationToken);
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }

    public async Task<string?> AuthenticateAsync(string email, string password, CancellationToken cancellationToken = default)
    {
        try
        {
            var formData = new FormUrlEncodedContent(new[]
            {
                new KeyValuePair<string, string>("username", email),
                new KeyValuePair<string, string>("password", password)
            });

            using var response = await _httpClient.PostAsync("/auth/token", formData, cancellationToken);
            
            if (!response.IsSuccessStatusCode)
                return null;

            var json = await response.Content.ReadAsStringAsync(cancellationToken);
            var tokenResponse = JsonSerializer.Deserialize<AuthToken>(json, new JsonSerializerOptions 
            { 
                PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower 
            });

            _authToken = tokenResponse?.AccessToken;
            
            if (!string.IsNullOrEmpty(_authToken))
            {
                _httpClient.DefaultRequestHeaders.Authorization = 
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _authToken);
            }

            return _authToken;
        }
        catch
        {
            return null;
        }
    }

    public async Task<bool> EnsureAuthenticatedAsync(string email, string password, CancellationToken cancellationToken = default)
    {
        if (!string.IsNullOrEmpty(_authToken))
        {
            return true;
        }

        var token = await AuthenticateAsync(email, password, cancellationToken);
        return !string.IsNullOrEmpty(token);
    }

    public async Task<List<DesktopProduct>> GetProductsAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var products = await _httpClient.GetFromJsonAsync<List<DesktopProduct>>("/desktop/products", SnakeCaseJsonOptions, cancellationToken);
            return products ?? new List<DesktopProduct>();
        }
        catch
        {
            return new List<DesktopProduct>();
        }
    }

    public async Task<DesktopProduct?> CreateProductAsync(DesktopProductCreate product, CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _httpClient.PostAsJsonAsync("/desktop/products", product, SnakeCaseJsonOptions, cancellationToken);
            
            if (!response.IsSuccessStatusCode)
                return null;

            return await response.Content.ReadFromJsonAsync<DesktopProduct>(SnakeCaseJsonOptions, cancellationToken);
        }
        catch
        {
            return null;
        }
    }

    public async Task<DesktopProduct?> UpdateProductAsync(int id, DesktopProductCreate product, CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _httpClient.PutAsJsonAsync($"/desktop/products/{id}", product, SnakeCaseJsonOptions, cancellationToken);
            
            if (!response.IsSuccessStatusCode)
                return null;

            return await response.Content.ReadFromJsonAsync<DesktopProduct>(SnakeCaseJsonOptions, cancellationToken);
        }
        catch
        {
            return null;
        }
    }

    public async Task<bool> DeleteProductAsync(int id, CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _httpClient.DeleteAsync($"/desktop/products/{id}", cancellationToken);
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }

    public async Task<List<DesktopExpense>> GetExpensesAsync(bool includeDeleted = false, DateTime? updatedAfter = null, CancellationToken cancellationToken = default)
    {
        try
        {
            var url = $"/desktop/expenses?include_deleted={(includeDeleted ? "true" : "false")}";
            if (updatedAfter.HasValue)
            {
                url += $"&updated_after={Uri.EscapeDataString(updatedAfter.Value.ToString("O"))}";
            }
            var expenses = await _httpClient.GetFromJsonAsync<List<DesktopExpense>>(url, SnakeCaseJsonOptions, cancellationToken);
            return expenses ?? new List<DesktopExpense>();
        }
        catch
        {
            return new List<DesktopExpense>();
        }
    }

    public async Task<DesktopExpense?> CreateExpenseAsync(DesktopExpenseCreate expense, CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _httpClient.PostAsJsonAsync("/desktop/expenses", expense, SnakeCaseJsonOptions, cancellationToken);
            
            if (!response.IsSuccessStatusCode)
                return null;

            return await response.Content.ReadFromJsonAsync<DesktopExpense>(SnakeCaseJsonOptions, cancellationToken);
        }
        catch
        {
            return null;
        }
    }

    public async Task<DesktopExpense?> UpdateExpenseAsync(int id, DesktopExpenseCreate expense, CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _httpClient.PutAsJsonAsync($"/desktop/expenses/{id}", expense, SnakeCaseJsonOptions, cancellationToken);

            if (!response.IsSuccessStatusCode)
                return null;

            return await response.Content.ReadFromJsonAsync<DesktopExpense>(SnakeCaseJsonOptions, cancellationToken);
        }
        catch
        {
            return null;
        }
    }

    public async Task<bool> DeleteExpenseAsync(int id, CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _httpClient.DeleteAsync($"/desktop/expenses/{id}", cancellationToken);
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }

    public async Task<DesktopExpense?> RestoreExpenseAsync(int id, CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _httpClient.PostAsync($"/desktop/expenses/{id}/restore", null, cancellationToken);

            if (!response.IsSuccessStatusCode)
                return null;

            return await response.Content.ReadFromJsonAsync<DesktopExpense>(SnakeCaseJsonOptions, cancellationToken);
        }
        catch
        {
            return null;
        }
    }

    public async Task<bool> PurgeExpenseAsync(int id, CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _httpClient.DeleteAsync($"/desktop/expenses/{id}/purge", cancellationToken);
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }

    public async Task<List<DesktopCategory>> GetCategoriesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var categories = await _httpClient.GetFromJsonAsync<List<DesktopCategory>>("/desktop/categories", SnakeCaseJsonOptions, cancellationToken);
            return categories ?? new List<DesktopCategory>();
        }
        catch
        {
            return new List<DesktopCategory>();
        }
    }

    public async Task<List<DesktopIngredient>> GetIngredientsAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var ingredients = await _httpClient.GetFromJsonAsync<List<DesktopIngredient>>("/desktop/ingredients", SnakeCaseJsonOptions, cancellationToken);
            return ingredients ?? new List<DesktopIngredient>();
        }
        catch
        {
            return new List<DesktopIngredient>();
        }
    }

    public async Task<List<DesktopPriceHistory>> GetPriceHistoryAsync(int productId, CancellationToken cancellationToken = default)
    {
        try
        {
            var history = await _httpClient.GetFromJsonAsync<List<DesktopPriceHistory>>($"/desktop/price-history/{productId}", SnakeCaseJsonOptions, cancellationToken);
            return history ?? new List<DesktopPriceHistory>();
        }
        catch
        {
            return new List<DesktopPriceHistory>();
        }
    }

    public async Task<SyncResult?> SyncDataAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _httpClient.PostAsync("/desktop/sync", null, cancellationToken);
            
            if (!response.IsSuccessStatusCode)
                return null;

            return await response.Content.ReadFromJsonAsync<SyncResult>(SnakeCaseJsonOptions, cancellationToken);
        }
        catch
        {
            return null;
        }
    }

    public async Task<bool> CheckDesktopHealthAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _httpClient.GetAsync("/desktop/health", cancellationToken);
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }
}
