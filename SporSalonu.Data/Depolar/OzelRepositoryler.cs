using Microsoft.EntityFrameworkCore;
using SporSalonu.Core.Arayuzler;
using SporSalonu.Core.Varliklar;

namespace SporSalonu.Data.Depolar
{
    public class UyeRepository : Repository<Uye>, IUyeRepository
    {
        public UyeRepository(SporSalonuDbContext baglam) : base(baglam)
        {
        }

        public async Task<Uye?> DetayliGetirAsync(int id)
        {
            return await Tablo
                .Include(u => u.Uyelikler).ThenInclude(u => u.Paket)
                .Include(u => u.Uyelikler).ThenInclude(u => u.Odemeler)
                .FirstOrDefaultAsync(u => u.Id == id);
        }

        // Ad, soyad veya telefonda geçen üyeler (büyük/küçük harf duyarsız)
        public async Task<List<Uye>> AraAsync(string metin)
        {
            string desen = $"%{metin.Trim()}%";
            return await Tablo
                .Where(u => EF.Functions.ILike(u.Ad, desen) || EF.Functions.ILike(u.Soyad, desen) || EF.Functions.ILike(u.Telefon, desen))
                .OrderBy(u => u.Ad).ThenBy(u => u.Soyad)
                .ToListAsync();
        }
    }

    public class UyelikRepository : Repository<Uyelik>, IUyelikRepository
    {
        public UyelikRepository(SporSalonuDbContext baglam) : base(baglam)
        {
        }

        public async Task<Uyelik?> OdemeleriyleGetirAsync(int id)
        {
            return await Tablo.Include(u => u.Odemeler).Include(u => u.Paket).FirstOrDefaultAsync(u => u.Id == id);
        }

        public async Task<List<Uyelik>> UyeninUyelikleriAsync(int uyeId)
        {
            return await Tablo.Include(u => u.Paket).Include(u => u.Odemeler)
                .Where(u => u.UyeId == uyeId)
                .OrderBy(u => u.BaslangicTarihi)
                .ToListAsync();
        }

        public async Task<List<Uyelik>> TumunuDetayliGetirAsync()
        {
            return await Tablo.Include(u => u.Uye).Include(u => u.Paket).Include(u => u.Odemeler)
                .OrderByDescending(u => u.BaslangicTarihi).ThenByDescending(u => u.Id)
                .ToListAsync();
        }
    }

    public class GrupDersiRepository : Repository<GrupDersi>, IGrupDersiRepository
    {
        public GrupDersiRepository(SporSalonuDbContext baglam) : base(baglam)
        {
        }

        public async Task<GrupDersi?> DetayliGetirAsync(int id)
        {
            return await Tablo.Include(d => d.Antrenor)
                .Include(d => d.Kayitlar).ThenInclude(k => k.Uye)
                .FirstOrDefaultAsync(d => d.Id == id);
        }

        // Pazartesiden pazara, saat sırasıyla
        public async Task<List<GrupDersi>> HaftalikProgramAsync()
        {
            List<GrupDersi> dersler = await Tablo.Include(d => d.Antrenor).Include(d => d.Kayitlar).ToListAsync();
            return dersler.OrderBy(d => ((int)d.Gun + 6) % 7).ThenBy(d => d.BaslangicSaati).ToList();
        }

        public async Task<List<GrupDersi>> UyeninDersleriAsync(int uyeId)
        {
            return await Tablo.Include(d => d.Antrenor)
                .Where(d => d.Kayitlar.Any(k => k.UyeId == uyeId))
                .ToListAsync();
        }
    }
}
