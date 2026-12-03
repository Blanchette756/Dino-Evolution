# Evolusi Dino: Genetic Algorithm (C# + Raylib-cs)

Proyek akhir Sistem Cerdas, Kelompok 8. Ada 50 dino yang masing-masing punya neural network kecil (`7-8-3`, 91 bobot) sebagai kromosom. Lewat Genetic Algorithm, dino belajar bermain sendiri dari generasi ke generasi.

## Cara Menjalankan

Prasyarat: **.NET 8 SDK** (khusus Windows karena memakai `net8.0-windows` dan `System.Drawing`), atau Visual Studio 2022 dengan workload ".NET desktop development".

- **Terminal:** jalankan `dotnet run` di folder proyek (`Raylib-cs` otomatis diunduh saat pertama kali).
- **Visual Studio:** buka `EvolusiDino.csproj`, lalu tekan `F5`.

### Kontrol

| Tombol | Fungsi |
|---|---|
| `1` / `2` / `3` / `4` | Kecepatan simulasi x1 / x5 / x20 / x100 |
| `Spasi` | Jeda / lanjut |
| `R` | Mulai ulang evolusi dari generasi 1 |
| `Esc` | Keluar |

### Opsi CLI

```bash
dotnet run -- --headless            # mode tanpa jendela, cetak skor tiap generasi
dotnet run -- --headless --gen 150  # ganti generasi maksimum
dotnet run -- --seed 7              # ganti seed acak
dotnet run -- --latih               # latih ulang bobot awal dari archive.zip, lalu jalankan GA
dotnet run -- --latih --hanya-latih # hanya latih dan evaluasi ML tanpa GA
dotnet run -- --tanpa-ml            # GA murni dari bobot acak
```

## Alur ML + GA

Jika `bobot_awal.csv` belum ada, program melatih model ML terlebih dahulu (±12 detik) dari `archive.zip` (2.926 gambar: `ideal`, `jump`, `duck`). Tiap gambar diekstrak menjadi 7 fitur sensor yang sama persis dengan `AI/FiturSensor.cs`, lalu dilatih dengan stratified group split (70% latih, 15% validasi, 15% uji), class weight, augmentasi, Adam, dan early stopping.

Di awal simulasi (`Simulasi.cs`), dino ke-1 memakai bobot ML apa adanya dan 49 dino lainnya memakai bobot ML ditambah noise kecil, lalu dioptimasi dengan Genetic Algorithm hingga mencapai skor target.

- **Hasil ML (seed 42, detail di `laporan_ml.txt`):** accuracy data uji **94,7%** (macro-F1 **0,883**); 5-fold CV macro-F1 **0,789 ± 0,101**.
- **Perbandingan GA (populasi 50, target skor 5000):** **ML + GA** mencapai target dalam **3–8 generasi**, sekitar 10x lebih cepat dibanding **GA murni** (**30–87 generasi**).

## Desain GA

| Komponen | Nilai | Tempat di kode |
|---|---|---|
| Kromosom | 91 bobot otak (bilangan real) | `AI/Otak.cs` |
| Populasi | 50 dino | `Config.UkuranPopulasi` |
| Fitness | Skor yang dicapai sebelum menabrak | `Simulasi.SaringDanLanjutkan` |
| Seleksi | Turnamen (k = 3) | `AI/AlgoritmaGenetika.cs` |
| Crossover | Uniform, peluang 0,9 | `AI/AlgoritmaGenetika.cs` |
| Mutasi | Noise Gaussian (σ = 0,3), peluang 10% per gen | `AI/AlgoritmaGenetika.cs` |
| Elitisme | 2 dino terbaik disalin apa adanya | `Config.JumlahElit` |
| Berhenti | Generasi ke-100 atau skor 5000 | `Config.GenerasiMaks`, `Config.SkorTarget` |

Dalam satu generasi, semua dino menghadapi rintangan yang sama agar perbandingan fitness adil, lalu susunan rintangan diacak ulang pada generasi berikutnya.

## File Output

| File | Isi |
|---|---|
| `log_generasi.csv` | Skor terbaik dan rata-rata per generasi |
| `dino_terbaik.csv` | Kromosom (bobot otak) dino terbaik |
| `bobot_awal.csv` | Bobot otak hasil training ML dari `archive.zip` |
| `dataset_fitur.csv` | 7 fitur hasil ekstraksi tiap gambar dataset beserta labelnya |
| `laporan_ml.txt` | Pembagian data, evaluasi, confusion matrix, dan hasil 5-fold CV |
| `kurva_pelatihan.csv` | Loss dan macro-F1 per epoch |

## Struktur Kode

```text
Program.cs                entry point, kontrol keyboard, mode --headless
Config.cs                 konstanta simulasi, GA, fisika game, dan path file
Simulasi.cs               siklus generasi, evaluasi fitness, dan pemanggilan GA
Tampilan.cs               rendering game, HUD, dan grafik fitness
Game/                     fisika dino (Dino.cs), rintangan & skor (Dunia.cs)
AI/                       neural network (Otak.cs), sensor (FiturSensor.cs), GA (AlgoritmaGenetika.cs)
ML/                       ekstraksi fitur, split data, training, metrik, dan pipeline ML
```
