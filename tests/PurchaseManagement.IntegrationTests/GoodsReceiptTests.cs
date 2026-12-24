namespace PurchaseManagement.IntegrationTests;

public class GoodsReceiptTests(ApiFixture api) : ApiTestBase(api)
{
    [Fact]
    public async Task Partial_receipts_update_stock_ledger_and_po_status()
    {
        var before = await StockAsync(1);
        var (id, items) = await CreateOrderedPoAsync((1, 100, 1000));

        await ReceiveToStockAsync(id, items[0], 60);
        Assert.Equal("PartialReceived", await StatusAsync($"purchase-orders/{id}"));

        Assert.Equal("GRN_EXCEEDS_REMAINING_QTY", (await ReceiveAsync(id, (items[0], 41))).ErrorCode);

        await ReceiveToStockAsync(id, items[0], 40);
        Assert.Equal("FullyReceived", await StatusAsync($"purchase-orders/{id}"));
        Assert.Equal(before + 100, await StockAsync(1));

        var ledger = (await GetAsync(Viewer, "materials/1/stock-transactions?pageSize=2")).Json.GetProperty("items");
        Assert.Equal(new[] { 40m, 60m }, ledger.EnumerateArray().Select(x => x.GetProperty("quantity").GetDecimal()));
        Assert.Equal(before + 100, ledger[0].GetProperty("balanceAfter").GetDecimal());
    }

    [Fact]
    public async Task Stock_cannot_be_updated_before_qc_or_twice()
    {
        var (id, items) = await CreateOrderedPoAsync((1, 10, 1000));
        var grnId = (await ReceiveAsync(id, (items[0], 10))).Int("goodsReceiptId");

        Assert.Equal(409, (await UpdateStockAsync(grnId)).Status);

        await InspectAsync(grnId, null, (10, 0, "Pass"));
        Assert.Equal(204, (await UpdateStockAsync(grnId)).Status);
        Assert.Equal(409, (await UpdateStockAsync(grnId)).Status);
    }

