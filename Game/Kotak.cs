namespace EvolusiDino.Game;

/// <summary>
/// Kotak tabrakan (hitbox). Koordinat dunia: X ke kanan, "Bawah" diukur dari tanah ke atas.
/// </summary>
public readonly record struct Kotak(float Kiri, float Bawah, float Lebar, float Tinggi)
{
    public bool Bertabrakan(Kotak lain, float toleransi = 2f) =>
        Kiri + toleransi < lain.Kiri + lain.Lebar &&
        lain.Kiri + toleransi < Kiri + Lebar &&
        Bawah + toleransi < lain.Bawah + lain.Tinggi &&
        lain.Bawah + toleransi < Bawah + Tinggi;
}
