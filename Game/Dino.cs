namespace EvolusiDino.Game;

public enum Aksi { Diam = 0, Lompat = 1, Menunduk = 2 }

public class Dino
{
    public const float PosisiX = 80f;
    public const float LebarBerdiri = 44f, TinggiBerdiri = 46f;
    public const float LebarMenunduk = 58f, TinggiMenunduk = 26f;

    public float Y;           // ketinggian kaki dari tanah
    public float Vy;          // kecepatan vertikal (positif = naik)
    public bool Menunduk;
    public bool Hidup = true;
    public double Skor;       // fitness = skor yang dicapai sebelum game over
    public int Langkah;       // penghitung untuk animasi kaki

    bool jatuhCepat;

    public bool DiUdara => Y > 0f || Vy > 0f;

    public void Terapkan(Aksi aksi)
    {
        jatuhCepat = false;
        Menunduk = false;
        switch (aksi)
        {
            case Aksi.Lompat:
                if (!DiUdara) Vy = Config.KecepatanLompat;
                break;
            case Aksi.Menunduk:
                if (DiUdara) jatuhCepat = true;
                else Menunduk = true;
                break;
        }
    }

    public void Perbarui()
    {
        Langkah++;
        if (!DiUdara) return;
        Y += Vy;
        Vy -= Config.Gravitasi * (jatuhCepat ? Config.PengaliJatuhCepat : 1f);
        if (Y <= 0f) { Y = 0f; Vy = 0f; }
    }

    public Kotak Hitbox() => Menunduk
        ? new Kotak(PosisiX + 4, 0, LebarMenunduk - 8, TinggiMenunduk - 4)
        : new Kotak(PosisiX + 8, Y, LebarBerdiri - 14, TinggiBerdiri - 4);
}
