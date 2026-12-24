using System.Collections.Concurrent;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Testcontainers.MsSql;

namespace PurchaseManagement.IntegrationTests;

/// <summary>
/// Chạy API thật trên SQL Server thật trong container, dựng bằng đúng script mà Docker dùng.
/// Nhờ vậy ROWVERSION, khóa, unique index và CHECK constraint đều được kiểm thử.
/// </summary>
public sealed class ApiFixture : IAsyncLifetime
{
    private readonly MsSqlContainer _sql =
        new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();

    private readonly ConcurrentDictionary<string, Task<HttpClient>> _clients = new();

    private WebApplicationFactory<Program> _factory = null!;

    public string ConnectionString { get; private set; } = string.Empty;

    public async Task InitializeAsync()
    {
        await _sql.StartAsync();
        await RunScriptAsync("database/init/PurchaseManagement_Docker_Init.sql");

        ConnectionString = new SqlConnectionStringBuilder(_sql.GetConnectionString())
        {
            InitialCatalog = "PurchaseManagement"
        }.ConnectionString;

        _factory = CreateFactory(loginPermitPerMinute: 1000);
    }

    public async Task DisposeAsync()
    {
        await _factory.DisposeAsync();
        await _sql.DisposeAsync();
    }

    public WebApplicationFactory<Program> CreateFactory(int loginPermitPerMinute)
    {
        return new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("ConnectionStrings:DefaultConnection", ConnectionString);
            builder.UseSetting("JwtSettings:Secret", "integration-tests-only-secret-0123456789abcdef");
            builder.UseSetting("JwtSettings:Issuer", "tests");
            builder.UseSetting("JwtSettings:Audience", "tests");
            builder.UseSetting("JwtSettings:AccessTokenMinutes", "30");
            builder.UseSetting("JwtSettings:RefreshTokenDays", "7");
            builder.UseSetting("RateLimiting:LoginPermitPerMinute", loginPermitPerMinute.ToString());
        });
    }

    public async Task RunScriptAsync(string path)
    {
        var script = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, path));
        var result = await _sql.ExecScriptAsync(script);

        Assert.True(result.ExitCode == 0, $"{path} failed: {result.Stdout}{result.Stderr}");
    }

    public HttpClient Anonymous => _factory.CreateClient();

    public Task<HttpClient> AsAsync(string account)
    {
        return _clients.GetOrAdd(account, async name =>
        {
            var client = _factory.CreateClient();

            var response = await client.PostAsJsonAsync(
                "/api/auth/login",
                new { email = $"{name}@erp.vn", password = "Admin@123456" });

            var body = await ApiResult.FromAsync(response);
            Assert.Equal(200, body.Status);

            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
                "Bearer", body.Json.GetProperty("data").GetProperty("accessToken").GetString());

            return client;
        });
    }

    public async Task<T> ScalarAsync<T>(string sql)
    {
        await using var connection = new SqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection);
        var value = await command.ExecuteScalarAsync();

        return (T)Convert.ChangeType(value!, typeof(T));
    }

    public async Task ExecuteAsync(string sql)
    {
        await using var connection = new SqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }
}

public sealed record ApiResult(int Status, JsonElement Json)
{
    public string? ErrorCode =>
        Json.ValueKind == JsonValueKind.Object && Json.TryGetProperty("errorCode", out var code)
            ? code.GetString()
            : null;

    public int Int(string name) => Json.GetProperty(name).GetInt32();

    public string? Text(string name) => Json.GetProperty(name).GetString();

    public static async Task<ApiResult> FromAsync(HttpResponseMessage response)
    {
        var text = await response.Content.ReadAsStringAsync();

        return new ApiResult(
            (int)response.StatusCode,
            text.Length == 0 ? default : JsonDocument.Parse(text).RootElement);
    }
}

[CollectionDefinition("api")]
public sealed class ApiCollection : ICollectionFixture<ApiFixture>
{
}
