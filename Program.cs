using System.Globalization;
using EvolusiDino;
using EvolusiDino.AI;
using Raylib_cs;

CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

bool headless = args.Contains("--headless");
int seed = AmbilAngka("--seed", 42);
Config.GenerasiMaks = AmbilAngka("--gen", Config.GenerasiMaks);
bool tanpaMl = args.Contains("--tanpa-ml");
bool latihUlang = args.Contains("--latih");

ISumberFitur sumberFitur = new FiturSensor();

if (!tanpaMl && (latihUlang || !File.Exists(Config.FileBobotAwal)))
    LatihDariDataset();

if (args.Contains("--hanya-latih"))
    return;

var sim = new Simulasi(sumberFitur, seed, pakaiBobotAwal: !tanpaMl);

if (headless)
    JalankanTanpaJendela();
else
    JalankanDenganJendela();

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
    AturIkonJendela();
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
            int langkah = sim.EvolusiSelesai ? 1 : kecepatan;
            for (int i = 0; i < langkah; i++)
                sim.Langkah();
        }

        Raylib.BeginDrawing();
        Tampilan.Gambar(sim, sim.EvolusiSelesai ? 1 : kecepatan, jeda);
        Raylib.EndDrawing();
    }

    Raylib.CloseWindow();
}

static void AturIkonJendela()
{
    string? pathLogo = CariFile(Config.FileLogo);
    if (pathLogo == null) return;

    var logo = Raylib.LoadImage(pathLogo);
    if (Raylib.IsImageValid(logo))
    {
        Raylib.ImageFormat(ref logo, PixelFormat.UncompressedR8G8B8A8);
        Raylib.SetWindowIcon(logo);
        Raylib.UnloadImage(logo);
    }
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
    File.WriteAllText(
        Config.FileBobotAwal,
        string.Join(",", bobot.Select(b => b.ToString("R", CultureInfo.InvariantCulture)))
    );
}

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
