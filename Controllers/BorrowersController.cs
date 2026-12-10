using InventoryMvcApp.Data;
using InventoryMvcApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InventoryMvcApp.Controllers
{
    public class BorrowersController : Controller
    {
        private readonly AppDbContext _context;

        public BorrowersController(AppDbContext context)
        {
            _context = context;
        }

        // GET: Borrowers
        public async Task<IActionResult> Index()
        {
            var borrowers = await _context.Borrowers
                .Include(b => b.BorrowRecords)
                .OrderBy(b => b.FullName)
                .ToListAsync();

            return View(borrowers);
        }

        // GET: Borrowers/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var borrower = await _context.Borrowers
                .Include(b => b.BorrowRecords)
                    .ThenInclude(r => r.Equipment)
                .FirstOrDefaultAsync(b => b.Id == id);

            return borrower == null ? NotFound() : View(borrower);
        }

        // GET: Borrowers/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: Borrowers/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("FullName,IdNumber")] Borrower borrower)
        {
            if (!ModelState.IsValid)
            {
                return View(borrower);
            }

            _context.Borrowers.Add(borrower);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"{borrower.FullName} was added.";
            return RedirectToAction(nameof(Index));
        }

        // GET: Borrowers/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var borrower = await _context.Borrowers.FindAsync(id);
            return borrower == null ? NotFound() : View(borrower);
        }

        // POST: Borrowers/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,FullName,IdNumber")] Borrower input)
        {
            var borrower = await _context.Borrowers.FindAsync(id);
            if (borrower == null || id != input.Id)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                return View(input);
            }

            _context.Entry(borrower).CurrentValues.SetValues(input);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"{borrower.FullName} was updated.";
            return RedirectToAction(nameof(Index));
        }

        // GET: Borrowers/Delete/5
        public async Task<IActionResult> Delete(int id)
        {
            var borrower = await _context.Borrowers.FindAsync(id);
            return borrower == null ? NotFound() : View(borrower);
        }

        // POST: Borrowers/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var borrower = await _context.Borrowers
                .Include(b => b.BorrowRecords)
                .FirstOrDefaultAsync(b => b.Id == id);

            if (borrower == null)
            {
                return RedirectToAction(nameof(Index));
            }

            // Keep borrowers that have a borrowing history.
            if (borrower.BorrowRecords.Any())
            {
                ModelState.AddModelError(string.Empty,
                    $"{borrower.FullName} cannot be deleted because they have borrow records.");
                return View("Delete", borrower);
            }

            _context.Borrowers.Remove(borrower);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"{borrower.FullName} was deleted.";
            return RedirectToAction(nameof(Index));
        }
    }
}
