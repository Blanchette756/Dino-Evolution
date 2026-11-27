using System.Globalization;
using EvolusiDino.AI;
using EvolusiDino.Game;

namespace EvolusiDino;

/// <summary>
/// Mengatur alur sesuai flowchart:
/// inisialisasi populasi -> setiap dino bermain -> hitung fitness -> kriteria berhenti?
///   tidak: seleksi -> crossover -> mutasi + elitisme -> generasi baru
///   ya   : tampilkan dino terbaik (mode tonton) dan grafik fitness
/// </summary>
public class Simulasi
{
    public readonly ISumberFitur SumberFitur;
    public readonly int[] UkuranOtak;
    public int JumlahGen => Otak.HitungJumlahBobot(UkuranOtak);

    readonly int seedDasar;
    AlgoritmaGenetika ga;
    readonly float[] fitur;

    public double[][] Populasi = Array.Empty<double[]>();
    public Otak[] OtakDino = Array.Empty<Otak>();
    public Dino[] Dinos = Array.Empty<Dino>();
    public Dunia Dunia = null!;

    public int Generasi { get; private set; }
    public readonly List<(double Terbaik, double RataRata)> Riwayat = new();
    public double SkorTerbaikSemua { get; private set; }
    public double[]? KromosomTerbaik { get; private set; }
    public string SumberBobotAwal { get; private set; } = "acak";

    public bool EvolusiSelesai { get; private set; }
    public string AlasanBerhenti { get; private set; } = "";
    public int PutaranTonton { get; private set; }

    public int JumlahHidup => Dinos.Count(d => d.Hidup);

    readonly bool pakaiBobotAwal;

    public Simulasi(ISumberFitur sumberFitur, int seed, bool pakaiBobotAwal = true)
    {
        SumberFitur = sumberFitur;
        seedDasar = seed;
        this.pakaiBobotAwal = pakaiBobotAwal;
        ga = new AlgoritmaGenetika(seed);
        fitur = new float[sumberFitur.JumlahFitur];
        UkuranOtak = UkuranOtakUntuk(sumberFitur);
        MulaiUlang();
    }

    /// <summary>Mode sensor: 1 lapisan tersembunyi. Mode CNN (fitur banyak): langsung ke 3 aksi.</summary>
    public static int[] UkuranOtakUntuk(ISumberFitur sumberFitur) => sumberFitur.JumlahFitur > 16
        ? new[] { sumberFitur.JumlahFitur, 3 }
        : new[] { sumberFitur.JumlahFitur, Config.JumlahNeuronTersembunyi, 3 };

    public void MulaiUlang()
    {
        ga = new AlgoritmaGenetika(seedDasar);
        Generasi = 1;
        Riwayat.Clear();
        SkorTerbaikSemua = 0;
        KromosomTerbaik = null;
        EvolusiSelesai = false;
        AlasanBerhenti = "";
        PutaranTonton = 0;
        File.WriteAllText(Config.FileLog, "generasi,skor_terbaik,skor_rata_rata\n");
        Populasi = BuatPopulasiAwal();
        MulaiGenerasi();
    }

    // ---------------- Inisialisasi populasi ----------------

    double[][] BuatPopulasiAwal()
    {
        var acak = new Random(seedDasar);
        var bobotAwal = MuatBobotAwal();
        var pop = new double[Config.UkuranPopulasi][];
        for (int i = 0; i < pop.Length; i++)
        {
            var k = new double[JumlahGen];
            for (int g = 0; g < k.Length; g++)
            {
                if (bobotAwal != null)
                    k[g] = bobotAwal[g] + (i == 0 ? 0 : ga.Gaussian() * Config.NoiseBobotAwal);
                else
                    k[g] = acak.NextDouble() * 2 - 1;
            }
            pop[i] = k;
        }
        return pop;
    }

