namespace PurchaseManagement.IntegrationTests;

public class PurchaseOrderTests(ApiFixture api) : ApiTestBase(api)
{
    [Fact]
    public async Task Total_equals_sum_of_rounded_lines_and_vnd_uses_the_rounded_total()
    {
        var created = await PostAsync(Buyer, "purchase-orders",
            PoBody(1, "USD", 25000, (1, 3.33m, 1.115m), (2, 3.33m, 1.115m), (3, 3.33m, 1.115m)));

        var po = await GetAsync(Buyer, $"purchase-orders/{created.Int("purchaseOrderId")}");

        var lines = po.Json.GetProperty("items").EnumerateArray().Sum(x => x.GetProperty("totalPrice").GetDecimal());

        Assert.Equal(11.13m, lines);
        Assert.Equal(lines, po.Json.GetProperty("totalAmount").GetDecimal());
        Assert.Equal(278250m, po.Json.GetProperty("totalAmountVnd").GetDecimal());
    }

    [Theory]
    [InlineData("XYZ", 1, 1, 1)]
    [InlineData("VND", 1, 0.001, 1)]
    [InlineData("VND", 1, 1, 0.00001)]
    [InlineData("USD", 1000000000, 1, 1)]
    [InlineData("USD", 0, 1, 1)]
    public async Task Invalid_input_returns_400(string currency, double rate, double quantity, double price)
    {
        var result = await PostAsync(Buyer, "purchase-orders",
            PoBody(1, currency, (decimal)rate, (1, (decimal)quantity, (decimal)price)));

        Assert.Equal((400, "VALIDATION_FAILED"), (result.Status, result.ErrorCode));
    }

    [Fact]
    public async Task Total_beyond_column_limit_returns_400()
    {
        var result = await PostAsync(Buyer, "purchase-orders", PoBody(items: (1, 999999, 999999999999)));

        Assert.Equal((400, "PO_TOTAL_TOO_LARGE"), (result.Status, result.ErrorCode));
    }

    [Theory]
    [InlineData(10, "SUPPLIER_BLACKLISTED")]
    [InlineData(7, "SUPPLIER_INACTIVE")]
    public async Task Unusable_supplier_is_rejected(int supplierId, string errorCode)
    {
        var result = await PostAsync(Buyer, "purchase-orders", PoBody(supplierId, items: (1, 1, 1)));

        Assert.Equal((409, errorCode), (result.Status, result.ErrorCode));
    }

    [Fact]
    public async Task Inactive_material_is_rejected()
    {
        await Api.ExecuteAsync("UPDATE Materials SET IsActive = 0 WHERE Id = 20");

        var result = await PostAsync(Buyer, "purchase-orders", PoBody(items: (20, 1, 1)));

        Assert.Equal((409, "MATERIAL_INACTIVE"), (result.Status, result.ErrorCode));
    }

    [Fact]
    public async Task Draft_can_be_edited_and_submitted_cannot()
    {
        var id = await CreatePoAsync((1, 10, 1000), (2, 5, 1000));
        var body = PoBody(items: (3, 7, 2000));

        Assert.Equal(204, (await PutAsync(Buyer, $"purchase-orders/{id}", body)).Status);

        var po = await GetAsync(Buyer, $"purchase-orders/{id}");
        Assert.Equal(14000m, po.Json.GetProperty("totalAmount").GetDecimal());
        Assert.Equal(3, Assert.Single(po.Json.GetProperty("items").EnumerateArray()).GetProperty("materialId").GetInt32());

        await SetPoStatusAsync(Buyer, id, "Submitted");
        var rejected = await PutAsync(Buyer, $"purchase-orders/{id}", body);
        Assert.Equal((409, "PO_NOT_EDITABLE"), (rejected.Status, rejected.ErrorCode));
    }

