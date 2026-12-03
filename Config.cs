namespace EvolusiDino;

public static class Config
{
    public const int LebarLayar = 1000;
    public const int TinggiLayar = 600;
    public const int YTanahLayar = 300;
    public const int TinggiAreaGame = 360;

    public const float Gravitasi = 0.6f;
    public const float KecepatanLompat = 10f;
    public const float PengaliJatuhCepat = 3f;
    public const float KecepatanAwal = 6f;
    public const float KecepatanMaks = 13f;
    public const float Percepatan = 0.0012f;
    public const float KecepatanMunculBurung = 8.5f;
    public const float PengaliSkor = 0.08f;
    public const double SkorSiklusSiangMalam = 700.0;
    public const double DurasiSkorMalam = 300.0;
    public const float KecepatanTransisiMalam = 0.025f;

    public const int UkuranPopulasi = 50;
    public const int UkuranTurnamen = 3;
    public const double PeluangCrossover = 0.9;
    public const double PeluangMutasi = 0.10;
    public const double SkalaMutasi = 0.3;
    public const int JumlahElit = 2;
    public static int GenerasiMaks = 100;
    public const double SkorTarget = 5000;

    public const int JumlahNeuronTersembunyi = 8;
    public const double NoiseBobotAwal = 0.1;

    public const string FileDataset = "archive.zip";
    public const string FileFiturDataset = "dataset_fitur.csv";
    public const string FileLaporanMl = "laporan_ml.txt";
    public const string FileKurvaPelatihan = "kurva_pelatihan.csv";
    public const string FileBobotAwal = "bobot_awal.csv";
    public const string FileDinoTerbaik = "dino_terbaik.csv";
    public const string FileLog = "log_generasi.csv";
    public static readonly string FileLogo = Path.Combine("Asset", "LOGO.png");
}
