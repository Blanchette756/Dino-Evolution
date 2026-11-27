namespace EvolusiDino.Game;

public enum JenisRintangan { KaktusKecil, KaktusBesar, Burung }

public class Rintangan
{
    public JenisRintangan Jenis;
    public float X;          // sisi kiri
    public float Bawah;      // jarak sisi bawah dari tanah (0 = menempel tanah)
    public float Lebar;
    public float Tinggi;
    public int Jumlah = 1;   // jumlah kaktus dalam satu kelompok
    public int Usia;         // untuk animasi sayap burung

    public float Kanan => X + Lebar;

    public Kotak Hitbox() => Jenis == JenisRintangan.Burung
        ? new Kotak(X + 4, Bawah + 2, Lebar - 8, Tinggi - 6)
        : new Kotak(X + 1, 0, Lebar - 2, Tinggi);
}
