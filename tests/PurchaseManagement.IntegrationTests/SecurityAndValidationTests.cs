using System.Net.Http.Json;

namespace PurchaseManagement.IntegrationTests;

public class SecurityAndValidationTests(ApiFixture api) : ApiTestBase(api)
{
    [Fact]
    public async Task Roles_are_enforced()
    {
        Assert.Equal(401, (int)(await Api.Anonymous.GetAsync("/api/materials")).StatusCode);
        Assert.Equal(403, (await PostAsync(Viewer, "purchase-orders", PoBody(items: (1, 1, 1)))).Status);
        Assert.Equal(403, (await PutAsync(Admin, "goods-receipts/1/update-stock")).Status);
        Assert.Equal(403, (await GetAsync(Viewer, "quotations")).Status);
    }

    [Theory]
    [InlineData("", "a@erp.vn", "Password@1", 3, "VALIDATION_FAILED")]
    [InlineData("A", "not-an-email", "Password@1", 3, "VALIDATION_FAILED")]
    [InlineData("A", "a@erp.vn", "", 3, "VALIDATION_FAILED")]
    [InlineData("A", "a@erp.vn", "Password@1", 99, "USER_ROLE_NOT_FOUND")]
    public async Task Register_rejects_invalid_users(string fullName, string email, string password, int roleId, string errorCode)
    {
        var result = await PostAsync(Admin, "auth/register", new { fullName, email, password, roleId });

        Assert.Equal((400, errorCode), (result.Status, result.ErrorCode));
    }

    [Fact]
    public async Task Material_update_rejects_negative_minimum_stock()
    {
        var result = await PutAsync(Manager, "materials/1", new { name = "Vải", categoryId = 1, unit = "mét", minStockQty = -5 });

        Assert.Equal((400, "VALIDATION_FAILED"), (result.Status, result.ErrorCode));
    }

    [Theory]
    [InlineData("suppliers/1/purchase-orders")]
    [InlineData("purchase-orders")]
    [InlineData("goods-receipts")]
    [InlineData("materials")]
    [InlineData("materials/1/stock-transactions")]
    public async Task Out_of_range_paging_is_normalized(string path)
    {
        foreach (var query in new[] { "page=0", "pageSize=0", "page=2147483647&pageSize=1000" })
        {
            var result = await GetAsync(Viewer, $"{path}?{query}");

            Assert.Equal(200, result.Status);
            Assert.InRange(result.Int("pageSize"), 1, 100);
        }
    }

    [Fact]
    public async Task Supplier_with_partially_received_po_cannot_be_deleted()
    {
        var supplier = await PostAsync(Manager, "suppliers", new
        {
            name = "NCC kiểm thử", country = "Vietnam", currency = "VND", paymentTermDays = 30, leadTimeDays = 5
        });
        Assert.Equal(201, supplier.Status);
        Assert.Matches(@"^SUP-\d{6}-\d{6}$", supplier.Text("code"));

        var supplierId = supplier.Int("id");
        var po = (await PostAsync(Buyer, "purchase-orders", PoBody(supplierId, items: (1, 10, 1000)))).Int("purchaseOrderId");
        await SetPoStatusAsync(Buyer, po, "Submitted");
        await SetPoStatusAsync(Manager, po, "Approved");
        await SetPoStatusAsync(Buyer, po, "Ordered");
        var item = (await GetAsync(Buyer, $"purchase-orders/{po}")).Json.GetProperty("items")[0].GetProperty("id").GetInt32();
        await ReceiveToStockAsync(po, item, 4);

        var result = await SendAsync(Admin, HttpMethod.Delete, $"suppliers/{supplierId}");

        Assert.Equal((409, "SUPPLIER_HAS_ACTIVE_PO"), (result.Status, result.ErrorCode));
    }

    [Fact]
    public async Task New_material_continues_the_seeded_code_sequence()
    {
        var result = await PostAsync(Manager, "materials", new { name = "Keo mới", categoryId = 3, unit = "kg", minStockQty = 1 });

        Assert.Equal("MAT-ADHESIVE-004", result.Text("code"));
    }

    [Fact]
    public async Task Login_is_rate_limited()
    {
        await using var factory = Api.CreateFactory(loginPermitPerMinute: 3);
        var client = factory.CreateClient();
        var statuses = new List<int>();

        for (var i = 0; i < 4; i++)
        {
            var response = await client.PostAsJsonAsync("/api/auth/login", new { email = "admin@erp.vn", password = "wrong" });
            statuses.Add((int)response.StatusCode);
        }

        Assert.Equal(new[] { 401, 401, 401, 429 }, statuses);
    }

    [Fact]
    public async Task Upgrade_script_can_run_again_on_an_up_to_date_database()
    {
        await Api.RunScriptAsync("database/upgrade/1.1.0.sql");
    }
}
