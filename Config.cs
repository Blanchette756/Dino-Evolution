namespace EvolusiDino;

/// <summary>
/// Semua angka penting proyek dikumpulkan di sini supaya mudah diubah saat eksperimen.
/// </summary>
public static class Config
{
    // ---------- Layar ----------
    public const int LebarLayar = 1000;
    public const int TinggiLayar = 600;
    public const int YTanahLayar = 300;     // posisi garis tanah di layar (piksel dari atas)
    public const int TinggiAreaGame = 360;  // di bawah ini area HUD dan grafik

    // ---------- Fisika game (per tick; 60 tick = 1 detik pada kecepatan simulasi x1) ----------
    public const float Gravitasi = 0.6f;
    public const float KecepatanLompat = 10f;
    public const float PengaliJatuhCepat = 3f;      // menekan "menunduk" saat di udara = jatuh lebih cepat
    public const float KecepatanAwal = 6f;
    public const float KecepatanMaks = 13f;
    public const float Percepatan = 0.0012f;        // kenaikan kecepatan game per tick
    public const float KecepatanMunculBurung = 8.5f;
    public const float PengaliSkor = 0.08f;

    // ---------- Genetic Algorithm ----------
    public const int UkuranPopulasi = 50;
    public const int UkuranTurnamen = 3;
    public const double PeluangCrossover = 0.9;
    public const double PeluangMutasi = 0.10;       // peluang tiap gen bermutasi
    public const double SkalaMutasi = 0.3;          // simpangan baku noise Gaussian saat mutasi
    public const int JumlahElit = 2;
    public static int GenerasiMaks = 100;           // bisa diganti lewat argumen --gen
    public const double SkorTarget = 5000;

    // ---------- Otak dino (neural network kecil) ----------
    public const int JumlahNeuronTersembunyi = 8;
    public const double NoiseBobotAwal = 0.1;       // variasi saat populasi diisi dari bobot_awal.csv

    // ---------- File ----------
    public const string FileDataset = "archive.zip";
    public const string FileFiturDataset = "dataset_fitur.csv";
    public const string FileLaporanMl = "laporan_ml.txt";
    public const string FileKurvaPelatihan = "kurva_pelatihan.csv";
    public const string FileBobotAwal = "bobot_awal.csv";
    public const string FileDinoTerbaik = "dino_terbaik.csv";
    public const string FileLog = "log_generasi.csv";
}
