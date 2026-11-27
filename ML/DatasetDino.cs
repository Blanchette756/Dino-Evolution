using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Text;
using EvolusiDino.Game;

namespace EvolusiDino.ML;

/// <summary>Satu contoh data: 7 fitur (sama persis dengan FiturSensor) + label aksi dari pemain manusia.</summary>
public record Sampel(string NamaFile, float[] Fitur, Aksi Label);

/// <summary>
/// Membaca dataset Kaggle "AI bot for Chrome dino game" langsung dari archive.zip.
///
/// Isi dataset: gambar 540x160 hasil deteksi tepi (garis putih di latar hitam) dari area DI DEPAN dino,
/// dikelompokkan per folder sesuai tombol yang ditekan pemain: images/ideal, images/jump, images/duck.
///
/// Gambar TIDAK dimasukkan mentah ke otak. Dari setiap gambar diambil 7 fitur yang artinya sama dengan
/// AI/FiturSensor.cs (jarak, lebar, tinggi rintangan, dst.), sehingga model hasil training bisa langsung
/// dipakai sebagai bobot awal dino di game. Skala gambar hampir 1:1 dengan game ini
/// (kaktus kecil ±34 px, kaktus besar ±48 px), jadi ukuran piksel bisa dipakai langsung.
/// </summary>
public static class DatasetDino
{
    // Rentang baris (diukur dari garis tanah ke atas) tempat rintangan dicari.
    // Di bawah 10 px ada gundukan tanah dan kerikil, di atas 75 px hanya ada awan/skor.
    const int BatasBawah = 10;
    const int BatasAtas = 75;
    const int CelahGabung = 8;   // kolom kosong <= 8 px masih dianggap satu rintangan (kelompok kaktus)
    const int LebarMinimum = 4;  // objek lebih sempit dari ini dianggap noise

    public static List<Sampel> Muat(string pathZip)
    {
        var hasil = new List<Sampel>();
        using var zip = ZipFile.OpenRead(pathZip);
        foreach (var entri in zip.Entries)
        {
            if (!entri.FullName.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase)) continue;
            Aksi? label = LabelDariFolder(entri.FullName);
            if (label == null) continue;

            using var aliran = entri.Open();
            using var ms = new MemoryStream();
            aliran.CopyTo(ms);
            ms.Position = 0;
            using var gambar = new Bitmap(ms);
            hasil.Add(new Sampel(entri.FullName, EkstrakFitur(gambar), label.Value));
        }
        return hasil;
    }

    static Aksi? LabelDariFolder(string path)
    {
        var p = path.Replace('\\', '/').ToLowerInvariant();
        if (p.Contains("/ideal/")) return Aksi.Diam;
        if (p.Contains("/jump/")) return Aksi.Lompat;
        if (p.Contains("/duck/")) return Aksi.Menunduk;
        return null;
    }

    /// <summary>Gambar tepi -> 7 fitur dengan arti yang sama seperti FiturSensor.Hitung.</summary>
    public static float[] EkstrakFitur(Bitmap gambar)
    {
        int w = gambar.Width, h = gambar.Height;
        bool[,] putih = BacaPiksel(gambar);

        // 1) Garis tanah = baris paling atas yang lebih dari separuhnya putih (dicari dari bawah)
        int tanah = h - 1;
        for (int y = h - 1; y >= h / 2; y--)
        {
            int n = 0;
            for (int x = 0; x < w; x++) if (putih[x, y]) n++;
            if (n > w / 2) tanah = y;
            else if (tanah != h - 1) break;
        }

        // 2) Kolom yang berisi piksel rintangan
        int yAtas = Math.Max(0, tanah - BatasAtas), yBawah = tanah - BatasBawah;
        var adaIsi = new bool[w];
        for (int x = 0; x < w; x++)
            for (int y = yAtas; y <= yBawah && !adaIsi[x]; y++)
                adaIsi[x] |= putih[x, y];

        // 3) Gabungkan kolom berdekatan menjadi objek, lalu ukur tiap objek
        var objek = new List<(int Kiri, int Kanan, int Puncak, int Dasar)>();
        int xMulai = -1, kosong = 0;
        for (int x = 0; x <= w; x++)
        {
            bool isi = x < w && adaIsi[x];
            if (isi)
            {
                if (xMulai < 0) xMulai = x;
                kosong = 0;
            }
            else if (xMulai >= 0 && (++kosong > CelahGabung || x == w))
            {
                int xAkhir = x - kosong;
                if (xAkhir - xMulai + 1 >= LebarMinimum)
                {
                    int puncak = int.MaxValue, dasar = int.MinValue;
                    for (int xx = xMulai; xx <= xAkhir; xx++)
                        for (int y = yAtas; y <= yBawah; y++)
                            if (putih[xx, y]) { puncak = Math.Min(puncak, y); dasar = Math.Max(dasar, y); }
                    objek.Add((xMulai, xAkhir, puncak, dasar));
                }
                xMulai = -1;
                kosong = 0;
            }
        }

        // 4) Isi fitur. Dino tidak terlihat di gambar (gambar dimulai tepat di depan dino),
        //    jadi kecepatan game dan posisi dino tidak diketahui -> diisi 0 (awal game, dino di tanah).
        var f = new float[7];
        if (objek.Count == 0)
        {
            f[0] = 1f;
            f[6] = 1f;
            return f;
        }
        var r1 = objek[0];
        int lebar = r1.Kanan - r1.Kiri + 1;
        bool menempelTanah = r1.Dasar >= yBawah - 1;          // kaktus (atau burung yang sangat rendah)
        float tinggiDariBawah = menempelTanah ? 0 : tanah - r1.Dasar;
        int tinggi = menempelTanah ? tanah - r1.Puncak : r1.Dasar - r1.Puncak + 1;

        f[0] = Math.Clamp(r1.Kiri / 500f, 0f, 1f);
        f[1] = lebar / 80f;
        f[2] = tinggi / 60f;
        f[3] = tinggiDariBawah / 70f;
        f[4] = 0f;
        f[5] = 0f;
        f[6] = objek.Count > 1 ? Math.Clamp(objek[1].Kiri / 800f, 0f, 1f) : 1f;
        return f;
    }

    static bool[,] BacaPiksel(Bitmap gambar)
    {
        int w = gambar.Width, h = gambar.Height;
        var data = gambar.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
        try
        {
            var bytes = new byte[data.Stride * h];
            Marshal.Copy(data.Scan0, bytes, 0, bytes.Length);
            var putih = new bool[w, h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = y * data.Stride + x * 3;
                    putih[x, y] = (bytes[i] + bytes[i + 1] + bytes[i + 2]) > 3 * 128;
                }
            return putih;
        }
        finally { gambar.UnlockBits(data); }
    }

    /// <summary>Simpan fitur hasil ekstraksi supaya bisa diperiksa / dibuat grafik untuk laporan.</summary>
    public static void SimpanCsv(IEnumerable<Sampel> data, string path)
    {
        var sb = new StringBuilder("file,jarak,lebar,tinggi,tinggi_dari_tanah,kecepatan,posisi_y,jarak_kedua,label\n");
        foreach (var s in data)
            sb.Append(s.NamaFile).Append(',')
              .Append(string.Join(",", s.Fitur.Select(v => v.ToString("0.####", CultureInfo.InvariantCulture))))
              .Append(',').Append(s.Label).Append('\n');
        File.WriteAllText(path, sb.ToString());
    }
}
