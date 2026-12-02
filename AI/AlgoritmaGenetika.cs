namespace EvolusiDino.AI;

public class AlgoritmaGenetika
{
    readonly Random acak;

    public AlgoritmaGenetika(int seed) => acak = new Random(seed);

    public double[][] GenerasiBerikut(double[][] populasi, double[] fitness)
    {
        int jumlah = populasi.Length;
        var urutan = UrutkanIndeksTerbaik(fitness);
        var wadahBaru = new List<double[]>(jumlah);

        AmbilElit(populasi, urutan, wadahBaru);
        RacikAnak(populasi, fitness, jumlah, wadahBaru);

        return wadahBaru.ToArray();
    }

    int[] UrutkanIndeksTerbaik(double[] fitness) =>
        Enumerable.Range(0, fitness.Length).OrderByDescending(i => fitness[i]).ToArray();

    void AmbilElit(double[][] populasi, int[] urutan, List<double[]> wadahBaru)
    {
        for (int i = 0; i < Config.JumlahElit && i < populasi.Length; i++)
            wadahBaru.Add((double[])populasi[urutan[i]].Clone());
    }

    void RacikAnak(double[][] populasi, double[] fitness, int targetJumlah, List<double[]> wadahBaru)
    {
        while (wadahBaru.Count < targetJumlah)
        {
            var induk1 = SeleksiTurnamen(populasi, fitness);
            var induk2 = SeleksiTurnamen(populasi, fitness);
            var anak = acak.NextDouble() < Config.PeluangCrossover
                ? CrossoverUniform(induk1, induk2)
                : (double[])induk1.Clone();

            Mutasi(anak);
            wadahBaru.Add(anak);
        }
    }

    double[] SeleksiTurnamen(double[][] populasi, double[] fitness)
    {
        int terbaik = acak.Next(populasi.Length);
        for (int i = 1; i < Config.UkuranTurnamen; i++)
        {
            int calon = acak.Next(populasi.Length);
            if (fitness[calon] > fitness[terbaik])
                terbaik = calon;
        }
        return populasi[terbaik];
    }

    double[] CrossoverUniform(double[] a, double[] b)
    {
        var anak = new double[a.Length];
        for (int i = 0; i < a.Length; i++)
            anak[i] = acak.NextDouble() < 0.5 ? a[i] : b[i];
        return anak;
    }

    void Mutasi(double[] kromosom)
    {
        for (int i = 0; i < kromosom.Length; i++)
        {
            if (acak.NextDouble() < Config.PeluangMutasi)
                kromosom[i] += Gaussian() * Config.SkalaMutasi;
        }
    }

    public double Gaussian()
    {
        double u1 = 1.0 - acak.NextDouble();
        double u2 = acak.NextDouble();
        return Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2.0 * Math.PI * u2);
    }
}
