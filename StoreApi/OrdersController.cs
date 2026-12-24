using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace StoreApi;

public record OrderInput([Required, MaxLength(100)] string Buyer);

[ApiController, Route("api/orders")]
public class OrdersController(ShopDb db) : Controller
{
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] PageQuery paging, string? buyer, string sort = "newest")
    {
        var query = db.Orders.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(buyer)) query = query.Where(o => o.Buyer.Contains(buyer));
        switch (sort)
        {
            case "buyer": query = query.OrderBy(o => o.Buyer).ThenBy(o => o.Id); break;
            case "oldest": query = query.OrderBy(o => o.CreatedAt).ThenBy(o => o.Id); break;
            case "newest": query = query.OrderByDescending(o => o.CreatedAt).ThenByDescending(o => o.Id); break;
            default: return BadRequest("sort: buyer, oldest, newest");
        }
        var total = await query.CountAsync();
        var orders = await query.Skip(paging.Offset).Take(paging.Size)
            .Select(o => new { o.Id, o.Buyer, o.CreatedAt, total = o.Items.Sum(i => i.Quantity * i.Price) })
            .ToListAsync();
        return Ok(new { paging.Page, paging.Size, total, orders });
    }

    [HttpGet("/orders/{id:int}"), ApiExplorerSettings(IgnoreApi = true)]
    public async Task<IActionResult> Preview(int id)
    {
        var order = await FindOrder(id);
        return order == null ? NotFound() : View(order);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Read(int id)
    {
        var order = await FindOrder(id);
        return order == null ? NotFound() : Ok(order);
    }

    public record Line(int Id, int ProductId, string Name, int Quantity, decimal Price, List<string> Photos);
    public record Details(int Id, string Buyer, DateTime CreatedAt, List<Line> Items)
    {
        public decimal Total => Items.Sum(i => i.Quantity * i.Price);
    }

    private Task<Details?> FindOrder(int id) => db.Orders.Where(o => o.Id == id)
        .Select(o => new Details(o.Id, o.Buyer, o.CreatedAt,
            o.Items.OrderBy(i => i.Id).Select(i => new Line(i.Id, i.ProductId, i.Product.Name,
                i.Quantity, i.Price, i.Product.Photos.Select(p => "/api/products/photos/" + p.Id).ToList()))
            .ToList())).SingleOrDefaultAsync();

    [HttpPost]
    public async Task<IActionResult> Create(OrderInput input)
    {
        var order = new Order { Buyer = input.Buyer.Trim() };
        db.Orders.Add(order);
        await db.SaveChangesAsync();
        return CreatedAtAction(nameof(Read), new { order.Id }, order);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, OrderInput input)
    {
        var order = await db.Orders.FindAsync(id);
        if (order == null) return NotFound();
        order.Buyer = input.Buyer.Trim();
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id) =>
        await db.Orders.Where(o => o.Id == id).ExecuteDeleteAsync() == 0 ? NotFound() : NoContent();
}
