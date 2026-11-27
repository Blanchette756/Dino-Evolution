using EvolusiDino.Game;

namespace EvolusiDino.AI;

/// <summary>
/// Otak dino: neural network kecil. Bobotnya = kromosom yang dievolusikan oleh GA.
///
/// Urutan bobot di dalam kromosom (per lapisan, per neuron keluaran):
///   [bias, w_0, w_1, ..., w_(masukan-1)]
/// Lapisan tersembunyi memakai tanh, lapisan keluaran linear.
/// Keluaran ada 3 neuron: Diam, Lompat, Menunduk. Aksi = neuron dengan nilai terbesar.
///
/// Mode sensor   : ukuran {7, 8, 3}  -> 91 bobot
/// Mode CNN nanti: ukuran {64, 3}    -> 195 bobot (hanya lapisan terakhir CNN yang dievolusikan)
/// </summary>
public class Otak
{
    public readonly int[] Ukuran;
    public readonly double[] Bobot;
    readonly double[][] buffer;

    public Otak(int[] ukuran, double[] bobot)
    {
        if (bobot.Length != HitungJumlahBobot(ukuran))
            throw new ArgumentException($"Butuh {HitungJumlahBobot(ukuran)} bobot, didapat {bobot.Length}.");
        Ukuran = ukuran;
        Bobot = bobot;
        buffer = ukuran.Select(n => new double[n]).ToArray();
    }

    public static int HitungJumlahBobot(int[] ukuran)
    {
        int n = 0;
        for (int i = 0; i < ukuran.Length - 1; i++) n += (ukuran[i] + 1) * ukuran[i + 1];
        return n;
    }

    public Aksi Putuskan(float[] fitur)
    {
        for (int i = 0; i < Ukuran[0]; i++) buffer[0][i] = fitur[i];

        int idx = 0;
        for (int l = 0; l < Ukuran.Length - 1; l++)
        {
            var masuk = buffer[l];
            var keluar = buffer[l + 1];
            bool lapisanTerakhir = l == Ukuran.Length - 2;
            for (int j = 0; j < Ukuran[l + 1]; j++)
            {
                double jumlah = Bobot[idx++]; // bias
                for (int i = 0; i < Ukuran[l]; i++) jumlah += Bobot[idx++] * masuk[i];
                keluar[j] = lapisanTerakhir ? jumlah : Math.Tanh(jumlah);
            }
        }

        var hasil = buffer[^1];
        int terbaik = 0;
        for (int j = 1; j < hasil.Length; j++) if (hasil[j] > hasil[terbaik]) terbaik = j;
        return (Aksi)terbaik;
    }
}
