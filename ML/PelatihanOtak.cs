using EvolusiDino.AI;

namespace EvolusiDino.ML;

public record TitikKurva(int Epoch, double LossLatih, double LossValidasi, double AkurasiValidasi, double MacroF1Validasi);

public class HasilPelatihan
{
    public required double[] Bobot;
    public required int EpochTerbaik;
    public required List<TitikKurva> Kurva;
}

/// <summary>
/// Supervised learning (behavior cloning): otak dino dilatih meniru tombol yang ditekan pemain di dataset.
/// Arsitektur dan urutan bobot SAMA PERSIS dengan AI/Otak.cs (tanh di lapisan tersembunyi, keluaran linear),
/// sehingga hasilnya bisa langsung disimpan sebagai bobot_awal.csv dan dipakai GA.
///
/// - Loss            : softmax cross-entropy berbobot kelas (class weight = akar dari N / (K * n_kelas))
/// - Optimizer       : Adam, mini-batch 64, regularisasi L2
/// - Augmentasi      : posisi & ukuran rintangan digeser sedikit secara acak tiap epoch (hanya data latih)
/// - Early stopping  : berhenti kalau validation loss tidak membaik selama <see cref="Kesabaran"/> epoch,
///                     lalu bobot dengan validation loss terendah yang dipakai
/// </summary>
public static class PelatihanOtak
{
    const int UkuranBatch = 64;
    const double LajuBelajar = 0.01;
    const double L2 = 1e-4;
    const int EpochMaks = 600;
    const int Kesabaran = 60;

    public static bool PakaiAugmentasi = true;
    /// <summary>
    /// 1 = bobot kelas penuh, 0.5 = akar (bawaan), 0 = tanpa bobot. Akar dipilih lewat 5-fold CV (macro-F1 terbaik);
    /// bobot penuh membuat model terlalu sering menunduk (precision Menunduk rendah).
    /// </summary>
    public const double PangkatBobotKelas = 0.5;

    public static HasilPelatihan Latih(List<Sampel> latih, List<Sampel> validasi, int[] ukuran, int seed)
    {
        var acak = new Random(seed);
        int k = ukuran[^1];

        var bobotKelas = HitungBobotKelas(latih, k);

        // ---- Inisialisasi bobot (Xavier) dengan urutan [bias, w0..w(n-1)] per neuron ----
        var w = new double[Otak.HitungJumlahBobot(ukuran)];
        int idx = 0;
        for (int l = 0; l < ukuran.Length - 1; l++)
        {
            double skala = Math.Sqrt(1.0 / ukuran[l]);
            for (int j = 0; j < ukuran[l + 1]; j++)
            {
                w[idx++] = 0; // bias
                for (int i = 0; i < ukuran[l]; i++) w[idx++] = (acak.NextDouble() * 2 - 1) * skala;
            }
        }

        var grad = new double[w.Length];
        var m = new double[w.Length];
        var v = new double[w.Length];
        int t = 0;
        var aktivasi = ukuran.Select(n => new double[n]).ToArray();
        var delta = ukuran.Select(n => new double[n]).ToArray();
        var masukan = new float[ukuran[0]];

        var kurva = new List<TitikKurva>();
        double lossValTerbaik = double.MaxValue;
        double[] bobotTerbaik = (double[])w.Clone();
        int epochTerbaik = 0;

        for (int epoch = 1; epoch <= EpochMaks; epoch++)
        {
            var urutan = latih.OrderBy(_ => acak.Next()).ToList();
            double lossEpoch = 0, bobotEpoch = 0;
            for (int awal = 0; awal < urutan.Count; awal += UkuranBatch)
            {
                Array.Clear(grad);
                var batch = urutan.Skip(awal).Take(UkuranBatch).ToList();
                double totalBobot = batch.Sum(s => bobotKelas[(int)s.Label]);
                foreach (var s in batch)
                {
                    Array.Copy(s.Fitur, masukan, masukan.Length);
                    if (PakaiAugmentasi) Augmentasi(masukan, acak);
                    double bk = bobotKelas[(int)s.Label];
                    lossEpoch += bk * Backprop(w, ukuran, masukan, (int)s.Label, bk / totalBobot, aktivasi, delta, grad);
                    bobotEpoch += bk;
                }

                t++;
                for (int p = 0; p < w.Length; p++)
                {
                    double g = grad[p] + L2 * w[p];
                    m[p] = 0.9 * m[p] + 0.1 * g;
                    v[p] = 0.999 * v[p] + 0.001 * g * g;
                    double mHat = m[p] / (1 - Math.Pow(0.9, t));
                    double vHat = v[p] / (1 - Math.Pow(0.999, t));
                    w[p] -= LajuBelajar * mHat / (Math.Sqrt(vHat) + 1e-8);
                }
            }

            // ---- Validasi ----
            double lossVal = Loss(w, ukuran, validasi, bobotKelas);
            var metrikVal = Evaluasi(w, ukuran, validasi);
            kurva.Add(new TitikKurva(epoch, lossEpoch / bobotEpoch, lossVal, metrikVal.Akurasi, metrikVal.MacroF1));

            if (lossVal < lossValTerbaik - 1e-5)
            {
                lossValTerbaik = lossVal;
                bobotTerbaik = (double[])w.Clone();
                epochTerbaik = epoch;
            }
            else if (epoch - epochTerbaik >= Kesabaran) break; // early stopping
        }

        return new HasilPelatihan { Bobot = bobotTerbaik, EpochTerbaik = epochTerbaik, Kurva = kurva };
    }

