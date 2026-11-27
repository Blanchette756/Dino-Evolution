using System.Text;
using EvolusiDino.Game;

namespace EvolusiDino.ML;

/// <summary>Confusion matrix beserta accuracy, precision, recall, F1 per kelas, dan macro-F1.</summary>
public class Metrik
{
    public const int JumlahKelas = 3;
    public readonly int[,] Konfusi = new int[JumlahKelas, JumlahKelas]; // baris = label asli, kolom = tebakan

    public void Tambah(Aksi asli, Aksi tebakan) => Konfusi[(int)asli, (int)tebakan]++;

    public void Gabung(Metrik lain)
    {
        for (int i = 0; i < JumlahKelas; i++)
            for (int j = 0; j < JumlahKelas; j++) Konfusi[i, j] += lain.Konfusi[i, j];
    }

    public int Total { get { int t = 0; foreach (var v in Konfusi) t += v; return t; } }
    int Baris(int i) { int t = 0; for (int j = 0; j < JumlahKelas; j++) t += Konfusi[i, j]; return t; }
    int Kolom(int j) { int t = 0; for (int i = 0; i < JumlahKelas; i++) t += Konfusi[i, j]; return t; }

    public double Akurasi
    {
        get { int b = 0; for (int i = 0; i < JumlahKelas; i++) b += Konfusi[i, i]; return Total == 0 ? 0 : (double)b / Total; }
    }
    public double Precision(int c) => Kolom(c) == 0 ? 0 : (double)Konfusi[c, c] / Kolom(c);
    public double Recall(int c) => Baris(c) == 0 ? 0 : (double)Konfusi[c, c] / Baris(c);
    public double F1(int c)
    {
        double p = Precision(c), r = Recall(c);
        return p + r == 0 ? 0 : 2 * p * r / (p + r);
    }
    public double MacroF1 => Enumerable.Range(0, JumlahKelas).Average(F1);

    public string Tabel(string judul)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"{judul}  (n = {Total})");
        sb.AppendLine($"  Accuracy {Akurasi:P1} | Macro-F1 {MacroF1:F3}");
        sb.AppendLine($"  {"asli \\ tebakan",-15}{"Diam",7}{"Lompat",8}{"Menunduk",10}   {"Precision",9} {"Recall",7} {"F1",6}");
        for (int i = 0; i < JumlahKelas; i++)
            sb.AppendLine($"  {(Aksi)i,-15}{Konfusi[i, 0],7}{Konfusi[i, 1],8}{Konfusi[i, 2],10}   " +
                          $"{Precision(i),9:F3} {Recall(i),7:F3} {F1(i),6:F3}");
        return sb.ToString();
    }
}
