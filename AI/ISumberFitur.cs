using EvolusiDino.Game;

namespace EvolusiDino.AI;

public interface ISumberFitur
{
    string Nama { get; }
    int JumlahFitur { get; }
    void Hitung(Dunia dunia, Dino dino, float[] hasil);
}
