using EvolusiDino.Game;

namespace EvolusiDino.AI;

public class FiturSensor : ISumberFitur
{
    public string Nama => "Sensor game";
    public int JumlahFitur => 7;

    public void Hitung(Dunia dunia, Dino dino, float[] f)
    {
        Rintangan? r1 = null, r2 = null;
        foreach (var r in dunia.Rintangan)
        {
            if (r.Kanan <= Dino.PosisiX + 8) continue;
            if (r1 == null) r1 = r;
            else { r2 = r; break; }
        }

        float depan = Dino.PosisiX + Dino.LebarBerdiri;

        f[0] = r1 == null ? 1f : Math.Clamp((r1.X - depan) / 500f, 0f, 1f);
        f[1] = r1 == null ? 0f : r1.Lebar / 80f;
        f[2] = r1 == null ? 0f : r1.Tinggi / 60f;
        f[3] = r1 == null ? 0f : r1.Bawah / 70f;
        f[4] = (dunia.Kecepatan - Config.KecepatanAwal) /
               (Config.KecepatanMaks - Config.KecepatanAwal);
        f[5] = dino.Y / 90f;
        f[6] = r2 == null ? 1f : Math.Clamp((r2.X - depan) / 800f, 0f, 1f);
    }
}
