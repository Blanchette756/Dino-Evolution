namespace EvolusiDino.Game;

/// <summary>
/// Dunia game: rintangan, kecepatan, dan skor. Semua dino dalam satu generasi berbagi
/// dunia yang sama, jadi rintangannya identik untuk semua (perbandingan fitness adil).
/// </summary>
public class Dunia
{
    readonly Random acak;
    readonly Random acakAwan;
    float sisaJarak = 300f;   // jarak yang harus ditempuh sebelum rintangan berikutnya muncul

    public readonly List<Rintangan> Rintangan = new();
    public readonly List<(float X, float Y)> Awan = new();
    public float Kecepatan = Config.KecepatanAwal;
    public double Skor;
    public double JarakTempuh;
    public long Tick;

    public Dunia(int seed)
    {
        acak = new Random(seed);
        acakAwan = new Random(seed ^ 0x5eed);
        for (int i = 0; i < 4; i++)
            Awan.Add((acakAwan.Next(0, Config.LebarLayar), acakAwan.Next(40, 170)));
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

        for (int i = 0; i < Awan.Count; i++)
        {
            var a = Awan[i];
            a.X -= Kecepatan * 0.15f;
            if (a.X < -90) a = (Config.LebarLayar + acakAwan.Next(0, 200), acakAwan.Next(40, 170));
            Awan[i] = a;
        }
    }

    void Munculkan()
    {
        var r = new Rintangan { X = Config.LebarLayar + 10 };
        double p = acak.NextDouble();

        if (Kecepatan >= Config.KecepatanMunculBurung && p < 0.3)
        {
            // Burung di tiga ketinggian: rendah (harus lompat), tengah (harus menunduk), tinggi (lewati saja)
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

        // Celah minimum dibuat cukup lebar supaya selalu bisa dilewati pada kecepatan saat ini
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