    /// <summary>class weight = (N / (K * n_kelas))^PangkatBobotKelas, dihitung dari data latih saja.</summary>
    static double[] HitungBobotKelas(List<Sampel> latih, int k)
    {
        var b = new double[k];
        for (int c = 0; c < k; c++)
        {
            int n = latih.Count(s => (int)s.Label == c);
            b[c] = n == 0 ? 0 : Math.Pow((double)latih.Count / (k * n), PangkatBobotKelas);
        }
        return b;
    }

    /// <summary>
    /// Augmentasi ringan yang meniru variasi antar-frame: rintangan bergeser ±6 px dan ukurannya berubah ±2 px.
    /// Fitur kecepatan (f4) dan posisi dino (f5) tidak diubah.
    /// </summary>
    static void Augmentasi(float[] f, Random acak)
    {
        float Acak(float px) => (float)(acak.NextDouble() * 2 - 1) * px;
        if (f[0] < 1f) f[0] = Math.Clamp(f[0] + Acak(6) / 500f, 0f, 1f);
        if (f[1] > 0f) f[1] = Math.Max(0f, f[1] + Acak(2) / 80f);
        if (f[2] > 0f) f[2] = Math.Max(0f, f[2] + Acak(2) / 60f);
        if (f[3] > 0f) f[3] = Math.Max(0f, f[3] + Acak(2) / 70f);
        if (f[6] < 1f) f[6] = Math.Clamp(f[6] + Acak(6) / 800f, 0f, 1f);
    }

    /// <summary>Forward + backward satu sampel; gradien ditambahkan ke <paramref name="grad"/>. Mengembalikan loss.</summary>
    static double Backprop(double[] w, int[] ukuran, float[] x, int label, double faktor,
                           double[][] a, double[][] delta, double[] grad)
    {
        int L = ukuran.Length;
        double loss = Forward(w, ukuran, x, a, delta[L - 1], label);
        for (int j = 0; j < ukuran[^1]; j++) delta[L - 1][j] *= faktor;

        int akhirLapisan = w.Length;
        for (int l = L - 2; l >= 0; l--)
        {
            int nMasuk = ukuran[l], nKeluar = ukuran[l + 1];
            int awalLapisan = akhirLapisan - nKeluar * (nMasuk + 1);
            if (l > 0) Array.Clear(delta[l]);
            for (int j = 0; j < nKeluar; j++)
            {
                int b = awalLapisan + j * (nMasuk + 1);
                double d = delta[l + 1][j];
                grad[b] += d;
                for (int i = 0; i < nMasuk; i++)
                {
                    grad[b + 1 + i] += d * a[l][i];
                    if (l > 0) delta[l][i] += d * w[b + 1 + i];
                }
            }
            if (l > 0)
                for (int i = 0; i < nMasuk; i++) delta[l][i] *= 1 - a[l][i] * a[l][i]; // turunan tanh
            akhirLapisan = awalLapisan;
        }
        return loss;
    }

    /// <summary>Forward (identik dengan Otak.Putuskan) + softmax. Mengisi p - onehot ke deltaKeluar, mengembalikan cross-entropy.</summary>
    static double Forward(double[] w, int[] ukuran, float[] x, double[][] a, double[] deltaKeluar, int label)
    {
        int L = ukuran.Length;
        for (int i = 0; i < ukuran[0]; i++) a[0][i] = x[i];
        int idx = 0;
        for (int l = 0; l < L - 1; l++)
        {
            bool terakhir = l == L - 2;
            for (int j = 0; j < ukuran[l + 1]; j++)
            {
                double z = w[idx++];
                for (int i = 0; i < ukuran[l]; i++) z += w[idx++] * a[l][i];
                a[l + 1][j] = terakhir ? z : Math.Tanh(z);
            }
        }
        var keluar = a[L - 1];
        double maks = keluar.Max(), jumlah = 0;
        for (int j = 0; j < keluar.Length; j++) jumlah += Math.Exp(keluar[j] - maks);
        for (int j = 0; j < keluar.Length; j++)
            deltaKeluar[j] = Math.Exp(keluar[j] - maks) / jumlah - (j == label ? 1 : 0);
        return -(keluar[label] - maks - Math.Log(jumlah));
    }

    /// <summary>Rata-rata cross-entropy berbobot kelas pada sebuah himpunan data (tanpa augmentasi).</summary>
    static double Loss(double[] w, int[] ukuran, List<Sampel> data, double[] bobotKelas)
    {
        var a = ukuran.Select(n => new double[n]).ToArray();
        var d = new double[ukuran[^1]];
        double total = 0, totalBobot = 0;
        foreach (var s in data)
        {
            double bk = bobotKelas[(int)s.Label];
            total += bk * Forward(w, ukuran, s.Fitur, a, d, (int)s.Label);
            totalBobot += bk;
        }
        return totalBobot == 0 ? 0 : total / totalBobot;
    }

    public static Metrik Evaluasi(double[] w, int[] ukuran, IEnumerable<Sampel> data)
    {
        var metrik = new Metrik();
        var otak = new Otak(ukuran, w);
        foreach (var s in data) metrik.Tambah(s.Label, otak.Putuskan(s.Fitur));
        return metrik;
    }
}
