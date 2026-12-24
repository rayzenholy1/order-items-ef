using Microsoft.EntityFrameworkCore;
using StoreApi;

var builder = WebApplication.CreateBuilder(args);
var connection = builder.Configuration.GetConnectionString("Shop")
    ?? @"Server=(localdb)\MSSQLLocalDB;Database=StepPracticeShop26;Trusted_Connection=True;TrustServerCertificate=True";
builder.Services.AddDbContext<ShopDb>(o => o.UseSqlServer(connection));
builder.Services.AddAutoMapper(cfg => { }, typeof(Program));
builder.Services.AddControllersWithViews();
builder.Services.AddSwaggerGen();
var app = builder.Build();
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ShopDb>();
    if (db.Database.EnsureCreated())
    {
        db.Products.AddRange(new Product { Name = "Зошит" }, new Product { Name = "Олівець" });
        db.SaveChanges();
    }
}
app.UseSwagger();
app.UseSwaggerUI();
app.MapControllers();
app.Run();

public partial class Program { }
