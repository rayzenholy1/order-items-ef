using System.ComponentModel.DataAnnotations;
using AutoMapper;
using AutoMapper.QueryableExtensions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace StoreApi;

[Index(nameof(Email), IsUnique = true)]
public class Customer
{
    public int Id { get; set; }
    public DateOnly DateOfBirth { get; set; }
    public string PhoneNumber { get; set; } = "";
    [MaxLength(254)] public string Email { get; set; } = "";
    public string Name { get; set; } = "";
    public string LastName { get; set; } = "";
}

public class UserInput : IValidatableObject
{
    [Required, Phone] public string PhoneNumber { get; set; } = "";
    [Required, EmailAddress, MaxLength(254)] public string Email { get; set; } = "";
    [Required, MaxLength(80)] public string Name { get; set; } = "";
    [Required, MaxLength(80)] public string LastName { get; set; } = "";
    public DateOnly DateOfBirth { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (DateOfBirth == default || DateOfBirth > DateOnly.FromDateTime(DateTime.Today))
            yield return new ValidationResult("Перевірте дату народження", [nameof(DateOfBirth)]);
    }
}

public record UserDto(int Id, DateOnly DateOfBirth, string PhoneNumber, string Email, string Name, string LastName);

public class UserProfile : Profile
{
    public UserProfile()
    {
        CreateMap<UserInput, Customer>().ForMember(x => x.Id, o => o.Ignore());
        CreateMap<Customer, UserDto>();
    }
}

[ApiController, Route("api/users")]
public class UsersController(ShopDb db, IMapper mapper) : ControllerBase
{
    [HttpGet]
    public Task<List<UserDto>> List() => db.Customers.OrderBy(c => c.Id)
        .ProjectTo<UserDto>(mapper.ConfigurationProvider).ToListAsync();

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Read(int id)
    {
        var user = await db.Customers.FindAsync(id);
        return user == null ? NotFound() : Ok(mapper.Map<UserDto>(user));
    }

    [HttpPost]
    public async Task<IActionResult> Create(UserInput input)
    {
        if (await db.Customers.AnyAsync(u => u.Email == input.Email)) return Conflict();
        var user = mapper.Map<Customer>(input);
        db.Customers.Add(user);
        await db.SaveChangesAsync();
        return CreatedAtAction(nameof(Read), new { user.Id }, mapper.Map<UserDto>(user));
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, UserInput input)
    {
        var user = await db.Customers.FindAsync(id);
        if (user == null) return NotFound();
        if (await db.Customers.AnyAsync(u => u.Id != id && u.Email == input.Email)) return Conflict();
        mapper.Map(input, user);
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id) =>
        await db.Customers.Where(u => u.Id == id).ExecuteDeleteAsync() == 0 ? NotFound() : NoContent();
}
