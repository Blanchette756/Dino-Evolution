using System.Globalization;
using EvolusiDino;
using EvolusiDino.AI;
using Raylib_cs;

// Angka desimal selalu memakai titik (penting untuk file CSV di komputer berbahasa Indonesia)
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

bool headless = args.Contains("--headless");
int seed = AmbilAngka("--seed", 42);
Config.GenerasiMaks = AmbilAngka("--gen", Config.GenerasiMaks);

bool tanpaMl = args.Contains("--tanpa-ml");
bool latihUlang = args.Contains("--latih");

// "Mata" dino: 7 angka dari keadaan game. Dataset diubah ke 7 fitur yang sama (lihat ML/DatasetDino.cs).
ISumberFitur sumberFitur = new FiturSensor();

// Tahap 1 (ML): latih otak dari dataset archive.zip -> bobot_awal.csv
if (!tanpaMl && (latihUlang || !File.Exists(Config.FileBobotAwal)))
    LatihDariDataset();
if (args.Contains("--hanya-latih")) return;

// Tahap 2 (GA): populasi awal diisi dari bobot_awal.csv, lalu dievolusikan
var sim = new Simulasi(sumberFitur, seed, pakaiBobotAwal: !tanpaMl);

if (headless) JalankanTanpaJendela();
else JalankanDenganJendela();

void JalankanTanpaJendela()
{
    Console.WriteLine($"Evolusi Dino (tanpa jendela) | populasi {Config.UkuranPopulasi} | generasi maks {Config.GenerasiMaks}");
    Console.WriteLine($"Bobot awal: {sim.SumberBobotAwal} | otak {string.Join("-", sim.UkuranOtak)} ({sim.JumlahGen} bobot)");
    int dicetak = 0;
    while (!sim.EvolusiSelesai)
    {
        sim.Langkah();
        while (dicetak < sim.Riwayat.Count)
        {
            var (terbaik, rata) = sim.Riwayat[dicetak];
            Console.WriteLine($"Generasi {dicetak + 1,3}: terbaik {terbaik,7:F0} | rata-rata {rata,7:F0}");
            dicetak++;
        }
    }
    Console.WriteLine($"Selesai: {sim.AlasanBerhenti}. Skor terbaik {sim.SkorTerbaikSemua:F0}.");
    Console.WriteLine($"Disimpan: {Config.FileLog}, {Config.FileDinoTerbaik}");
}

void JalankanDenganJendela()
{
    Raylib.SetConfigFlags(ConfigFlags.Msaa4xHint);
    Raylib.InitWindow(Config.LebarLayar, Config.TinggiLayar, "Evolusi Dino - Genetic Algorithm");
    Raylib.SetTargetFPS(60);

    int[] pilihanKecepatan = { 1, 5, 20, 100 };
    int kecepatan = 1;
    bool jeda = false;

    while (!Raylib.WindowShouldClose())
    {
        if (Raylib.IsKeyPressed(KeyboardKey.One)) kecepatan = pilihanKecepatan[0];
        if (Raylib.IsKeyPressed(KeyboardKey.Two)) kecepatan = pilihanKecepatan[1];
        if (Raylib.IsKeyPressed(KeyboardKey.Three)) kecepatan = pilihanKecepatan[2];
        if (Raylib.IsKeyPressed(KeyboardKey.Four)) kecepatan = pilihanKecepatan[3];
        if (Raylib.IsKeyPressed(KeyboardKey.Space)) jeda = !jeda;
        if (Raylib.IsKeyPressed(KeyboardKey.R)) sim.MulaiUlang();

        if (!jeda)
        {
            // Mode tonton dino terbaik selalu berjalan normal supaya enak dilihat
            int langkah = sim.EvolusiSelesai ? 1 : kecepatan;
            for (int i = 0; i < langkah; i++) sim.Langkah();
        }

        Raylib.BeginDrawing();
        Tampilan.Gambar(sim, sim.EvolusiSelesai ? 1 : kecepatan, jeda);
        Raylib.EndDrawing();
    }
    Raylib.CloseWindow();
}

void LatihDariDataset()
{
    string? pathZip = CariFile(Config.FileDataset);
    if (pathZip == null)
    {
        Console.WriteLine($"{Config.FileDataset} tidak ditemukan, populasi awal memakai bobot acak.");
        return;
    }
    EvolusiDino.ML.PelatihanOtak.PakaiAugmentasi = !args.Contains("--tanpa-augmentasi");
    var bobot = EvolusiDino.ML.PipelineMl.Jalankan(pathZip, Simulasi.UkuranOtakUntuk(sumberFitur), seed);
    File.WriteAllText(Config.FileBobotAwal,
        string.Join(",", bobot.Select(b => b.ToString("R", CultureInfo.InvariantCulture))));
}

// Cari file di folder kerja, lalu naik dari folder exe (supaya F5 di Visual Studio juga menemukan archive.zip)
static string? CariFile(string nama)
{
    if (File.Exists(nama)) return nama;
    var dir = new DirectoryInfo(AppContext.BaseDirectory);
    for (int i = 0; i < 5 && dir != null; i++, dir = dir.Parent)
    {
        string p = Path.Combine(dir.FullName, nama);
        if (File.Exists(p)) return p;
    }
    return null;
}

int AmbilAngka(string nama, int bawaan)
{
    int i = Array.IndexOf(args, nama);
    return i >= 0 && i + 1 < args.Length && int.TryParse(args[i + 1], out int v) ? v : bawaan;
}