    [Fact]
    public async Task Parallel_stock_updates_add_stock_once()
    {
        var before = await StockAsync(2);
        var (id, items) = await CreateOrderedPoAsync((2, 50, 1000));
        var grnId = (await ReceiveAsync(id, (items[0], 50))).Int("goodsReceiptId");
        await InspectAsync(grnId, null, (50, 0, "Pass"));

        var results = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => UpdateStockAsync(grnId)));

        Assert.Single(results, x => x.Status == 204);
        Assert.All(results, x => Assert.Contains(x.Status, new[] { 204, 409 }));
        Assert.Equal(before + 50, await StockAsync(2));
    }

    [Fact]
    public async Task Parallel_receipts_cannot_exceed_the_ordered_quantity()
    {
        var (id, items) = await CreateOrderedPoAsync((1, 100, 1000));

        var results = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => ReceiveAsync(id, (items[0], 60))));

        Assert.Single(results, x => x.Status == 201);
        Assert.Equal(60m, await Api.ScalarAsync<decimal>(
            $"SELECT SUM(ReceivedQty) FROM GoodsReceiptItems WHERE PurchaseOrderItemId = {items[0]}"));
    }

    [Theory]
    [InlineData("Pass", 10, 10)]
    [InlineData("Pass", 10, 1)]
    [InlineData("Fail", 10, 0)]
    [InlineData("ConditionalPass", 10, 10)]
    public async Task Qc_result_must_match_quantities(string result, int sample, int failed)
    {
        var (id, items) = await CreateOrderedPoAsync((1, 100, 1000));
        var grnId = (await ReceiveAsync(id, (items[0], 100))).Int("goodsReceiptId");

        Assert.Equal("QC_RESULT_MISMATCH", (await InspectAsync(grnId, true, (sample, failed, result))).ErrorCode);
    }

    [Fact]
    public async Task Rejected_line_does_not_block_accepted_line()
    {
        var goodBefore = await StockAsync(3);
        var badBefore = await StockAsync(4);
        var (id, items) = await CreateOrderedPoAsync((3, 10, 1000), (4, 20, 1000));
        var grnId = (await ReceiveAsync(id, (items[0], 10), (items[1], 20))).Int("goodsReceiptId");

        await InspectAsync(grnId, null, (10, 0, "Pass"), (5, 5, "Fail"));

        // Dòng bị loại không còn giữ chỗ, nên nhận bù được ngay cả trước khi nhập kho.
        var replacement = await ReceiveAsync(id, (items[1], 20));
        Assert.Equal(201, replacement.Status);

        Assert.Equal(204, (await UpdateStockAsync(grnId)).Status);
        Assert.Equal(goodBefore + 10, await StockAsync(3));
        Assert.Equal(badBefore, await StockAsync(4));
        Assert.Equal("PartialReceived", await StatusAsync($"purchase-orders/{id}"));
        Assert.Equal(20m, await Api.ScalarAsync<decimal>($"SELECT RejectedQty FROM PurchaseOrderItems WHERE Id = {items[1]}"));
    }

    [Fact]
    public async Task Conditional_pass_needs_a_decision_and_excludes_failed_quantity()
    {
        var before = await StockAsync(1);
        var (id, items) = await CreateOrderedPoAsync((1, 100, 1000));
        var grnId = (await ReceiveAsync(id, (items[0], 100))).Int("goodsReceiptId");

        Assert.Equal("QC_CONDITIONAL_DECISION_REQUIRED",
            (await InspectAsync(grnId, null, (10, 2, "ConditionalPass"))).ErrorCode);

        Assert.Equal(204, (await InspectAsync(grnId, true, (10, 2, "ConditionalPass"))).Status);
        await UpdateStockAsync(grnId);

        Assert.Equal(before + 98, await StockAsync(1));
    }

    [Fact]
    public async Task Reversal_restores_stock_po_and_keeps_both_ledger_lines()
    {
        var before = await StockAsync(5);
        var (id, items) = await CreateOrderedPoAsync((5, 30, 1000));
        var grnId = await ReceiveToStockAsync(id, items[0], 30);
        var url = $"goods-receipts/{grnId}/reverse";

        Assert.Equal("INVALID_REVERSAL_REASON", (await PutAsync(Warehouse, url, new { reason = "ngắn" })).ErrorCode);
        Assert.Equal(403, (await PutAsync(Buyer, url, new { reason = Reason })).Status);
        Assert.Equal(204, (await PutAsync(Warehouse, url, new { reason = Reason })).Status);
        Assert.Equal("GRN_INVALID_STATUS_FOR_REVERSAL", (await PutAsync(Warehouse, url, new { reason = Reason })).ErrorCode);

        Assert.Equal(before, await StockAsync(5));
        Assert.Equal("Reversed", await StatusAsync($"goods-receipts/{grnId}"));
        Assert.Equal("Ordered", await StatusAsync($"purchase-orders/{id}"));
        Assert.Equal(0m, await Api.ScalarAsync<decimal>(
            $"SELECT SUM(t.Quantity) FROM StockTransactions t JOIN GoodsReceiptItems i ON i.Id = t.GoodsReceiptItemId WHERE i.GoodsReceiptId = {grnId}"));

        // Nhận lại đủ số lượng sau khi đảo.
        await ReceiveToStockAsync(id, items[0], 30);
        Assert.Equal("FullyReceived", await StatusAsync($"purchase-orders/{id}"));
    }

    [Fact]
    public async Task Reversal_is_blocked_when_stock_was_used_or_po_is_closed()
    {
        var (id, items) = await CreateOrderedPoAsync((9, 40, 1000));
        var grnId = await ReceiveToStockAsync(id, items[0], 40);
        var url = $"goods-receipts/{grnId}/reverse";
        var stock = await StockAsync(9);

        await Api.ExecuteAsync("UPDATE Materials SET CurrentStock = 5 WHERE Id = 9");
        Assert.Equal("MATERIAL_STOCK_NEGATIVE", (await PutAsync(Warehouse, url, new { reason = Reason })).ErrorCode);
        await Api.ExecuteAsync(FormattableString.Invariant($"UPDATE Materials SET CurrentStock = {stock} WHERE Id = 9"));

        await SetPoStatusAsync(Manager, id, "Closed");
        Assert.Equal("INVALID_PO_STATUS_FOR_REVERSAL", (await PutAsync(Warehouse, url, new { reason = Reason })).ErrorCode);
    }

    [Fact]
    public async Task Current_stock_always_equals_the_ledger()
    {
        var (id, items) = await CreateOrderedPoAsync((6, 10, 1000));
        await ReceiveToStockAsync(id, items[0], 10);

        Assert.Equal(0, await Api.ScalarAsync<int>("""
            SELECT COUNT(*) FROM Materials m
            WHERE m.CurrentStock <> ISNULL((SELECT SUM(t.Quantity) FROM StockTransactions t WHERE t.MaterialId = m.Id), 0)
            """));
    }

    [Fact]
    public async Task Seeded_receipt_waiting_for_stock_is_counted_once()
    {
        Assert.Equal(204, (await UpdateStockAsync(3)).Status);

        Assert.Equal(100m, await Api.ScalarAsync<decimal>("SELECT ReceivedQty FROM PurchaseOrderItems WHERE Id = 4"));
        Assert.Equal("PartialReceived", await StatusAsync("purchase-orders/3"));
    }
}
