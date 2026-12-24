using System.Net.Http.Json;
using System.Text.Json;

namespace PurchaseManagement.IntegrationTests;

[Collection("api")]
public abstract class ApiTestBase
{
    protected const string Buyer = "buyer01";
    protected const string Manager = "purchase.mgr";
    protected const string Warehouse = "warehouse01";
    protected const string Admin = "admin";
    protected const string Viewer = "viewer";

    protected const string Reason = "Lý do dùng cho kiểm thử";

    protected ApiTestBase(ApiFixture api)
    {
        Api = api;
    }

    protected ApiFixture Api { get; }

    protected static DateOnly Today => DateOnly.FromDateTime(DateTime.Today);

    protected async Task<ApiResult> SendAsync(
        string account, HttpMethod method, string path, object? body = null)
    {
        var client = await Api.AsAsync(account);

        using var request = new HttpRequestMessage(method, "/api/" + path)
        {
            Content = body is null ? null : JsonContent.Create(body)
        };

        return await ApiResult.FromAsync(await client.SendAsync(request));
    }

    protected Task<ApiResult> GetAsync(string account, string path) => SendAsync(account, HttpMethod.Get, path);

    protected Task<ApiResult> PostAsync(string account, string path, object? body = null) => SendAsync(account, HttpMethod.Post, path, body);

    protected Task<ApiResult> PutAsync(string account, string path, object? body = null) => SendAsync(account, HttpMethod.Put, path, body);

    protected static object PoBody(
        int supplierId = 1,
        string currency = "VND",
        decimal exchangeRate = 1,
        params (int MaterialId, decimal Quantity, decimal UnitPrice)[] items)
    {
        return new
        {
            supplierId,
            orderDate = Today,
            expectedDeliveryDate = Today.AddDays(5),
            currency,
            exchangeRate,
            items = items.Select(x => new { materialId = x.MaterialId, quantity = x.Quantity, unitPrice = x.UnitPrice })
        };
    }

    protected Task<ApiResult> SetPoStatusAsync(string account, int id, string newStatus, string? closeReason = null)
    {
        return PutAsync(account, $"purchase-orders/{id}/status", new { newStatus, closeReason });
    }

    protected async Task<int> CreatePoAsync(params (int, decimal, decimal)[] items)
    {
        var result = await PostAsync(Buyer, "purchase-orders", PoBody(items: items));
        Assert.Equal(201, result.Status);

        return result.Int("purchaseOrderId");
    }

    protected async Task<(int Id, int[] ItemIds)> CreateOrderedPoAsync(params (int, decimal, decimal)[] items)
    {
        var id = await CreatePoAsync(items);

        Assert.Equal(200, (await SetPoStatusAsync(Buyer, id, "Submitted")).Status);
        Assert.Equal(200, (await SetPoStatusAsync(Manager, id, "Approved")).Status);
        Assert.Equal(200, (await SetPoStatusAsync(Buyer, id, "Ordered")).Status);

        var po = await GetAsync(Buyer, $"purchase-orders/{id}");

        return (id, po.Json.GetProperty("items").EnumerateArray()
            .Select(x => x.GetProperty("id").GetInt32()).Order().ToArray());
    }

    protected Task<ApiResult> ReceiveAsync(int poId, params (int PoItemId, decimal Quantity)[] items)
    {
        return PostAsync(Warehouse, "goods-receipts", new
        {
            purchaseOrderId = poId,
            receiptDate = Today,
            items = items.Select(x => new { purchaseOrderItemId = x.PoItemId, receivedQty = x.Quantity })
        });
    }

    protected async Task<ApiResult> InspectAsync(
        int grnId, bool? acceptConditionalPass, params (decimal Sample, decimal Failed, string Result)[] lines)
    {
        var grn = await GetAsync(Warehouse, $"goods-receipts/{grnId}");

        var ids = grn.Json.GetProperty("items").EnumerateArray()
            .Select(x => x.GetProperty("id").GetInt32()).Order().ToArray();

        return await PutAsync(Warehouse, $"goods-receipts/{grnId}/qc", new
        {
            acceptConditionalPass,
            items = ids.Zip(lines, (id, x) => new
            {
                goodsReceiptItemId = id,
                sampleQty = x.Sample,
                passedQty = x.Sample - x.Failed,
                failedQty = x.Failed,
                failureReason = x.Failed > 0 ? "Hàng lỗi" : null,
                result = x.Result
            })
        });
    }

    protected Task<ApiResult> UpdateStockAsync(int grnId) => PutAsync(Warehouse, $"goods-receipts/{grnId}/update-stock");

    /// <summary>Nhận, QC đạt và nhập kho; trả về ID phiếu.</summary>
    protected async Task<int> ReceiveToStockAsync(int poId, int poItemId, decimal quantity)
    {
        var grnId = (await ReceiveAsync(poId, (poItemId, quantity))).Int("goodsReceiptId");

        Assert.Equal(204, (await InspectAsync(grnId, null, (quantity, 0, "Pass"))).Status);
        Assert.Equal(204, (await UpdateStockAsync(grnId)).Status);

        return grnId;
    }

    protected async Task<decimal> StockAsync(int materialId)
    {
        return (await GetAsync(Viewer, $"materials/{materialId}")).Json.GetProperty("currentStock").GetDecimal();
    }

    protected async Task<string?> StatusAsync(string path) => (await GetAsync(Buyer, path)).Text("status");

    protected async Task<int> CreateQuotationAsync(int supplierId = 1, decimal? unitPrice = 1000, int? deliveryDays = 3, int materialId = 1)
    {
        var result = await PostAsync(Buyer, "quotations", new
        {
            supplierId,
            validUntilDate = Today.AddDays(10),
            items = new[] { new { materialId, requestedQty = 5, unitPrice, currency = "VND", deliveryDays } }
        });

        Assert.Equal(201, result.Status);

        return result.Int("id");
    }

    protected Task<ApiResult> SetQuotationStatusAsync(string account, int id, string status) =>
        PutAsync(account, $"quotations/{id}/status", new { status });

    protected async Task<int> CreateApprovedQuotationAsync(int supplierId = 1, int materialId = 1)
    {
        var id = await CreateQuotationAsync(supplierId, materialId: materialId);

        Assert.Equal(200, (await SetQuotationStatusAsync(Buyer, id, "Sent")).Status);
        Assert.Equal(200, (await SetQuotationStatusAsync(Buyer, id, "QuoteReceived")).Status);
        Assert.Equal(200, (await SetQuotationStatusAsync(Manager, id, "Approved")).Status);

        return id;
    }

    protected Task<ApiResult> ConvertAsync(int quotationId) =>
        PostAsync(Manager, $"quotations/{quotationId}/convert-to-purchase-order");

    protected static string?[] Column(JsonElement array, string name) =>
        array.EnumerateArray().Select(x => x.GetProperty(name).GetString()).ToArray();
}
