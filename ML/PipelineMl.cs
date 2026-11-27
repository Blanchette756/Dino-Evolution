using System.Globalization;
using System.Text;
using EvolusiDino.Game;

namespace EvolusiDino.ML;

/// <summary>
/// Seluruh tahap machine learning, dari dataset sampai bobot awal untuk GA:
///   1. Baca archive.zip -> 7 fitur per gambar
///   2. Kelompokkan frame berurutan, bagi data latih 70% / validasi 15% / uji 15% (per kelas, per kelompok)
///   3. Latih otak (early stopping pada data validasi), nilai di data uji, bandingkan dengan baseline
///   4. 5-fold cross-validation untuk perkiraan performa yang lebih stabil
///   5. Simpan bobot model (bobot_awal.csv), laporan, dan kurva training
/// </summary>
public static class PipelineMl
{
    static readonly double[] RasioHoldOut = { 0.70, 0.15, 0.15 };
    const int JumlahFold = 5;

    public static double[] Jalankan(string pathZip, int[] ukuran, int seed)
    {
        var laporan = new StringBuilder();
        void Tulis(string s = "") { Console.WriteLine(s); laporan.AppendLine(s); }

        // ---------- 1. Dataset ----------
        Tulis($"[ML] Dataset: {pathZip}");
        var data = DatasetDino.Muat(pathZip);
        DatasetDino.SimpanCsv(data, Config.FileFiturDataset);
        var grup = PembagianData.BuatGrup(data);

        // ---------- 2. Pembagian latih / validasi / uji ----------
        var bagian = PembagianData.Bagi(data, grup, RasioHoldOut, seed);
        var latih = bagian[0].Select(i => data[i]).ToList();
        var validasi = bagian[1].Select(i => data[i]).ToList();
        var uji = bagian[2].Select(i => data[i]).ToList();

        Tulis();
        Tulis("Pembagian data (per kelas, frame berurutan tidak dipisah):");
        Tulis($"  {"Kelas",-10}{"Gambar",8}{"Kelompok",10}{"Latih",8}{"Validasi",10}{"Uji",6}");
        foreach (Aksi c in Enum.GetValues<Aksi>())
        {
            int Hitung(List<int> b) => b.Count(i => data[i].Label == c);
            var idx = Enumerable.Range(0, data.Count).Where(i => data[i].Label == c).ToList();
            Tulis($"  {c,-10}{idx.Count,8}{idx.Select(i => grup[i]).Distinct().Count(),10}" +
                  $"{Hitung(bagian[0]),8}{Hitung(bagian[1]),10}{Hitung(bagian[2]),6}");
        }
        Tulis($"  {"Total",-10}{data.Count,8}{grup.Distinct().Count(),10}{latih.Count,8}{validasi.Count,10}{uji.Count,6}");

        // ---------- 3. Training + evaluasi ----------
        Tulis();
        Tulis($"[ML] Melatih otak {string.Join("-", ukuran)} | augmentasi: {(PelatihanOtak.PakaiAugmentasi ? "ya" : "tidak")} ...");
        var hasil = PelatihanOtak.Latih(latih, validasi, ukuran, seed);
        Tulis($"  Early stopping: berhenti di epoch {hasil.Kurva.Count}, bobot terbaik dari epoch {hasil.EpochTerbaik}");
        SimpanKurva(hasil.Kurva, Config.FileKurvaPelatihan);

        var mLatih = PelatihanOtak.Evaluasi(hasil.Bobot, ukuran, latih);
        var mVal = PelatihanOtak.Evaluasi(hasil.Bobot, ukuran, validasi);
        var mUji = PelatihanOtak.Evaluasi(hasil.Bobot, ukuran, uji);
        var mBaseline = new Metrik();
        foreach (var s in uji) mBaseline.Tambah(s.Label, Aksi.Diam);

        Tulis();
        Tulis($"  {"",-28}{"Accuracy",10}{"Macro-F1",10}");
        Tulis($"  {"Data latih",-28}{mLatih.Akurasi,10:P1}{mLatih.MacroF1,10:F3}");
        Tulis($"  {"Data validasi",-28}{mVal.Akurasi,10:P1}{mVal.MacroF1,10:F3}");
        Tulis($"  {"Data uji",-28}{mUji.Akurasi,10:P1}{mUji.MacroF1,10:F3}");
        Tulis($"  {"Baseline (selalu Diam), uji",-28}{mBaseline.Akurasi,10:P1}{mBaseline.MacroF1,10:F3}");
        Tulis();
        Tulis(mUji.Tabel("Hasil pada DATA UJI"));

        // ---------- 4. Cross-validation ----------
        Tulis($"[ML] {JumlahFold}-fold cross-validation (stratified, per kelompok frame) ...");
        var fold = PembagianData.Bagi(data, grup, Enumerable.Repeat(1.0 / JumlahFold, JumlahFold).ToArray(), seed);
        var gabungan = new Metrik();
        var akurasi = new List<double>();
        var macroF1 = new List<double>();
        var recall = Enumerable.Range(0, Metrik.JumlahKelas).Select(_ => new List<double>()).ToArray();
        for (int f = 0; f < JumlahFold; f++)
        {
            var sisaIdx = Enumerable.Range(0, JumlahFold).Where(x => x != f).SelectMany(x => fold[x]).ToList();
            var sisa = sisaIdx.Select(i => data[i]).ToList();
            var sisaGrup = sisaIdx.Select(i => grup[i]).ToArray();
            var dalam = PembagianData.Bagi(sisa, sisaGrup, new[] { 0.85, 0.15 }, seed + f);
            var h = PelatihanOtak.Latih(dalam[0].Select(i => sisa[i]).ToList(),
                                        dalam[1].Select(i => sisa[i]).ToList(), ukuran, seed + f);
            var m = PelatihanOtak.Evaluasi(h.Bobot, ukuran, fold[f].Select(i => data[i]));
            gabungan.Gabung(m);
            akurasi.Add(m.Akurasi);
            macroF1.Add(m.MacroF1);
            for (int c = 0; c < Metrik.JumlahKelas; c++) recall[c].Add(m.Recall(c));
            Tulis($"  Fold {f + 1}: n uji {m.Total,4} | accuracy {m.Akurasi:P1} | macro-F1 {m.MacroF1:F3} | " +
                  $"recall Diam {m.Recall(0):F2}, Lompat {m.Recall(1):F2}, Menunduk {m.Recall(2):F2}");
        }
        Tulis($"  Rata-rata  : accuracy {akurasi.Average():P1} ± {Std(akurasi):P1} | macro-F1 {macroF1.Average():F3} ± {Std(macroF1):F3}");
        Tulis($"  Recall rata-rata: Diam {recall[0].Average():F3}, Lompat {recall[1].Average():F3}, Menunduk {recall[2].Average():F3}");
        Tulis();
        Tulis(gabungan.Tabel($"Gabungan {JumlahFold} fold (setiap gambar dites tepat satu kali)"));

        // ---------- 5. Simpan ----------
        File.WriteAllText(Config.FileLaporanMl, laporan.ToString());
        Tulis($"[ML] Disimpan: {Config.FileBobotAwal}, {Config.FileLaporanMl}, {Config.FileKurvaPelatihan}, {Config.FileFiturDataset}");
        Tulis();
        return hasil.Bobot;
    }

    static double Std(List<double> x)
    {
        double rata = x.Average();
        return Math.Sqrt(x.Sum(v => (v - rata) * (v - rata)) / Math.Max(1, x.Count - 1));
    }

    static void SimpanKurva(List<TitikKurva> kurva, string path)
    {
        var sb = new StringBuilder("epoch,loss_latih,loss_validasi,akurasi_validasi,macro_f1_validasi\n");
        foreach (var k in kurva)
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "{0},{1:F5},{2:F5},{3:F4},{4:F4}",
                k.Epoch, k.LossLatih, k.LossValidasi, k.AkurasiValidasi, k.MacroF1Validasi));
        File.WriteAllText(path, sb.ToString());
    }
}
