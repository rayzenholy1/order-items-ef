using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace StoreApi;

[ApiController, Route("api/products")]
public class PhotosController(ShopDb db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Products() => Ok(await db.Products.OrderBy(p => p.Id)
        .Select(p => new { p.Id, p.Name, photos = p.Photos.Select(f => "/api/products/photos/" + f.Id) })
        .ToListAsync());

    [HttpGet("photos/{id:int}")]
    public async Task<IActionResult> Read(int id)
    {
        var photo = await db.Photos.FindAsync(id);
        if (photo == null) return NotFound();
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return File(photo.Data, photo.ContentType);
    }

    [HttpPost("{productId:int}/photos"), RequestSizeLimit(2200000)]
    public async Task<IActionResult> Upload(int productId, IFormFile file)
    {
        if (!await db.Products.AnyAsync(x => x.Id == productId)) return NotFound();
        var photo = await Load(file);
        if (photo == null) return BadRequest("Потрібне зображення PNG або JPEG до 2 МіБ");
        photo.ProductId = productId;
        db.Photos.Add(photo);
        await db.SaveChangesAsync();
        return CreatedAtAction(nameof(Read), new { photo.Id }, new { photo.Id, productId });
    }

    [HttpPut("photos/{id:int}"), RequestSizeLimit(2200000)]
    public async Task<IActionResult> Replace(int id, IFormFile file)
    {
        var photo = await db.Photos.FindAsync(id);
        if (photo == null) return NotFound();
        var next = await Load(file);
        if (next == null) return BadRequest("Потрібне зображення PNG або JPEG до 2 МіБ");
        photo.Data = next.Data;
        photo.ContentType = next.ContentType;
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("photos/{id:int}")]
    public async Task<IActionResult> Delete(int id) =>
        await db.Photos.Where(p => p.Id == id).ExecuteDeleteAsync() == 0 ? NotFound() : NoContent();

    private static async Task<Photo?> Load(IFormFile file)
    {
        if (file.Length is < 12 or > 2097152) return null;
        using var buffer = new MemoryStream();
        await file.CopyToAsync(buffer);
        var bytes = buffer.ToArray();
        string type;
        if (bytes.AsSpan().StartsWith(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 })) type = "image/png";
        else if (bytes.AsSpan().StartsWith(new byte[] { 255, 216, 255 })) type = "image/jpeg";
        else return null;
        return new Photo { ContentType = type, Data = bytes };
    }
}
