using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Inventory.Application.Common;
using Inventory.Application.DTOs.Auth;
using Inventory.Application.DTOs.Categories;
using Inventory.Application.DTOs.Dashboard;
using Inventory.Application.DTOs.Inventory;
using Inventory.Application.DTOs.Orders;
using Inventory.Application.DTOs.Products;
using Inventory.IntegrationTests.Infrastructure;

namespace Inventory.IntegrationTests;

public class ApiEndToEndTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public ApiEndToEndTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    private async Task<string> LoginAsAdminAsync()
    {
        var resp = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest("admin@inventoryflow.local", "Admin123!"));
        resp.EnsureSuccessStatusCode();
        var auth = await resp.Content.ReadFromJsonAsync<AuthResponse>();
        return auth!.Token;
    }

    [Fact]
    public async Task Auth_RegisterLoginAndRoleAuthorization_ShouldWork()
    {
        // Unauthenticated request rejected
        var unauthResp = await _client.GetAsync("/api/products");
        Assert.Equal(HttpStatusCode.Unauthorized, unauthResp.StatusCode);

        // Register assigns Employee role
        var uniqueEmail = $"emp_{Guid.NewGuid():N}@test.local";
        var regResp = await _client.PostAsJsonAsync("/api/auth/register", new RegisterRequest("Test Employee", uniqueEmail, "StrongPass1"));
        Assert.Equal(HttpStatusCode.Created, regResp.StatusCode);
        var regAuth = await regResp.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(regAuth);
        Assert.Equal("Employee", regAuth!.User.Role);

        // Employee cannot call Admin-only endpoint
        using var empReq = new HttpRequestMessage(HttpMethod.Get, "/api/auth/users");
        empReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", regAuth.Token);
        var forbiddenResp = await _client.SendAsync(empReq);
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenResp.StatusCode);

        // Admin can call /api/auth/users
        var adminToken = await LoginAsAdminAsync();
        using var adminReq = new HttpRequestMessage(HttpMethod.Get, "/api/auth/users");
        adminReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var okResp = await _client.SendAsync(adminReq);
        Assert.Equal(HttpStatusCode.OK, okResp.StatusCode);
    }

    [Fact]
    public async Task CategoriesAndProducts_CrudAndInvalidCategoryDelete_ShouldEnforceRules()
    {
        var token = await LoginAsAdminAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Create category
        var catResp = await _client.PostAsJsonAsync("/api/categories", new CreateCategoryRequest($"TestCat-{Guid.NewGuid():N}"[..18], "Temp"));
        Assert.Equal(HttpStatusCode.Created, catResp.StatusCode);
        var category = await catResp.Content.ReadFromJsonAsync<CategoryDto>();
        Assert.NotNull(category);

        // Create product under that category with 0 initial stock (so it can be cleanly deleted later)
        var sku = $"TST-{Guid.NewGuid():N}"[..12].ToUpperInvariant();
        var prodResp = await _client.PostAsJsonAsync("/api/products", new CreateProductRequest(
            sku, "Test Router", "Enterprise router", category!.Id, 100m, 199m, 3, null, true, 0, null));
        Assert.Equal(HttpStatusCode.Created, prodResp.StatusCode);
        var product = await prodResp.Content.ReadFromJsonAsync<ProductDto>();
        Assert.NotNull(product);
        Assert.Equal(0, product!.CurrentStock);

        // Deleting category with products must fail with 409 Conflict
        var delCatFail = await _client.DeleteAsync($"/api/categories/{category.Id}");
        Assert.Equal(HttpStatusCode.Conflict, delCatFail.StatusCode);

        // Delete product without history succeeds, then deleting empty category succeeds
        var delProdOk = await _client.DeleteAsync($"/api/products/{product.Id}");
        Assert.Equal(HttpStatusCode.NoContent, delProdOk.StatusCode);

        var delCatOk = await _client.DeleteAsync($"/api/categories/{category.Id}");
        Assert.Equal(HttpStatusCode.NoContent, delCatOk.StatusCode);

        // Product with initial stock history cannot be deleted (409 Conflict)
        var stockedSku = $"STK-{Guid.NewGuid():N}"[..12].ToUpperInvariant();
        var stockedProdResp = await _client.PostAsJsonAsync("/api/products", new CreateProductRequest(
            stockedSku, "Stocked Item", null, 1, 10m, 20m, 2, null, true, 5, 1));
        stockedProdResp.EnsureSuccessStatusCode();
        var stockedProd = (await stockedProdResp.Content.ReadFromJsonAsync<ProductDto>())!;
        var delStockedFail = await _client.DeleteAsync($"/api/products/{stockedProd.Id}");
        Assert.Equal(HttpStatusCode.Conflict, delStockedFail.StatusCode);
    }

    [Fact]
    public async Task Orders_CreateConfirmCancel_ShouldUpdateAndRestoreInventoryAtomically()
    {
        var token = await LoginAsAdminAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Create dedicated product with 10 units in warehouse 1
        var sku = $"ORD-{Guid.NewGuid():N}"[..12].ToUpperInvariant();
        var prodResp = await _client.PostAsJsonAsync("/api/products", new CreateProductRequest(
            sku, "Order Test Switch", null, 1, 80m, 150m, 2, null, true, 10, 1));
        prodResp.EnsureSuccessStatusCode();
        var product = (await prodResp.Content.ReadFromJsonAsync<ProductDto>())!;

        // Exceeding stock fails with 409
        var overOrderResp = await _client.PostAsJsonAsync("/api/orders", new CreateOrderRequest(
            1, 0m, "Too many", new[] { new CreateOrderItemRequest(product.Id, 1, 25) }));
        Assert.Equal(HttpStatusCode.Conflict, overOrderResp.StatusCode);

        // Create valid order for 4 units with 10% discount -> 4 * 150 * 0.9 = 540.00
        var createResp = await _client.PostAsJsonAsync("/api/orders", new CreateOrderRequest(
            1, 10m, "Integration order", new[] { new CreateOrderItemRequest(product.Id, 1, 4) }));
        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
        var order = (await createResp.Content.ReadFromJsonAsync<OrderDetailDto>())!;
        Assert.Equal("Pending", order.Status);
        Assert.Equal(540.00m, order.GrandTotal);

        // Confirm deducts stock: 10 -> 6
        var confirmResp = await _client.PostAsync($"/api/orders/{order.Id}/confirm", null);
        Assert.Equal(HttpStatusCode.OK, confirmResp.StatusCode);
        var afterConfirmProd = await _client.GetFromJsonAsync<ProductDetailDto>($"/api/products/{product.Id}");
        Assert.Equal(6, afterConfirmProd!.CurrentStock);

        // Cancel restores stock: 6 -> 10
        var cancelResp = await _client.PostAsync($"/api/orders/{order.Id}/cancel", null);
        Assert.Equal(HttpStatusCode.OK, cancelResp.StatusCode);
        var afterCancelProd = await _client.GetFromJsonAsync<ProductDetailDto>($"/api/products/{product.Id}");
        Assert.Equal(10, afterCancelProd!.CurrentStock);
    }

    [Fact]
    public async Task Inventory_AndDashboard_ShouldReflectSeededAndMutatedData()
    {
        var token = await LoginAsAdminAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var summary = await _client.GetFromJsonAsync<DashboardSummaryDto>("/api/dashboard/summary");
        Assert.NotNull(summary);
        Assert.True(summary!.TotalProducts >= 12);
        Assert.True(summary.TotalRevenue > 0);

        var stockPage = await _client.GetFromJsonAsync<PagedResult<WarehouseStockItemDto>>("/api/inventory?page=1&pageSize=10");
        Assert.NotNull(stockPage);
        Assert.NotEmpty(stockPage!.Items);
    }
}
