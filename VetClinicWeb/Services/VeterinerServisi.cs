using Microsoft.EntityFrameworkCore;
using VetKlinikApp.Data;
using VetKlinikApp.DTO;

namespace VetKlinikApp.Services
{
    public class VeterinerServisi
    {
        private readonly KlinikDbContext _context;

        public VeterinerServisi(KlinikDbContext context)
        {
            _context = context;
        }

        public async Task<List<VeterinerDto>> TumVeterinerleriGetirAsync()
        {
            return await _context.Veterinerler
                .Include(v => v.Hizmetler)
                .Select(v => new VeterinerDto
                {
                    Id = v.Id,
                    AdSoyad = v.AdSoyad,
                    UzmanlikAlani = v.UzmanlikAlani,
                    Hizmetler = v.Hizmetler.Select(h => h.Ad).ToList()
                })
                .ToListAsync();
        }
    }
}