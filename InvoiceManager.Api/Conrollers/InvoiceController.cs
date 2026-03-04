using InvoiceManager.Api.Data;
using InvoiceManager.Api.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using InvoiceManager.Api.DTOs.InvoiceDtos;
using InvoiceManager.Api.Enums;

namespace InvoiceManager.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class InvoiceController : ControllerBase
{
    private readonly AppDbContext _db;

    public InvoiceController(AppDbContext db)
    {
        _db = db;
    }

    [HttpPost]
    public async Task<IActionResult> AddInvoice(InvoiceCreateDto model)
    {
        if (!model.Rows.Any())
            return BadRequest("Invoice must contain at least one row.");

        var entity = new Invoice
        {
            CustomerId = model.CustomerId,
            Comment = model.Comment,
            Status = InvoiceStatus.Created,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        foreach (var item in model.Rows)
        {
            entity.Rows.Add(new InvoiceRow
            {
                Service = item.Service,
                Quantity = item.Quantity,
                Rate = item.Rate,
                Sum = item.Quantity * item.Rate
            });
        }

        entity.TotalSum = entity.Rows.Sum(r => r.Sum);

        _db.Invoices.Add(entity);
        await _db.SaveChangesAsync();

        return Ok(ConvertToDto(entity));
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> ModifyInvoice(int id, InvoiceCreateDto model)
    {
        var entity = await _db.Invoices
            .Include(x => x.Rows)
            .FirstOrDefaultAsync(x => x.Id == id && x.DeletedAt == null);

        if (entity is null)
            return NotFound();

        if (entity.Status == InvoiceStatus.Sent)
            return BadRequest("Sent invoices cannot be edited.");

        _db.InvoiceRows.RemoveRange(entity.Rows);

        entity.CustomerId = model.CustomerId;
        entity.Comment = model.Comment;
        entity.Rows.Clear();

        foreach (var item in model.Rows)
        {
            entity.Rows.Add(new InvoiceRow
            {
                Service = item.Service,
                Quantity = item.Quantity,
                Rate = item.Rate,
                Sum = item.Quantity * item.Rate
            });
        }

        entity.TotalSum = entity.Rows.Sum(r => r.Sum);
        entity.UpdatedAt = DateTimeOffset.UtcNow;

        await _db.SaveChangesAsync();

        return Ok(ConvertToDto(entity));
    }

    [HttpPut("{id}/status")]
    public async Task<IActionResult> UpdateInvoiceStatus(int id, InvoiceUpdateStatusDto model)
    {
        var entity = await _db.Invoices.FindAsync(id);

        if (entity is null || entity.DeletedAt != null)
            return NotFound();

        entity.Status = model.Status;
        entity.UpdatedAt = DateTimeOffset.UtcNow;

        await _db.SaveChangesAsync();

        return NoContent();
    }

    [HttpDelete("{id}/archive")]
    public async Task<IActionResult> ArchiveInvoice(int id)
    {
        var entity = await _db.Invoices.FindAsync(id);

        if (entity is null || entity.DeletedAt != null)
            return NotFound();

        entity.DeletedAt = DateTimeOffset.UtcNow;
        entity.UpdatedAt = DateTimeOffset.UtcNow;

        await _db.SaveChangesAsync();

        return NoContent();
    }

    [HttpDelete("{id}/permanent")]
    public async Task<IActionResult> RemoveInvoiceCompletely(int id)
    {
        var entity = await _db.Invoices
            .Include(x => x.Rows)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (entity is null)
            return NotFound();

        if (entity.Status == InvoiceStatus.Sent)
            return BadRequest("Sent invoice cannot be hard deleted.");

        _db.InvoiceRows.RemoveRange(entity.Rows);
        _db.Invoices.Remove(entity);

        await _db.SaveChangesAsync();

        return NoContent();
    }

    [HttpGet]
    public async Task<IActionResult> FetchInvoices(
        int pageNumber = 1,
        int pageSize = 10,
        string? keyword = null,
        string orderBy = "id",
        bool ascending = true)
    {
        IQueryable<Invoice> query = _db.Invoices
            .Where(x => x.DeletedAt == null);

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            query = query.Where(x =>
                x.Comment!.Contains(keyword) ||
                x.CustomerId.ToString().Contains(keyword));
        }

        query = orderBy.ToLower() switch
        {
            "total" => ascending
                ? query.OrderBy(x => x.TotalSum)
                : query.OrderByDescending(x => x.TotalSum),

            "date" => ascending
                ? query.OrderBy(x => x.CreatedAt)
                : query.OrderByDescending(x => x.CreatedAt),

            _ => ascending
                ? query.OrderBy(x => x.Id)
                : query.OrderByDescending(x => x.Id)
        };

        var totalCount = await query.CountAsync();

        var list = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(x => ConvertToDto(x))
            .ToListAsync();

        return Ok(new
        {
            TotalCount = totalCount,
            Page = pageNumber,
            PageSize = pageSize,
            Data = list
        });
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> FetchInvoiceById(int id)
    {
        var entity = await _db.Invoices
            .Include(x => x.Rows)
            .FirstOrDefaultAsync(x => x.Id == id && x.DeletedAt == null);

        if (entity is null)
            return NotFound();

        return Ok(ConvertToDto(entity));
    }

    [HttpGet("{id}/export")]
    public async Task<IActionResult> ExportInvoice(int id, string fileType = "pdf")
    {
        var entity = await _db.Invoices
            .Include(x => x.Rows)
            .FirstOrDefaultAsync(x => x.Id == id && x.DeletedAt == null);

        if (entity is null)
            return NotFound();

        if (fileType.ToLower() == "pdf")
        {
            var bytes = System.Text.Encoding.UTF8.GetBytes("PDF GENERATION HERE");
            return File(bytes, "application/pdf", $"invoice_{id}.pdf");
        }

        if (fileType.ToLower() == "docx")
        {
            var bytes = System.Text.Encoding.UTF8.GetBytes("DOCX GENERATION HERE");
            return File(
                bytes,
                "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                $"invoice_{id}.docx");
        }

        return BadRequest("Invalid format");
    }
    private static InvoiceResponseDto ConvertToDto(Invoice entity)
    {
        return new InvoiceResponseDto
        {
            Id = entity.Id,
            CustomerId = entity.CustomerId,
            TotalSum = entity.TotalSum,
            Comment = entity.Comment,
            Status = entity.Status
        };
    }
}