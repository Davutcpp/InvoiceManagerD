using InvoiceManager.Api.Data;
using InvoiceManager.Api.DTOs.UserDtos;
using InvoiceManager.Api.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InvoiceManager.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class UserController : ControllerBase
{
    private readonly AppDbContext _db;

    public UserController(AppDbContext db)
    {
        _db = db;
    }

    [HttpPost("signup")]
    public async Task<ActionResult<UserReturnDto>> CreateAccount(UserRegisterDto model)
    {
        var emailExists = await _db.Users
            .AnyAsync(x => x.Email == model.Email);

        if (emailExists)
            return BadRequest("Email already exist");

        var entity = new User
        {
            Name = model.Name,
            Address = model.Address,
            Email = model.Email,
            Password = model.Password,
            PhoneNumber = model.PhoneNumber
        };

        _db.Users.Add(entity);
        await _db.SaveChangesAsync();

        return Ok(ConvertToDto(entity));
    }

    [HttpPost("signin")]
    public async Task<IActionResult> Authenticate(UserLoginDto model)
    {
        var entity = await _db.Users
            .FirstOrDefaultAsync(x => x.Email == model.Email);

        if (entity is null)
            return Unauthorized("Invalid credentials");

        if (entity.Password != model.Password)
            return Unauthorized("Invalid credentials");

        return Ok(new
        {
            message = "Login successful"
        });
    }

    [HttpPut("account/{id}")]
    public async Task<IActionResult> EditAccount(int id, UserUpdateProfileDto model)
    {
        var entity = await _db.Users.FindAsync(id);

        if (entity is null)
            return NotFound();

        entity.Name = model.Name;
        entity.Address = model.Address;
        entity.PhoneNumber = model.PhoneNumber;

        await _db.SaveChangesAsync();

        return NoContent();
    }

    [HttpPut("password/{id}")]
    public async Task<IActionResult> UpdateUserPassword(int id, UserChangePasswordDto model)
    {
        var entity = await _db.Users.FindAsync(id);

        if (entity is null)
            return NotFound();

        if (entity.Password != model.CurrentPassword)
            return BadRequest("Current password incorrect");

        entity.Password = model.NewPassword;

        await _db.SaveChangesAsync();

        return NoContent();
    }

    private static UserReturnDto ConvertToDto(User entity)
    {
        return new UserReturnDto
        {
            Id = entity.Id,
            Name = entity.Name,
            Email = entity.Email,
            Address = entity.Address,
            PhoneNumber = entity.PhoneNumber,
            CreatedAt = entity.CreatedAt,
            UpdatedAt = entity.UpdatedAt
        };
    }
}