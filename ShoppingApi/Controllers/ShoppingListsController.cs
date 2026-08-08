using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShoppingApi.Data;
using ShoppingApi.Models;

namespace ShoppingApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ShoppingListsController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<ShoppingList>>> GetAll(CancellationToken cancellationToken)
    {
        var lists = await db.ShoppingLists
            .AsNoTracking()
            .OrderByDescending(x => x.UpdatedAt)
            .ToListAsync(cancellationToken);

        return Ok(lists);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ShoppingList>> GetById(int id, CancellationToken cancellationToken)
    {
        var list = await db.ShoppingLists
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (list is null)
        {
            return NotFound();
        }

        return Ok(list);
    }

    [HttpPost]
    public async Task<ActionResult<ShoppingList>> Create(
        [FromBody] CreateShoppingListRequest request,
        CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var list = new ShoppingList
        {
            Name = request.Name.Trim(),
            Items = request.Items ?? [],
            CreatedAt = now,
            UpdatedAt = now
        };

        db.ShoppingLists.Add(list);
        await db.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = list.Id }, list);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ShoppingList>> Update(
        int id,
        [FromBody] UpdateShoppingListRequest request,
        CancellationToken cancellationToken)
    {
        var list = await db.ShoppingLists.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (list is null)
        {
            return NotFound();
        }

        list.Name = request.Name.Trim();
        list.Items = request.Items ?? [];
        list.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync(cancellationToken);
        return Ok(list);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var list = await db.ShoppingLists.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (list is null)
        {
            return NotFound();
        }

        db.ShoppingLists.Remove(list);
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }
}
