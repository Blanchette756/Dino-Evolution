using System.Globalization;
using EvolusiDino.AI;
using EvolusiDino.Game;

namespace EvolusiDino;

public class Simulasi
{
    public readonly ISumberFitur SumberFitur;
    public readonly int[] UkuranOtak;
    public int JumlahGen => Otak.HitungJumlahBobot(UkuranOtak);

    readonly int seedDasar;
    readonly bool pakaiBobotAwal;
    readonly float[] fitur;
    AlgoritmaGenetika ga;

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

    public static int[] UkuranOtakUntuk(ISumberFitur sumberFitur) => sumberFitur.JumlahFitur > 16
        ? new[] { sumberFitur.JumlahFitur, 3 }
        : new[] { sumberFitur.JumlahFitur, Config.JumlahNeuronTersembunyi, 3 };

    public void MulaiUlang()
    {
        SiapkanLingkungan();
        Populasi = SiapkanPopulasiAwal();
        MulaiGenerasi();
    }

    void SiapkanLingkungan()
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
    }

    double[][] SiapkanPopulasiAwal()
    {
        var acak = new Random(seedDasar);
        var bobotAwal = MuatBobotAwal();
        var populasi = new double[Config.UkuranPopulasi][];

        for (int i = 0; i < populasi.Length; i++)
        {
            var kromosom = new double[JumlahGen];
            for (int g = 0; g < kromosom.Length; g++)
            {
                if (bobotAwal != null)
                    kromosom[g] = bobotAwal[g] + (i == 0 ? 0 : ga.Gaussian() * Config.NoiseBobotAwal);
                else
                    kromosom[g] = acak.NextDouble() * 2 - 1;
            }
            populasi[i] = kromosom;
        }

        return populasi;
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

    void MulaiGenerasi()
    {
        Dunia = new Dunia(seedDasar * 1000 + Generasi);
        Dinos = Populasi.Select(_ => new Dino()).ToArray();
        OtakDino = Populasi.Select(k => new Otak(UkuranOtak, k)).ToArray();
    }

    public void Langkah()
    {
        JalankanDino();
        Dunia.Perbarui();
        bool adaHidup = EvaluasiTabrakan();

        if (EvolusiSelesai)
        {
            if (!adaHidup)
                MulaiModeTonton();
            return;
        }

        if (!adaHidup || Dunia.Skor >= Config.SkorTarget)
            SaringDanLanjutkan();
    }

    void JalankanDino()
    {
        for (int i = 0; i < Dinos.Length; i++)
        {
            var dino = Dinos[i];
            if (!dino.Hidup) continue;

            SumberFitur.Hitung(Dunia, dino, fitur);
            Aksi aksi = OtakDino[i].Putuskan(fitur);
            dino.Terapkan(aksi);
            dino.Perbarui();
        }
    }

    bool EvaluasiTabrakan()
    {
        bool adaHidup = false;
        foreach (var dino in Dinos)
        {
            if (!dino.Hidup) continue;

            if (Dunia.MenabrakRintangan(dino.Hitbox()))
                dino.Hidup = false;
            else
            {
                dino.Skor = Dunia.Skor;
                adaHidup = true;
            }
        }
        return adaHidup;
    }

    void SaringDanLanjutkan()
    {
        var fitness = Dinos.Select(d => d.Skor).ToArray();
        int indeksTerbaik = Array.IndexOf(fitness, fitness.Max());
        double terbaik = fitness[indeksTerbaik];
        double rataRata = fitness.Average();

        CatatHasilGenerasi(indeksTerbaik, terbaik, rataRata);

        if (terbaik >= Config.SkorTarget)
            AlasanBerhenti = $"skor target {Config.SkorTarget:F0} tercapai";
        else if (Generasi >= Config.GenerasiMaks)
            AlasanBerhenti = $"generasi maksimum ({Config.GenerasiMaks}) tercapai";

        if (AlasanBerhenti != "")
        {
            EvolusiSelesai = true;
            MulaiModeTonton();
            return;
        }

        Populasi = ga.GenerasiBerikut(Populasi, fitness);
        Generasi++;
        MulaiGenerasi();
    }

    void CatatHasilGenerasi(int indeksTerbaik, double terbaik, double rataRata)
    {
        Riwayat.Add((terbaik, rataRata));
        File.AppendAllText(
            Config.FileLog,
            string.Format(CultureInfo.InvariantCulture, "{0},{1:F1},{2:F1}\n", Generasi, terbaik, rataRata)
        );

        if (terbaik > SkorTerbaikSemua || KromosomTerbaik == null)
        {
            SkorTerbaikSemua = terbaik;
            KromosomTerbaik = (double[])Populasi[indeksTerbaik].Clone();
            File.WriteAllText(
                Config.FileDinoTerbaik,
                string.Join(",", KromosomTerbaik.Select(b => b.ToString("R", CultureInfo.InvariantCulture)))
            );
        }
    }

    void MulaiModeTonton()
    {
        PutaranTonton++;
        Dunia = new Dunia(seedDasar * 7919 + PutaranTonton);
        Dinos = new[] { new Dino() };
        OtakDino = new[] { new Otak(UkuranOtak, KromosomTerbaik!) };
    }
}
