using InventoryMvcApp.Data;
using InventoryMvcApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace InventoryMvcApp.Controllers
{
    public class EquipmentsController : Controller
    {
        private const string FormFields =
            "Id,AssetTag,ItemName,Brand,CategoryId,UnitCost,TotalQuantity,DateAcquired,IsOperational";

        private readonly AppDbContext _context;

        public EquipmentsController(AppDbContext context)
        {
            _context = context;
        }

        // GET: Equipments?searchString=dell&categoryId=1
        public async Task<IActionResult> Index(string? searchString, int? categoryId)
        {
            IQueryable<Equipment> equipments = _context.Equipments.Include(e => e.Category);

            // Search by item name or asset tag.
            if (!string.IsNullOrWhiteSpace(searchString))
            {
                var keyword = searchString.Trim().ToLower();
                equipments = equipments.Where(e =>
                    e.ItemName.ToLower().Contains(keyword) ||
                    e.AssetTag.ToLower().Contains(keyword));
            }

            // Filter by category.
            if (categoryId.HasValue)
            {
                equipments = equipments.Where(e => e.CategoryId == categoryId.Value);
            }

            ViewData["CurrentSearch"] = searchString;
            ViewData["Categories"] = await GetCategoriesAsync(categoryId);
            return View(await equipments.OrderBy(e => e.AssetTag).ToListAsync());
        }

        // GET: Equipments/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var equipment = await _context.Equipments
                .Include(e => e.Category)
                .Include(e => e.BorrowRecords)
                    .ThenInclude(r => r.Borrower)
                .FirstOrDefaultAsync(e => e.Id == id);

            return equipment == null ? NotFound() : View(equipment);
        }

        // GET: Equipments/Create
        public async Task<IActionResult> Create()
        {
            if (!await _context.Categories.AnyAsync())
            {
                TempData["Error"] = "Add a category first before adding equipment.";
                return RedirectToAction("Create", "Categories");
            }

            ViewData["Categories"] = await GetCategoriesAsync();
            return View(new Equipment { TotalQuantity = 1, DateAcquired = DateTime.Today, IsOperational = true });
        }

        // POST: Equipments/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind(FormFields)] Equipment equipment)
        {
            if (await _context.Equipments.AnyAsync(e => e.AssetTag == equipment.AssetTag))
            {
                ModelState.AddModelError(nameof(Equipment.AssetTag), "This asset tag is already used.");
            }

            if (!ModelState.IsValid)
            {
                ViewData["Categories"] = await GetCategoriesAsync(equipment.CategoryId);
                return View(equipment);
            }

            // All units are available when the equipment is first added.
            equipment.Id = 0;
            equipment.AvailableStock = equipment.TotalQuantity;
            _context.Equipments.Add(equipment);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"{equipment.ItemName} was added.";
            return RedirectToAction(nameof(Index));
        }

        // GET: Equipments/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var equipment = await _context.Equipments.FindAsync(id);
            if (equipment == null)
            {
                return NotFound();
            }

            ViewData["Categories"] = await GetCategoriesAsync(equipment.CategoryId);
            return View(equipment);
        }

        // POST: Equipments/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind(FormFields)] Equipment input)
        {
            var equipment = await _context.Equipments.FindAsync(id);
            if (equipment == null || id != input.Id)
            {
                return NotFound();
            }

            if (await _context.Equipments.AnyAsync(e => e.AssetTag == input.AssetTag && e.Id != id))
            {
                ModelState.AddModelError(nameof(Equipment.AssetTag), "This asset tag is already used.");
            }

            // Units that are still borrowed must stay counted in the total.
            var borrowed = equipment.TotalQuantity - equipment.AvailableStock;
            if (input.TotalQuantity < borrowed)
            {
                ModelState.AddModelError(nameof(Equipment.TotalQuantity),
                    $"{borrowed} unit(s) are still borrowed, so the total cannot be lower than {borrowed}.");
            }

            if (!ModelState.IsValid)
            {
                input.AvailableStock = equipment.AvailableStock;
                ViewData["Categories"] = await GetCategoriesAsync(input.CategoryId);
                return View(input);
            }

            input.AvailableStock = input.TotalQuantity - borrowed;
            _context.Entry(equipment).CurrentValues.SetValues(input);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"{equipment.ItemName} was updated.";
            return RedirectToAction(nameof(Index));
        }

        // GET: Equipments/Delete/5
        public async Task<IActionResult> Delete(int id)
        {
            var equipment = await _context.Equipments
                .Include(e => e.Category)
                .FirstOrDefaultAsync(e => e.Id == id);

            return equipment == null ? NotFound() : View(equipment);
        }

        // POST: Equipments/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var equipment = await _context.Equipments
                .Include(e => e.Category)
                .Include(e => e.BorrowRecords)
                .FirstOrDefaultAsync(e => e.Id == id);

            if (equipment == null)
            {
                return RedirectToAction(nameof(Index));
            }

            // Keep equipment that has a borrowing history.
            if (equipment.BorrowRecords.Any())
            {
                ModelState.AddModelError(string.Empty,
                    $"{equipment.ItemName} cannot be deleted because it has borrow records.");
                return View("Delete", equipment);
            }

            _context.Equipments.Remove(equipment);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"{equipment.ItemName} was deleted.";
            return RedirectToAction(nameof(Index));
        }

        private async Task<SelectList> GetCategoriesAsync(int? selectedId = null)
        {
            var categories = await _context.Categories.OrderBy(c => c.Name).ToListAsync();
            return new SelectList(categories, "Id", "Name", selectedId);
        }
    }
}
