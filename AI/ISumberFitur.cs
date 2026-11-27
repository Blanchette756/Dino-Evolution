using EvolusiDino.Game;

namespace EvolusiDino.AI;

/// <summary>
/// "Mata" dino: mengubah keadaan game menjadi angka-angka (fitur) untuk otak.
/// Sekarang dipakai FiturSensor. Nanti bisa diganti FiturCnn (model dari Python via ONNX)
/// tanpa mengubah GA maupun game.
/// </summary>
public interface ISumberFitur
{
    string Nama { get; }
    int JumlahFitur { get; }
    void Hitung(Dunia dunia, Dino dino, float[] hasil);
}
