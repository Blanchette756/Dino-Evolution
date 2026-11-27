namespace EvolusiDino.AI;

/// <summary>
/// Genetic Algorithm: seleksi turnamen, crossover uniform, mutasi Gaussian, elitisme.
/// Kromosom = array bobot otak dino (bilangan real).
/// </summary>
public class AlgoritmaGenetika
{
    readonly Random acak;

    public AlgoritmaGenetika(int seed) => acak = new Random(seed);

    /// <summary>Membentuk generasi baru dari populasi lama beserta nilai fitness-nya.</summary>
    public double[][] GenerasiBerikut(double[][] populasi, double[] fitness)
    {
        int n = populasi.Length;
        var urutan = Enumerable.Range(0, n).OrderByDescending(i => fitness[i]).ToArray();
        var baru = new List<double[]>(n);

        // Elitisme: individu terbaik disalin apa adanya (selalu diletakkan di indeks 0, 1, ...)
        for (int i = 0; i < Config.JumlahElit && i < n; i++)
            baru.Add((double[])populasi[urutan[i]].Clone());

        while (baru.Count < n)
        {
            var induk1 = Turnamen(populasi, fitness);
            var induk2 = Turnamen(populasi, fitness);
            var anak = acak.NextDouble() < Config.PeluangCrossover
                ? CrossoverUniform(induk1, induk2)
                : (double[])induk1.Clone();
            Mutasi(anak);
            baru.Add(anak);
        }
        return baru.ToArray();
    }

    /// <summary>Ambil k individu acak, kembalikan yang fitness-nya tertinggi.</summary>
    double[] Turnamen(double[][] populasi, double[] fitness)
    {
        int terbaik = acak.Next(populasi.Length);
        for (int i = 1; i < Config.UkuranTurnamen; i++)
        {
            int calon = acak.Next(populasi.Length);
            if (fitness[calon] > fitness[terbaik]) terbaik = calon;
        }
        return populasi[terbaik];
    }

    /// <summary>Tiap gen anak diambil dari induk 1 atau induk 2 dengan peluang 50:50.</summary>
    double[] CrossoverUniform(double[] a, double[] b)
    {
        var anak = new double[a.Length];
        for (int i = 0; i < a.Length; i++) anak[i] = acak.NextDouble() < 0.5 ? a[i] : b[i];
        return anak;
    }

    /// <summary>Tiap gen punya peluang kecil untuk ditambah noise Gaussian.</summary>
    void Mutasi(double[] kromosom)
    {
        for (int i = 0; i < kromosom.Length; i++)
            if (acak.NextDouble() < Config.PeluangMutasi)
                kromosom[i] += Gaussian() * Config.SkalaMutasi;
    }

    public double Gaussian()
    {
        // Box-Muller
        double u1 = 1.0 - acak.NextDouble();
        double u2 = acak.NextDouble();
        return Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2.0 * Math.PI * u2);
    }
}
