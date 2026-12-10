using System.Diagnostics;
using InventoryMvcApp.Data;
using InventoryMvcApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InventoryMvcApp.Controllers;

public class HomeController : Controller
{
    private readonly AppDbContext _context;

    public HomeController(AppDbContext context)
    {
        _context = context;
    }

    // Dashboard with the number of records in each table.
    public async Task<IActionResult> Index()
    {
        ViewData["Categories"] = await _context.Categories.CountAsync();
        ViewData["Equipments"] = await _context.Equipments.CountAsync();
        ViewData["Borrowers"] = await _context.Borrowers.CountAsync();
        ViewData["Borrowed"] = await _context.BorrowRecords.CountAsync(r => !r.IsReturned);
        return View();
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
