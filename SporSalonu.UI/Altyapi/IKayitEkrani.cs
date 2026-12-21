namespace SporSalonu.UI.Altyapi
{
    // Ribbon'daki "Yeni / Düzenle / Sil / Yenile / Excel" düğmeleri hangi sekme açıksa onun üzerinde çalışır.
    // Ana form ekranın türünü bilmez; sadece bu arayüzü bilir (çok biçimlilik).
    public interface IKayitEkrani
    {
        string Baslik { get; }

        // Ekran bu işlemi desteklemiyorsa ilgili düğme pasif görünür
        bool YeniDestekleniyor { get; }
        bool SecimVar { get; }
        bool DuzenlemeDestekleniyor { get; }
        bool SilmeDestekleniyor { get; }

        Task YeniAsync();
        Task DuzenleAsync();
        Task SilAsync();
        Task YenileAsync();
        void DisaAktar(string dosyaYolu);
        void PdfAktar(string dosyaYolu);

        // Seçim değişince ana form düğmeleri günceller
        event EventHandler? DurumDegisti;
    }
}
