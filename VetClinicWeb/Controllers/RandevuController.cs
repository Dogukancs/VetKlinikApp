using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinikApp.Data;
using VetKlinikApp.Services;

namespace VetKlinikApp.Controllers
{
    [Authorize]
    public class RandevuController : Controller
    {
        private readonly KlinikDbContext _context;
        private readonly RandevuServisi _randevuServisi;

        public RandevuController(KlinikDbContext context, RandevuServisi randevuServisi)
        {
            _context = context;
            _randevuServisi = randevuServisi;
        }
    }
}