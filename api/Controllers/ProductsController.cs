using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Poc.Api.Data;
using Poc.Api.Models;
using Poc.Api.Services;

namespace Poc.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IAuditService _audit;
    public ProductsController(AppDbContext db, IAuditService audit) {
        _db = db; 
        _audit = audit;
    }

    [HttpGet]
    public async Task<ActionResult<List<Product>>> GetAll() =>
        await _db.Products.AsNoTracking().OrderBy(p => p.Id).ToListAsync();

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Product>> GetById(int id)
    {
        var product = await _db.Products.FindAsync(id);
        return product is null ? NotFound() : product;
    }

    [HttpPost]
    public async Task<ActionResult<Product>> Create(Product product)
    {
        product.Id = 0;
        product.CreatedAt = DateTime.UtcNow;
        _db.Products.Add(product);
        await _db.SaveChangesAsync();
        await _audit.LogAsync("Created", nameof(Product), product.Id, product);
        return CreatedAtAction(nameof(GetById), new { id = product.Id }, product);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, Product input)
    {
        var product = await _db.Products.FindAsync(id);
        if (product is null) return NotFound();

        product.Name = input.Name;
        product.Description = input.Description;
        product.Price = input.Price;
        await _db.SaveChangesAsync();
        await _audit.LogAsync("Updated", nameof(Product), product.Id, product);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var product = await _db.Products.FindAsync(id);
        if (product is null) return NotFound();

        _db.Products.Remove(product);
        await _db.SaveChangesAsync();
        await _audit.LogAsync("Deleted", nameof(Product), id, product);
        return NoContent();
    }
}