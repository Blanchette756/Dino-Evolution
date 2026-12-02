namespace EvolusiDino.Game;

public class Dunia
{
    readonly Random acak;
    readonly Random acakLangit;
    float sisaJarak = 300f;

    public readonly List<Rintangan> Rintangan = new();
    public readonly List<(float X, float Y)> Awan = new();
    public readonly List<(float X, float Y, int Ukuran)> Bintang = new();
    public float Kecepatan = Config.KecepatanAwal;
    public double Skor;
    public double JarakTempuh;
    public long Tick;
    public float FaktorMalam { get; private set; }
    public float PosisiBulanX { get; private set; } = Config.LebarLayar - 140f;

    public bool SedangMalam
    {
        get
        {
            if (Skor < Config.SkorSiklusSiangMalam) return false;
            double fase = (Skor - Config.SkorSiklusSiangMalam) % (Config.SkorSiklusSiangMalam + Config.DurasiSkorMalam);
            return fase < Config.DurasiSkorMalam;
        }
    }

    public Dunia(int seed)
    {
        acak = new Random(seed);
        acakLangit = new Random(seed ^ 0x5eed);
        for (int i = 0; i < 4; i++)
            Awan.Add((acakLangit.Next(0, Config.LebarLayar), acakLangit.Next(40, 170)));
        for (int i = 0; i < 18; i++)
            Bintang.Add((acakLangit.Next(0, Config.LebarLayar), acakLangit.Next(28, 190), i % 3 == 0 ? 3 : 2));
    }

    public void Perbarui()
    {
        Tick++;
        Kecepatan = Math.Min(Config.KecepatanMaks, Config.KecepatanAwal + Tick * Config.Percepatan);
        Skor += Kecepatan * Config.PengaliSkor;
        JarakTempuh += Kecepatan;

        foreach (var r in Rintangan) { r.X -= Kecepatan; r.Usia++; }
        Rintangan.RemoveAll(r => r.Kanan < -20);

        sisaJarak -= Kecepatan;
        if (sisaJarak <= 0) Munculkan();

        PerbaruiLangit();
    }

    void PerbaruiLangit()
    {
        float targetMalam = SedangMalam ? 1f : 0f;
        if (FaktorMalam < targetMalam)
            FaktorMalam = Math.Min(1f, FaktorMalam + Config.KecepatanTransisiMalam);
        else if (FaktorMalam > targetMalam)
            FaktorMalam = Math.Max(0f, FaktorMalam - Config.KecepatanTransisiMalam);

        for (int i = 0; i < Awan.Count; i++)
        {
            var a = Awan[i];
            a.X -= Kecepatan * 0.15f;
            if (a.X < -90) a = (Config.LebarLayar + acakLangit.Next(0, 200), acakLangit.Next(40, 170));
            Awan[i] = a;
        }

        for (int i = 0; i < Bintang.Count; i++)
        {
            var b = Bintang[i];
            b.X -= Kecepatan * 0.04f;
            if (b.X < -10) b = (Config.LebarLayar + acakLangit.Next(0, 120), acakLangit.Next(28, 190), b.Ukuran);
            Bintang[i] = b;
        }

        if (FaktorMalam > 0.01f)
        {
            PosisiBulanX -= Kecepatan * 0.02f;
            if (PosisiBulanX < -40) PosisiBulanX = Config.LebarLayar + 40;
        }
    }

    void Munculkan()
    {
        var r = new Rintangan { X = Config.LebarLayar + 10 };
        double p = acak.NextDouble();

        if (Kecepatan >= Config.KecepatanMunculBurung && p < 0.3)
        {
            float[] ketinggian = { 12f, 34f, 56f };
            r.Jenis = JenisRintangan.Burung;
            r.Lebar = 42; r.Tinggi = 26;
            r.Bawah = ketinggian[acak.Next(ketinggian.Length)];
        }
        else if (p < 0.65)
        {
            r.Jenis = JenisRintangan.KaktusKecil;
            r.Jumlah = acak.Next(1, 4);
            r.Lebar = 16 * r.Jumlah + 2 * (r.Jumlah - 1);
            r.Tinggi = 34;
        }
        else
        {
            r.Jenis = JenisRintangan.KaktusBesar;
            r.Jumlah = acak.Next(1, Kecepatan < 8f ? 2 : 4);
            r.Lebar = 24 * r.Jumlah + 2 * (r.Jumlah - 1);
            r.Tinggi = 48;
        }

        Rintangan.Add(r);

        float celah = (Kecepatan * 34f + 80f) * (1f + (float)acak.NextDouble() * 0.8f);
        sisaJarak = celah + r.Lebar;
    }

    public bool MenabrakRintangan(Kotak dino)
    {
        foreach (var r in Rintangan)
            if (r.Hitbox().Bertabrakan(dino)) return true;
        return false;
    }
}
