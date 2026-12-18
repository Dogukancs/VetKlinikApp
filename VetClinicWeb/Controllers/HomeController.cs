using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
using VetKlinikApp.Data;
using VetKlinikApp.Models;

namespace VetKlinikApp.Controllers
{
    public class HomeController : Controller
    {
        private readonly KlinikDbContext _context;

        public HomeController(KlinikDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            ViewBag.Klinik = await _context.Klinikler.FirstOrDefaultAsync();
            ViewBag.Hizmetler = await _context.Hizmetler.ToListAsync();
            ViewBag.Veterinerler = await _context.Veterinerler
                .Include(v => v.Hizmetler)
                .Include(v => v.CalismaSaatleri)
                .OrderBy(v => v.AdSoyad)
                .ToListAsync();
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}