    double[]? MuatBobotAwal()
    {
        if (!pakaiBobotAwal || !File.Exists(Config.FileBobotAwal))
        {
            SumberBobotAwal = "acak";
            return null;
        }
        var angka = File.ReadAllText(Config.FileBobotAwal)
            .Split(new[] { ',', ';', '\n', '\r', ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(s => double.Parse(s, CultureInfo.InvariantCulture))
            .ToArray();
        if (angka.Length != JumlahGen)
        {
            Console.WriteLine($"PERINGATAN: {Config.FileBobotAwal} berisi {angka.Length} angka, " +
                              $"padahal otak butuh {JumlahGen}. Populasi awal memakai bobot acak.");
            SumberBobotAwal = "acak (bobot_awal.csv tidak cocok)";
            return null;
        }
        SumberBobotAwal = "bobot_awal.csv (model ML)";
        return angka;
    }

    // ---------------- Satu generasi ----------------

    void MulaiGenerasi()
    {
        Dunia = new Dunia(seedDasar * 1000 + Generasi);
        Dinos = Populasi.Select(_ => new Dino()).ToArray();
        OtakDino = Populasi.Select(k => new Otak(UkuranOtak, k)).ToArray();
    }

    /// <summary>Satu langkah (tick) simulasi.</summary>
    public void Langkah()
    {
        // Setiap dino yang masih hidup "melihat" lalu memutuskan aksinya
        for (int i = 0; i < Dinos.Length; i++)
        {
            var d = Dinos[i];
            if (!d.Hidup) continue;
            SumberFitur.Hitung(Dunia, d, fitur);
            d.Terapkan(OtakDino[i].Putuskan(fitur));
            d.Perbarui();
        }

        Dunia.Perbarui();

        bool adaHidup = false;
        foreach (var d in Dinos)
        {
            if (!d.Hidup) continue;
            if (Dunia.MenabrakRintangan(d.Hitbox())) d.Hidup = false;
            else { d.Skor = Dunia.Skor; adaHidup = true; }
        }

        if (EvolusiSelesai)
        {
            // Mode tonton: dino terbaik bermain terus; kalau kalah, main lagi di dunia baru
            if (!adaHidup) MulaiTonton();
            return;
        }

        if (!adaHidup || Dunia.Skor >= Config.SkorTarget) AkhiriGenerasi();
    }

    void AkhiriGenerasi()
    {
        // Hitung fitness (skor)
        var fitness = Dinos.Select(d => d.Skor).ToArray();
        int iTerbaik = Array.IndexOf(fitness, fitness.Max());
        double terbaik = fitness[iTerbaik];
        double rata = fitness.Average();
        Riwayat.Add((terbaik, rata));
        File.AppendAllText(Config.FileLog,
            string.Format(CultureInfo.InvariantCulture, "{0},{1:F1},{2:F1}\n", Generasi, terbaik, rata));

        if (terbaik > SkorTerbaikSemua || KromosomTerbaik == null)
        {
            SkorTerbaikSemua = terbaik;
            KromosomTerbaik = (double[])Populasi[iTerbaik].Clone();
            File.WriteAllText(Config.FileDinoTerbaik,
                string.Join(",", KromosomTerbaik.Select(b => b.ToString("R", CultureInfo.InvariantCulture))));
        }

        // Kriteria berhenti terpenuhi?
        if (terbaik >= Config.SkorTarget) AlasanBerhenti = $"skor target {Config.SkorTarget:F0} tercapai";
        else if (Generasi >= Config.GenerasiMaks) AlasanBerhenti = $"generasi maksimum ({Config.GenerasiMaks}) tercapai";

        if (AlasanBerhenti != "")
        {
            EvolusiSelesai = true;
            MulaiTonton();
            return;
        }

        // Tidak: seleksi -> crossover -> mutasi + elitisme -> generasi baru
        Populasi = ga.GenerasiBerikut(Populasi, fitness);
        Generasi++;
        MulaiGenerasi();
    }

    void MulaiTonton()
    {
        PutaranTonton++;
        Dunia = new Dunia(seedDasar * 7919 + PutaranTonton);
        Dinos = new[] { new Dino() };
        OtakDino = new[] { new Otak(UkuranOtak, KromosomTerbaik!) };
    }
}
