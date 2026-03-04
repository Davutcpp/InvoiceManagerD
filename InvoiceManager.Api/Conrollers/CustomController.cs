using InvoiceManager.Api;
using InvoiceManager.Api.Data;
using InvoiceManager.Api.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using InvoiceManager.Api.DTOs.CustomerDtos;
using InvoiceManager.Api.Enums;


namespace InvoiceManager.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CustomerController : ControllerBase
{
    private readonly AppDbContext _db;

    public CustomerController(AppDbContext db)
    {
        _db = db;
    }

    [HttpPost]
    public async Task<ActionResult<CustomerReturnDto>> AddCustomer(CustomerCreateDto request)
    {
        var entity = new Customer
        {
            Name = request.Name,
            Address = request.Address,
            Email = request.Email,
            PhoneNumber = request.PhoneNumber,
            UserId = 2
        };

        await _db.Customers.AddAsync(entity);
        await _db.SaveChangesAsync();

        return Ok(ConvertToDto(entity));
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> EditCustomer(int id, CustomerUpdateDto request)
    {
        var entity = await _db.Customers.FindAsync(id);

        if (entity is null)
            return NotFound();

        entity.Name = request.Name;
        entity.Address = request.Address;
        entity.Email = request.Email;
        entity.PhoneNumber = request.PhoneNumber;

        await _db.SaveChangesAsync();

        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> RemoveCustomerPermanently(int id)
    {
        var entity = await _db.Customers.FindAsync(id);

        if (entity is null)
            return NotFound();

        bool relatedInvoiceExists = await _db.Invoices
            .AnyAsync(i =>
                i.CustomerId == id &&
                i.Status == InvoiceStatus.Sent &&
                i.DeletedAt == null);

        if (relatedInvoiceExists)
            return BadRequest("Cannot delete customer with sent invoices");

        _db.Customers.Remove(entity);
        await _db.SaveChangesAsync();

        return NoContent();
    }

    [HttpPut("{id}/archive")]
    public async Task<IActionResult> ArchiveCustomer(int id)
    {
        var entity = await _db.Customers.FindAsync(id);

        if (entity is null)
            return NotFound();

        entity.DeletedAt = DateTimeOffset.UtcNow;

        await _db.SaveChangesAsync();

        return NoContent();
    }

    [HttpGet]
    public async Task<IActionResult> GetCustomers(
        int pageNumber = 1,
        int pageSize = 10,
        string? searchTerm = null,
        string orderBy = "id",
        bool isAscending = true)
    {
        IQueryable<Customer> customersQuery = _db.Customers.AsQueryable();

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            customersQuery = customersQuery.Where(c =>
                c.Name.Contains(searchTerm) ||
                c.Email.Contains(searchTerm));
        }

        customersQuery = orderBy.ToLower() switch
        {
            "name" => isAscending
                ? customersQuery.OrderBy(c => c.Name)
                : customersQuery.OrderByDescending(c => c.Name),

            "email" => isAscending
                ? customersQuery.OrderBy(c => c.Email)
                : customersQuery.OrderByDescending(c => c.Email),

            _ => isAscending
                ? customersQuery.OrderBy(c => c.Id)
                : customersQuery.OrderByDescending(c => c.Id)
        };

        int totalCount = await customersQuery.CountAsync();

        var result = await customersQuery
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(c => ConvertToDto(c))
            .ToListAsync();

        return Ok(new
        {
            TotalCount = totalCount,
            Page = pageNumber,
            PageSize = pageSize,
            Data = result
        });
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<CustomerReturnDto>> FetchCustomerById(int id)
    {
        var dto = await _db.Customers
            .Where(c => c.Id == id)
            .Select(c => ConvertToDto(c))
            .FirstOrDefaultAsync();

        if (dto is null)
            return NotFound();

        return Ok(dto);
    }

    private static CustomerReturnDto ConvertToDto(Customer entity)
    {
        return new CustomerReturnDto
        {
            Id = entity.Id,
            Name = entity.Name,
            Address = entity.Address,
            Email = entity.Email,
            PhoneNumber = entity.PhoneNumber,
            CreatedAt = entity.CreatedAt,
            UpdatedAt = entity.UpdatedAt,
            DeletedAt = entity.DeletedAt
        };
    }
}