namespace PurchaseManagement.IntegrationTests;

public class QuotationTests(ApiFixture api) : ApiTestBase(api)
{
    [Fact]
    public async Task Parallel_converts_create_exactly_one_po()
    {
        for (var round = 0; round < 3; round++)
        {
            var id = await CreateApprovedQuotationAsync();

            var results = await Task.WhenAll(Enumerable.Range(0, 8).Select(async i =>
            {
                await Task.Delay(i * 3);
                return await ConvertAsync(id);
            }));

            Assert.Single(results, x => x.Status == 200);
            Assert.All(results, x => Assert.Contains(x.Status, new[] { 200, 400, 409 }));
            Assert.Equal(1, await Api.ScalarAsync<int>($"SELECT COUNT(*) FROM PurchaseOrders WHERE QuotationId = {id}"));
        }
    }

    [Fact]
    public async Task Database_itself_blocks_a_second_po_for_the_same_quotation()
    {
        var id = await CreateApprovedQuotationAsync();
        await ConvertAsync(id);

        await Assert.ThrowsAsync<Microsoft.Data.SqlClient.SqlException>(() =>
            Api.ExecuteAsync($"UPDATE PurchaseOrders SET QuotationId = {id} WHERE Id = 6"));
    }

    [Fact]
    public async Task Expired_quotation_cannot_be_converted()
    {
        var id = await CreateApprovedQuotationAsync();
        await Api.ExecuteAsync($"UPDATE Quotations SET ValidUntilDate = '2025-01-01' WHERE Id = {id}");

        var result = await ConvertAsync(id);

        Assert.Equal((400, "QUOTATION_EXPIRED"), (result.Status, result.ErrorCode));
        Assert.Equal("Expired", await StatusAsync($"quotations/{id}"));
    }

    [Fact]
    public async Task Supplier_blacklisted_after_approval_blocks_convert()
    {
        var id = await CreateApprovedQuotationAsync(supplierId: 8, materialId: 14);
        await Api.ExecuteAsync("UPDATE Suppliers SET Status = 'Blacklisted' WHERE Id = 8");

        var result = await ConvertAsync(id);

        Assert.Equal((409, "SUPPLIER_BLACKLISTED"), (result.Status, result.ErrorCode));
    }

    [Fact]
    public async Task Listing_expires_overdue_quotations_without_touching_materials()
    {
        var first = await CreateQuotationAsync();
        var second = await CreateQuotationAsync();
        await Api.ExecuteAsync($"UPDATE Quotations SET ValidUntilDate = '2025-01-01' WHERE Id IN ({first}, {second})");
        const string version = "SELECT CONVERT(BIGINT, RowVersion) FROM Materials WHERE Id = 1";
        var before = await Api.ScalarAsync<long>(version);

        Assert.Equal(200, (await GetAsync(Buyer, "quotations")).Status);

        Assert.Equal(before, await Api.ScalarAsync<long>(version));
        var history = (await GetAsync(Buyer, $"quotations/{second}/history")).Json;
        Assert.Equal(new[] { "Draft", "Expired" }, Column(history, "toStatus"));
        Assert.Null(Column(history, "changedByName")[^1]);
    }

    [Fact]
    public async Task Prices_are_entered_after_sending_and_required_before_quote_received()
    {
        var id = await CreateQuotationAsync(unitPrice: null, deliveryDays: null);
        var itemId = (await GetAsync(Buyer, $"quotations/{id}")).Json.GetProperty("items")[0].GetProperty("id").GetInt32();
        var body = new { items = new[] { new { quotationItemId = itemId, unitPrice = 2500, currency = "VND", deliveryDays = 4 } } };

        Assert.Equal("QUOTATION_PRICES_NOT_EDITABLE", (await PutAsync(Buyer, $"quotations/{id}/prices", body)).ErrorCode);

        await SetQuotationStatusAsync(Buyer, id, "Sent");
        Assert.Equal("QUOTATION_ITEM_PRICE_MISSING", (await SetQuotationStatusAsync(Buyer, id, "QuoteReceived")).ErrorCode);

        Assert.Equal(200, (await PutAsync(Buyer, $"quotations/{id}/prices", body)).Status);
        Assert.Equal(200, (await SetQuotationStatusAsync(Buyer, id, "QuoteReceived")).Status);
    }

    [Fact]
    public async Task Compare_marks_the_lowest_price()
    {
        foreach (var price in new[] { 900m, 700m })
        {
            await CreateQuotationAsync(unitPrice: price, materialId: 12);
        }

        var quotations = (await GetAsync(Buyer, "quotations/compare?materialId=12")).Json.GetProperty("quotations");

        var lowest = Assert.Single(quotations.EnumerateArray(), x => x.GetProperty("isLowest").GetBoolean());
        Assert.Equal(700m, lowest.GetProperty("unitPrice").GetDecimal());
    }
}
