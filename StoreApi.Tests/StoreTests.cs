using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

public class ShopServer : WebApplicationFactory<Program>
{
    public string Database { get; } = "StepTest_" + Guid.NewGuid().ToString("N");
    protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Shop",
            $@"Server=(localdb)\MSSQLLocalDB;Database={Database};Trusted_Connection=True;TrustServerCertificate=True");
    }
}

public class StoreTests(ShopServer server) : IClassFixture<ShopServer>, IDisposable
{
    private readonly HttpClient client = server.CreateClient();

    public void Dispose() => client.Dispose();

    private async Task<int> Create(string path, object value)
    {
        var response = await client.PostAsJsonAsync(path, value);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
    }

    private async Task RemoveTestRecord(string path)
    {
        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync(path)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(path)).StatusCode);
    }

    [Fact]
    public async Task MapCustomerAndChangeName()
    {
        var data = new { name = "Anna", lastName = "Test", email = "test@example.org",
            phoneNumber = "+380501234567", dateOfBirth = "2001-02-03" };
        int id = await Create("/api/users", data);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync("/api/users", data)).StatusCode);
        var path = $"/api/users/{id}";
        (await client.PutAsJsonAsync(path, data with { name = "Ira" })).EnsureSuccessStatusCode();
        var user = await client.GetFromJsonAsync<JsonElement>(path);
        Assert.Equal("Ira", user.GetProperty("name").GetString());
        Assert.Equal(data.dateOfBirth, user.GetProperty("dateOfBirth").GetString());
        Assert.Single(await client.GetFromJsonAsync<JsonElement[]>("/api/users") ?? []);
        await RemoveTestRecord(path);
    }

    private static MultipartFormDataContent Upload(byte[] bytes) =>
        new() { { new ByteArrayContent(bytes), "file", "sample.png" } };

    [Fact]
    public async Task PhotoInOrderAndItemPaging()
    {
        (await client.GetAsync("/swagger/v1/swagger.json")).EnsureSuccessStatusCode();
        var products = await client.GetFromJsonAsync<JsonElement>("/api/products");
        var productId = products[0].GetProperty("id").GetInt32();
        var photos = $"/api/products/{productId}/photos";
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsync(photos, Upload(new byte[32]))).StatusCode);
        var png = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII=");
        var uploaded = await client.PostAsync(photos, Upload(png));
        uploaded.EnsureSuccessStatusCode();
        var path = uploaded.Headers.Location!.AbsolutePath;
        (await client.PutAsync(path, Upload(png))).EnsureSuccessStatusCode();
        Assert.Equal(png, await client.GetByteArrayAsync(path));

        var orderId = await Create("/api/orders", new { buyer = "Anna" });
        var orderPath = $"/api/orders/{orderId}";
        var item = new { productId, orderId, quantity = 2, price = 12.50m };
        var first = await Create("/api/items", item);
        var second = await Create("/api/items", item with { price = 5m });
        var page = await client.GetFromJsonAsync<JsonElement>($"/api/items?orderId={orderId}&page=2&size=1");
        Assert.Equal(second, page.GetProperty("items")[0].GetProperty("id").GetInt32());
        (await client.PutAsJsonAsync($"/api/items/{first}", item with { quantity = 3 })).EnsureSuccessStatusCode();
        (await client.PutAsJsonAsync(orderPath, new { buyer = "Alex" })).EnsureSuccessStatusCode();
        var order = await client.GetFromJsonAsync<JsonElement>(orderPath);
        Assert.Equal(47.50m, order.GetProperty("total").GetDecimal());
        Assert.Equal(path, order.GetProperty("items")[0].GetProperty("photos")[0].GetString());
        var html = await client.GetStringAsync($"/orders/{orderId}");
        Assert.Contains($"src=\"{path}\"", html);
        Assert.Contains("Alex", html);
        var list = await client.GetFromJsonAsync<JsonElement>("/api/orders?buyer=Ale&sort=buyer");
        Assert.Equal(orderId, list.GetProperty("orders")[0].GetProperty("id").GetInt32());
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("/api/orders?page=0")).StatusCode);
        await RemoveTestRecord(path);
        await RemoveTestRecord($"/api/items/{first}");
        await RemoveTestRecord(orderPath);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/items/{second}")).StatusCode);
    }
}