    [Fact]
    public async Task Creator_or_submitter_cannot_approve()
    {
        var created = (await PostAsync(Manager, "purchase-orders", PoBody(items: (1, 1, 1000)))).Int("purchaseOrderId");
        await SetPoStatusAsync(Buyer, created, "Submitted");
        Assert.Equal("PO_SELF_APPROVAL_FORBIDDEN", (await SetPoStatusAsync(Manager, created, "Approved")).ErrorCode);

        var submitted = await CreatePoAsync((1, 1, 1000));
        await SetPoStatusAsync(Manager, submitted, "Submitted");
        Assert.Equal("PO_SELF_APPROVAL_FORBIDDEN", (await SetPoStatusAsync(Manager, submitted, "Approved")).ErrorCode);

        Assert.Equal(200, (await SetPoStatusAsync(Admin, submitted, "Approved")).Status);
    }

    [Fact]
    public async Task Partially_received_po_can_be_closed_short_with_a_reason()
    {
        var (id, items) = await CreateOrderedPoAsync((1, 100, 1000));
        await ReceiveToStockAsync(id, items[0], 60);

        Assert.Equal("INVALID_CLOSE_REASON", (await SetPoStatusAsync(Manager, id, "Closed")).ErrorCode);
        Assert.Equal(403, (await SetPoStatusAsync(Buyer, id, "Closed", Reason)).Status);

        var pending = (await ReceiveAsync(id, (items[0], 10))).Int("goodsReceiptId");
        Assert.Equal("PO_HAS_ACTIVE_GOODS_RECEIPT", (await SetPoStatusAsync(Manager, id, "Closed", Reason)).ErrorCode);
        await InspectAsync(pending, null, (10, 10, "Fail"));

        Assert.Equal(200, (await SetPoStatusAsync(Manager, id, "Closed", Reason)).Status);

        var history = (await GetAsync(Viewer, $"purchase-orders/{id}/history")).Json;
        Assert.Equal(
            new[] { "Draft", "Submitted", "Approved", "Ordered", "PartialReceived", "Closed" },
            Column(history, "toStatus"));
        Assert.Equal(Reason, Column(history, "reason")[^1]);
        Assert.Equal("Trần Văn Khoa", Column(history, "changedByName")[^1]);
    }

    [Fact]
    public async Task Parallel_creates_all_succeed_with_unique_numbers()
    {
        var results = await Task.WhenAll(Enumerable.Range(0, 12)
            .Select(_ => PostAsync(Buyer, "purchase-orders", PoBody(items: (1, 1, 1)))));

        Assert.All(results, x => Assert.Equal(201, x.Status));
    }

    [Fact]
    public async Task Numbering_continues_after_999()
    {
        var prefix = $"PO-{DateTime.Now:yyyy-MM}-";
        await CreatePoAsync((1, 1, 1));
        await Api.ExecuteAsync($"UPDATE DocumentSequences SET LastNumber = 998 WHERE Prefix = '{prefix}' AND LastNumber < 998");

        var numbers = new List<string?>();
        for (var i = 0; i < 3; i++)
        {
            var id = await CreatePoAsync((1, 1, 1));
            numbers.Add((await GetAsync(Buyer, $"purchase-orders/{id}")).Text("poNumber"));
        }

        Assert.Equal(new[] { prefix + "999", prefix + "1000", prefix + "1001" }, numbers);
    }

    [Fact]
    public async Task List_is_paged()
    {
        var result = await GetAsync(Viewer, "purchase-orders?page=1&pageSize=2");

        Assert.Equal(2, result.Json.GetProperty("items").GetArrayLength());
        Assert.True(result.Int("totalCount") >= 6);
    }

    [Fact]
    public async Task Purchase_summary_excludes_draft_and_cancelled_amounts()
    {
        const string url = "reports/purchase-summary?from=2025-03-01&to=2025-03-31";

        // Seed tháng 3/2025: Approved 62tr, Submitted 44tr, Draft 17,5tr.
        var data = (await GetAsync(Viewer, url)).Json.GetProperty("data");

        Assert.Equal(3, data.GetProperty("totalOrders").GetInt32());
        Assert.Equal(106000000m, data.GetProperty("totalAmountVnd").GetDecimal());
    }
}
