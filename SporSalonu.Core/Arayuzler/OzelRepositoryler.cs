using SporSalonu.Core.Varliklar;

namespace SporSalonu.Core.Arayuzler
{
    // Genel işlemlerin dışında ilişkili verilerle birlikte okuma gereken tablolar için ek sorgular

    public interface IUyeRepository : IRepository<Uye>
    {
        // Üyeliklerini ve ödemelerini de yükler (aktif üyelik ve borç hesabı için)
        Task<Uye?> DetayliGetirAsync(int id);
        Task<List<Uye>> AraAsync(string metin);
    }

    public interface IUyelikRepository : IRepository<Uyelik>
    {
        Task<Uyelik?> OdemeleriyleGetirAsync(int id);
        Task<List<Uyelik>> UyeninUyelikleriAsync(int uyeId);

        // Üye, paket ve ödemelerle birlikte bütün üyelikler (en yeni başta)
        Task<List<Uyelik>> TumunuDetayliGetirAsync();
    }

    public interface IGrupDersiRepository : IRepository<GrupDersi>
    {
        // Antrenör ve kayıtlı üyelerle birlikte
        Task<GrupDersi?> DetayliGetirAsync(int id);
        Task<List<GrupDersi>> HaftalikProgramAsync();
        Task<List<GrupDersi>> UyeninDersleriAsync(int uyeId);
    }
}
