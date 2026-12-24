using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace StoreApi;

public class ShopDb(DbContextOptions<ShopDb> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Photo> Photos => Set<Photo>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> Items => Set<OrderItem>();
    public DbSet<Customer> Customers => Set<Customer>();
}

public class Product
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public List<Photo> Photos { get; set; } = [];
}

public class Photo
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public required string ContentType { get; set; }
    public required byte[] Data { get; set; }
}

public class Order
{
    public int Id { get; set; }
    public required string Buyer { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public List<OrderItem> Items { get; set; } = [];
}

public class OrderItem
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public int Quantity { get; set; }
    [Precision(12, 2)] public decimal Price { get; set; }
}

public class PageQuery
{
    [Range(1, 1000000)] public int Page { get; set; } = 1;
    [Range(1, 100)] public int Size { get; set; } = 10;
    public int Offset => (Page - 1) * Size;
}
