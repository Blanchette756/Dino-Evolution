using System.Text.RegularExpressions;

namespace EvolusiDino.ML;

/// <summary>
/// Pembagian data yang aman dari "kebocoran" (data leakage).
///
/// Dataset direkam dari video, jadi satu kali menekan tombol menghasilkan beberapa frame berurutan yang
/// hampir identik (misal jump/frame_37 ... frame_45). Kalau frame_40 masuk data latih dan frame_41 masuk
/// data uji, model seolah-olah sudah "melihat" soal ujiannya dan akurasinya terlihat terlalu bagus.
/// Karena itu frame berurutan dari kelas yang sama dijadikan satu KELOMPOK, dan pembagian latih / validasi /
/// uji dilakukan per kelompok, per kelas (stratified group split).
/// </summary>
public static class PembagianData
{
    const int CelahFrame = 3;        // selisih nomor frame <= 3 dianggap satu kejadian
    const int UkuranGrupMaks = 20;   // kelompok "diam" bisa ratusan frame; dipotong supaya pembagian tetap rata

    static readonly Regex PolaNama = new(@"([^/\\]+)/([A-Za-z]+)_(\d+)\.jpg$", RegexOptions.IgnoreCase);

    /// <summary>Nomor kelompok untuk setiap sampel.</summary>
    public static int[] BuatGrup(List<Sampel> data)
    {
        var grup = new int[data.Count];
        var urut = Enumerable.Range(0, data.Count)
            .Select(i =>
            {
                var m = PolaNama.Match(data[i].NamaFile);
                string kunci = m.Success ? m.Groups[1].Value + "/" + m.Groups[2].Value : data[i].NamaFile;
                int nomor = m.Success ? int.Parse(m.Groups[3].Value) : 0;
                return (i, kunci, nomor);
            })
            .OrderBy(t => t.kunci).ThenBy(t => t.nomor)
            .ToList();

        int id = -1, ukuran = 0;
        for (int k = 0; k < urut.Count; k++)
        {
            bool sambung = k > 0 && urut[k].kunci == urut[k - 1].kunci
                           && urut[k].nomor - urut[k - 1].nomor <= CelahFrame
                           && ukuran < UkuranGrupMaks;
            if (!sambung) { id++; ukuran = 0; }
            grup[urut[k].i] = id;
            ukuran++;
        }
        return grup;
    }

    /// <summary>
    /// Membagi indeks data ke beberapa bagian sesuai rasio (misal 0.70/0.15/0.15, atau 5 x 0.2 untuk k-fold).
    /// Dilakukan per kelas; kelompok besar ditempatkan dulu ke bagian yang paling "kurang" dari targetnya.
    /// </summary>
    public static List<int>[] Bagi(List<Sampel> data, int[] grup, double[] rasio, int seed)
    {
        var acak = new Random(seed);
        var hasil = rasio.Select(_ => new List<int>()).ToArray();

        foreach (var kelas in Enumerable.Range(0, data.Count).GroupBy(i => data[i].Label))
        {
            var daftarGrup = kelas.GroupBy(i => grup[i])
                .Select(g => g.ToList())
                .OrderBy(_ => acak.Next())           // acak dulu supaya kelompok seukuran tidak selalu ke bagian yang sama
                .OrderByDescending(g => g.Count)
                .ToList();
            int total = kelas.Count();
            var terisi = new int[rasio.Length];
            foreach (var g in daftarGrup)
            {
                int tujuan = 0;
                double kurangTerbesar = double.MinValue;
                for (int b = 0; b < rasio.Length; b++)
                {
                    double kurang = rasio[b] * total - terisi[b];
                    if (kurang > kurangTerbesar) { kurangTerbesar = kurang; tujuan = b; }
                }
                hasil[tujuan].AddRange(g);
                terisi[tujuan] += g.Count;
            }
        }
        return hasil;
    }
}
