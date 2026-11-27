namespace EvolusiDino.AI;

/*
 * KERANGKA untuk tahap berikutnya: memakai CNN hasil training di Python (dataset Kaggle).
 * File ini sengaja masih berupa komentar supaya proyek bisa di-build tanpa model ONNX.
 *
 * Langkah menyambungkan:
 *   1. Di Python: latih CNN (diam / lompat / menunduk), lalu ekspor DUA hal:
 *        - mata_cnn.onnx    : CNN TANPA lapisan terakhir, keluarannya vektor ciri (misal 64 angka)
 *        - bobot_awal.csv   : bobot lapisan terakhir (65 x 3 = 195 angka, urutan [bias, w0..w63]
 *                             per neuron keluaran Diam, Lompat, Menunduk)
 *   2. Tambahkan paket NuGet:  dotnet add package Microsoft.ML.OnnxRuntime
 *   3. Buat kelas di bawah ini, lalu di Program.cs ganti  new FiturSensor()  dengan  new FiturCnn("mata_cnn.onnx").
 *      Ukuran otak otomatis menjadi {64, 3}, dan populasi awal diisi dari bobot_awal.csv.
 *
 * Catatan penting:
 *   - Gambar yang dimasukkan harus diproses PERSIS sama seperti saat training di Python
 *     (ukuran, grayscale, normalisasi 0..1, area potongan layar).
 *   - Semua dino berbagi rintangan yang sama, jadi CNN cukup dijalankan SEKALI per tick,
 *     lalu hasilnya dipakai semua dino (simpan di cache berdasarkan dunia.Tick).
 *
 * using Microsoft.ML.OnnxRuntime;
 * using Microsoft.ML.OnnxRuntime.Tensors;
 * using Raylib_cs;
 *
 * public class FiturCnn : ISumberFitur, IDisposable
 * {
 *     const int Sisi = 80;
 *     readonly InferenceSession sesi;
 *     readonly string namaInput;
 *     long tickCache = -1;
 *     float[] cache = Array.Empty<float>();
 *
 *     public FiturCnn(string pathOnnx)
 *     {
 *         sesi = new InferenceSession(pathOnnx);
 *         namaInput = sesi.InputMetadata.Keys.First();
 *         JumlahFitur = sesi.OutputMetadata.First().Value.Dimensions.Last();
 *     }
 *
 *     public string Nama => "CNN (ONNX)";
 *     public int JumlahFitur { get; }
 *
 *     public void Hitung(Game.Dunia dunia, Game.Dino dino, float[] hasil)
 *     {
 *         if (dunia.Tick != tickCache)
 *         {
 *             // 1) ambil gambar area game, 2) grayscale + resize 80x80, 3) normalisasi 0..1
 *             Image img = Raylib.LoadImageFromScreen();
 *             Raylib.ImageCrop(ref img, new Rectangle(0, 0, Config.LebarLayar, Config.TinggiAreaGame));
 *             Raylib.ImageColorGrayscale(ref img);
 *             Raylib.ImageResize(ref img, Sisi, Sisi);
 *             var tensor = new DenseTensor<float>(new[] { 1, Sisi, Sisi, 1 }); // sesuaikan dengan input model
 *             unsafe
 *             {
 *                 Color* px = Raylib.LoadImageColors(img);
 *                 for (int y = 0; y < Sisi; y++)
 *                     for (int x = 0; x < Sisi; x++)
 *                         tensor[0, y, x, 0] = px[y * Sisi + x].R / 255f;
 *                 Raylib.UnloadImageColors(px);
 *             }
 *             Raylib.UnloadImage(img);
 *
 *             using var keluaran = sesi.Run(new[] { NamedOnnxValue.CreateFromTensor(namaInput, tensor) });
 *             cache = keluaran.First().AsEnumerable<float>().ToArray();
 *             tickCache = dunia.Tick;
 *         }
 *         Array.Copy(cache, hasil, JumlahFitur);
 *     }
 *
 *     public void Dispose() => sesi.Dispose();
 * }
 */
