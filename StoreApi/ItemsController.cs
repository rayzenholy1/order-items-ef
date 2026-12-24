using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace StoreApi;

public record ItemInput([Range(1, int.MaxValue)] int OrderId, [Range(1, int.MaxValue)] int ProductId,
    [Range(1, 10000)] int Quantity,
    [Range(typeof(decimal), "0.01", "9999999", ParseLimitsInInvariantCulture = true)] decimal Price);

[ApiController, Route("api/items")]
public class ItemsController(ShopDb db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] PageQuery paging, int? orderId)
    {
        var query = db.Items.AsNoTracking();
        if (orderId.HasValue) query = query.Where(i => i.OrderId == orderId);
        var total = await query.CountAsync();
        var items = await query.OrderBy(i => i.Id).Skip(paging.Offset).Take(paging.Size)
            .Select(i => new { i.Id, i.OrderId, i.ProductId, i.Product.Name, i.Quantity, i.Price }).ToListAsync();
        return Ok(new { paging.Page, paging.Size, total, items });
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Read(int id)
    {
        var item = await db.Items.FindAsync(id);
        return item == null ? NotFound() : Ok(item);
    }

    private async Task<bool> Valid(ItemInput input) =>
        decimal.Round(input.Price, 2) == input.Price &&
        await db.Orders.AnyAsync(o => o.Id == input.OrderId) &&
        await db.Products.AnyAsync(p => p.Id == input.ProductId);

    [HttpPost]
    public async Task<IActionResult> Create(ItemInput input)
    {
        if (!await Valid(input)) return BadRequest("Перевірте замовлення, товар і ціну");
        var item = new OrderItem();
        db.Entry(item).CurrentValues.SetValues(input);
        db.Items.Add(item);
        await db.SaveChangesAsync();
        return CreatedAtAction(nameof(Read), new { item.Id }, item);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, ItemInput input)
    {
        var item = await db.Items.FindAsync(id);
        if (item == null) return NotFound();
        if (!await Valid(input)) return BadRequest("Перевірте замовлення, товар і ціну");
        db.Entry(item).CurrentValues.SetValues(input);
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id) =>
        await db.Items.Where(i => i.Id == id).ExecuteDeleteAsync() == 0 ? NotFound() : NoContent();
}
