using InventoryMvcApp.Data;
using InventoryMvcApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace InventoryMvcApp.Controllers
{
    public class BorrowRecordsController : Controller
    {
        private const string FormFields = "Id,BorrowerId,EquipmentId,Quantity,BorrowDate";

        private readonly AppDbContext _context;

        public BorrowRecordsController(AppDbContext context)
        {
            _context = context;
        }

        // GET: BorrowRecords
        public async Task<IActionResult> Index()
        {
            var records = await _context.BorrowRecords
                .Include(r => r.Borrower)
                .Include(r => r.Equipment)
                .OrderBy(r => r.IsReturned)
                .ThenByDescending(r => r.BorrowDate)
                .ToListAsync();

            return View(records);
        }

        // GET: BorrowRecords/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var record = await FindRecordAsync(id);
            return record == null ? NotFound() : View(record);
        }

        // GET: BorrowRecords/Create
        public async Task<IActionResult> Create(int? equipmentId)
        {
            if (!await _context.Borrowers.AnyAsync() || !await _context.Equipments.AnyAsync())
            {
                TempData["Error"] = "Add at least one borrower and one equipment item first.";
                return RedirectToAction(nameof(Index));
            }

            var record = new BorrowRecord
            {
                EquipmentId = equipmentId ?? 0,
                Quantity = 1,
                BorrowDate = DateTime.Today
            };
            await LoadListsAsync(record);
            return View(record);
        }

        // POST: BorrowRecords/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind(FormFields)] BorrowRecord record)
        {
            var equipment = await _context.Equipments.FindAsync(record.EquipmentId);
            CheckAvailability(equipment, record.Quantity);

            if (!ModelState.IsValid || equipment == null)
            {
                await LoadListsAsync(record);
                return View(record);
            }

            // Deduct the borrowed units from the available stock.
            equipment.AvailableStock -= record.Quantity;

            record.Id = 0;
            _context.BorrowRecords.Add(record);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"{record.Quantity} unit(s) of {equipment.ItemName} borrowed. " +
                                  $"{equipment.AvailableStock} left in stock.";
            return RedirectToAction(nameof(Index));
        }

        // POST: BorrowRecords/Return/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Return(int id)
        {
            var record = await _context.BorrowRecords
                .Include(r => r.Equipment)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (record == null)
            {
                return NotFound();
            }

            if (record.IsReturned)
            {
                TempData["Error"] = "This item was already returned.";
                return RedirectToAction(nameof(Index));
            }

            // Mark as returned and restore the stock.
            record.IsReturned = true;
            record.Equipment!.AvailableStock += record.Quantity;
            await _context.SaveChangesAsync();

            TempData["Success"] = $"{record.Quantity} unit(s) of {record.Equipment.ItemName} returned. " +
                                  $"{record.Equipment.AvailableStock} now in stock.";
            return RedirectToAction(nameof(Index));
        }

        // GET: BorrowRecords/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var record = await _context.BorrowRecords.FindAsync(id);
            if (record == null)
            {
                return NotFound();
            }

            if (record.IsReturned)
            {
                TempData["Error"] = "A returned record can no longer be edited.";
                return RedirectToAction(nameof(Index));
            }

            await LoadListsAsync(record);
            return View(record);
        }

        // POST: BorrowRecords/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind(FormFields)] BorrowRecord input)
        {
            var record = await _context.BorrowRecords
                .Include(r => r.Equipment)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (record == null || id != input.Id || record.IsReturned)
            {
                return NotFound();
            }

            // Put the old quantity back first, then check and deduct the new one.
            record.Equipment!.AvailableStock += record.Quantity;
            var equipment = await _context.Equipments.FindAsync(input.EquipmentId);
            CheckAvailability(equipment, input.Quantity);

            if (!ModelState.IsValid || equipment == null)
            {
                _context.ChangeTracker.Clear();
                await LoadListsAsync(input);
                return View(input);
            }

            equipment.AvailableStock -= input.Quantity;
            _context.Entry(record).CurrentValues.SetValues(input);
            await _context.SaveChangesAsync();

            TempData["Success"] = "The borrow record was updated.";
            return RedirectToAction(nameof(Index));
        }

        // GET: BorrowRecords/Delete/5
        public async Task<IActionResult> Delete(int id)
        {
            var record = await FindRecordAsync(id);
            return record == null ? NotFound() : View(record);
        }

        // POST: BorrowRecords/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var record = await FindRecordAsync(id);
            if (record == null)
            {
                return RedirectToAction(nameof(Index));
            }

            // Items that are still out must be returned first so the stock stays correct.
            if (!record.IsReturned)
            {
                ModelState.AddModelError(string.Empty, "Return the item before deleting this record.");
                return View("Delete", record);
            }

            _context.BorrowRecords.Remove(record);
            await _context.SaveChangesAsync();

            TempData["Success"] = "The borrow record was deleted.";
            return RedirectToAction(nameof(Index));
        }

        // Block borrowing when the item is under repair or there is not enough stock.
        private void CheckAvailability(Equipment? equipment, int quantity)
        {
            if (equipment == null)
            {
                ModelState.AddModelError(nameof(BorrowRecord.EquipmentId), "Select an equipment item.");
            }
            else if (!equipment.IsOperational)
            {
                ModelState.AddModelError(string.Empty,
                    $"{equipment.ItemName} is under repair and cannot be borrowed.");
            }
            else if (equipment.AvailableStock < quantity)
            {
                ModelState.AddModelError(string.Empty,
                    $"Not enough stock. Only {equipment.AvailableStock} unit(s) of {equipment.ItemName} available.");
            }
        }

        private Task<BorrowRecord?> FindRecordAsync(int id)
        {
            return _context.BorrowRecords
                .Include(r => r.Borrower)
                .Include(r => r.Equipment)
                .FirstOrDefaultAsync(r => r.Id == id);
        }

        private async Task LoadListsAsync(BorrowRecord record)
        {
            var borrowers = await _context.Borrowers.OrderBy(b => b.FullName).ToListAsync();
            var equipments = await _context.Equipments.OrderBy(e => e.AssetTag).ToListAsync();

            ViewData["Borrowers"] = new SelectList(
                borrowers.Select(b => new { b.Id, Text = $"{b.FullName} ({b.IdNumber})" }),
                "Id", "Text", record.BorrowerId);

            ViewData["Equipments"] = new SelectList(
                equipments.Select(e => new
                {
                    e.Id,
                    Text = $"{e.AssetTag} - {e.ItemName} " +
                           (e.IsOperational ? $"({e.AvailableStock} available)" : "(under repair)")
                }),
                "Id", "Text", record.EquipmentId);
        }
    }
}
