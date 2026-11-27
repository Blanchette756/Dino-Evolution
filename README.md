# Evolusi Dino — Genetic Algorithm (C# + Raylib-cs)

Proyek akhir Sistem Cerdas, Kelompok 8. Ada 50 dino yang masing-masing punya "otak" sendiri (neural network kecil). Bobot otak itulah kromosomnya. Lewat Genetic Algorithm, dino belajar bermain sendiri dan makin jago dari generasi ke generasi.

## Cara menjalankan

Yang dibutuhkan: **.NET 8 SDK**, atau Visual Studio 2022 dengan workload ".NET desktop development".

**Lewat terminal**, di folder proyek:

```
dotnet run
```

Saat pertama kali dijalankan, paket `Raylib-cs` diunduh otomatis dari NuGet.

**Lewat Visual Studio:** buka `EvolusiDino.csproj`, lalu tekan F5.

### Kontrol

| Tombol | Fungsi |
|---|---|
| `1` / `2` / `3` / `4` | Kecepatan simulasi x1 / x5 / x20 / x100 |
| `Spasi` | Jeda / lanjut |
| `R` | Mulai ulang evolusi dari generasi 1 |
| `Esc` | Keluar |

Tips untuk demo: tekan `4` (x100) supaya generasi cepat berganti, lalu tekan `1` untuk menonton satu generasi dengan kecepatan normal.

### Mode tanpa jendela (untuk eksperimen dan laporan)

```
dotnet run -- --headless            # jalankan GA sampai selesai, cetak skor tiap generasi
dotnet run -- --headless --gen 150  # ganti generasi maksimum
dotnet run -- --seed 7              # ganti seed acak (hasil bisa diulang dengan seed yang sama)
```

## File yang dihasilkan (di folder tempat program dijalankan)

| File | Isi |
|---|---|
| `log_generasi.csv` | Skor terbaik dan rata-rata per generasi. Bisa dibuat grafik di Excel atau Python untuk laporan. |
| `dino_terbaik.csv` | Kromosom (bobot otak) dino terbaik |
| `bobot_awal.csv` | Bobot otak hasil training ML dari `archive.zip` (populasi awal GA diisi dari sini) |
| `dataset_fitur.csv` | 7 fitur hasil ekstraksi tiap gambar dataset beserta labelnya |
| `laporan_ml.txt` | Pembagian data, hasil evaluasi, confusion matrix, dan cross-validation model ML |
| `kurva_pelatihan.csv` | Loss dan macro-F1 per epoch (untuk grafik learning curve) |

Populasi awal diisi dari **`bobot_awal.csv`** ditambah sedikit variasi acak, sesuai kotak flowchart "Inisialisasi 50 dino dari model ML". Kalau file itu belum ada, program melatihnya dulu dari `archive.zip` (lihat bagian berikut).

> Catatan: dengan `dotnet run`, folder kerjanya adalah folder proyek. Dengan F5 di Visual Studio, folder kerjanya `bin/Debug/net8.0-windows` (`archive.zip` tetap ditemukan di folder proyek).
>
> Proyek memakai `net8.0-windows` karena `System.Drawing` dipakai untuk membaca gambar JPG dataset, jadi hanya jalan di Windows.

## Alur ML + GA (dataset `archive.zip`)

```
archive.zip (2926 gambar: ideal / jump / duck)
   │  ML/DatasetDino.cs    : tiap gambar diubah jadi 7 fitur (jarak, lebar, tinggi rintangan, ...)
   ▼                         artinya sama persis dengan AI/FiturSensor.cs di dalam game
dataset_fitur.csv
   │  ML/PembagianData.cs  : frame berurutan dijadikan satu kelompok, lalu dibagi
   ▼                         latih 70% / validasi 15% / uji 15% per kelas (stratified group split)
   │  ML/PelatihanOtak.cs  : supervised learning (meniru tombol pemain), otak 7-8-3,
   ▼                         class weight, augmentasi, Adam, early stopping pada data validasi
   │  ML/PipelineMl.cs     : evaluasi di data uji + baseline + 5-fold cross-validation
   ▼
bobot_awal.csv (91 bobot), laporan_ml.txt, kurva_pelatihan.csv
   │  Simulasi.cs          : dino ke-1 = model ML apa adanya, 49 dino lain = model ML + noise kecil
   ▼
Genetic Algorithm (seleksi turnamen -> crossover -> mutasi + elitisme) sampai skor 5000
```

Pelatihan berjalan otomatis (±12 detik) saat `bobot_awal.csv` belum ada. Perintah terkait:

```
dotnet run -- --latih                       # latih ulang dari archive.zip, lalu jalankan GA
dotnet run -- --latih --hanya-latih         # hanya latih + evaluasi, tanpa GA
dotnet run -- --latih --hanya-latih --tanpa-augmentasi   # untuk perbandingan (ablation)
dotnet run -- --tanpa-ml                    # GA murni dari bobot acak (untuk perbandingan)
```

Kenapa gambar tidak langsung dimasukkan ke CNN? Gambar dataset adalah hasil deteksi tepi dari game Chrome,
sedangkan game ini digambar sendiri dengan Raylib dan menampilkan 50 dino sekaligus. CNN yang dilatih pada
gambar Chrome tidak akan mengenali layar game ini, dan mode `--headless` tidak punya layar untuk ditangkap.
Dengan mengubah gambar menjadi fitur yang sama dengan sensor game, model dari dataset bisa langsung dipakai.

### Metodologi ML

| Langkah | Isi | Alasan |
|---|---|---|
| Pembagian data | Latih 70% / validasi 15% / uji 15%, per kelas | Proporsi kelas sama di setiap bagian |
| Kelompok frame | Frame berurutan (selisih nomor ≤ 3) tidak boleh terpisah | Mencegah *data leakage*: frame ke-40 di data latih dan frame ke-41 yang hampir sama di data uji |
| Ketidakseimbangan kelas | *Class weight* = akar dari N / (K × n_kelas) | Ideal 2604 vs duck 35. Tidak memakai undersampling karena data duck tinggal 25 dan data lain banyak terbuang |
| Augmentasi | Posisi rintangan ±6 px, ukuran ±2 px, acak tiap epoch (hanya data latih) | Menambah variasi, terutama untuk kelas duck yang sedikit |
| Early stopping | Berhenti kalau validation loss tidak membaik 60 epoch, pakai bobot terbaik | Mencegah *overfitting* |
| Evaluasi | Accuracy, precision, recall, F1, macro-F1, confusion matrix, baseline | Accuracy saja menipu: menebak "Diam" terus sudah 89% |
| Validasi silang | 5-fold, stratified, per kelompok frame | Data uji duck cuma 5 gambar; dengan CV, ke-35 gambar duck ikut dites |

### Pembagian data

| Kelas | Gambar | Kelompok | Latih | Validasi | Uji |
|---|---|---|---|---|---|
| Diam | 2604 | 147 | 1824 | 390 | 390 |
| Lompat | 287 | 62 | 201 | 43 | 43 |
| Menunduk | 35 | 14 | 25 | 5 | 5 |
| **Total** | **2926** | **223** | **2050** | **438** | **438** |

### Hasil (seed 42, lengkapnya di `laporan_ml.txt`)

| | Accuracy | Macro-F1 |
|---|---|---|
| Data latih | 97,6% | 0,877 |
| Data validasi | 96,1% | 0,883 |
| Data uji | 94,7% | 0,883 |
| Baseline (selalu Diam), data uji | 89,0% | 0,314 |
| 5-fold CV (rata-rata ± std) | 95,6% ± 2,3% | 0,789 ± 0,101 |

Confusion matrix data uji:

| asli \ tebakan | Diam | Lompat | Menunduk | Precision | Recall | F1 |
|---|---|---|---|---|---|---|
| **Diam** | 373 | 16 | 1 | 0,984 | 0,956 | 0,970 |
| **Lompat** | 6 | 37 | 0 | 0,698 | 0,860 | 0,771 |
| **Menunduk** | 0 | 0 | 5 | 0,833 | 1,000 | 0,909 |

Pemilihan *class weight* dan augmentasi (macro-F1 rata-rata 5-fold CV):

| Class weight | Tanpa augmentasi | Dengan augmentasi |
|---|---|---|
| Tanpa bobot | 0,772 | 0,787 (recall Menunduk hanya 0,55) |
| **Akar (dipakai)** | 0,787 | **0,789** |
| Pangkat 0,75 | 0,744 | 0,740 |
| Penuh | 0,716 | 0,712 |

Keterbatasan: kelas Menunduk hanya 35 gambar dari 14 kejadian, jadi angkanya masih berubah cukup banyak
antar-fold (recall 0,67 sampai 1,00). Pilihan *class weight* di atas ditentukan dari CV, sedangkan data uji
tidak dipakai untuk memilih apa pun.

`kurva_pelatihan.csv` berisi loss latih, loss validasi, dan macro-F1 validasi per epoch. File ini bisa
dibuat grafik *learning curve* untuk laporan.

### Perbandingan GA: bobot acak vs bobot dari ML

Generasi sampai skor target 5000 tercapai (populasi 50, `--headless`):

| Seed | GA murni (`--tanpa-ml`) | ML + GA | Skor terbaik generasi 1 (ML + GA) |
|---|---|---|---|
| 1 | 87 | 6 | 1499 |
| 2 | 64 | 5 | 2210 |
| 3 | 53 | 8 | 2227 |
| 4 | 30 | 3 | 1816 |
| 5 | 53 | 5 | 1838 |
| 42 | 57 | 5 | 1904 |

Model ML sudah bisa bermain sebelum GA bekerja (skor ±1500–2200 di generasi 1), tetapi belum sampai 5000.
Penyebabnya, dataset tidak berisi kecepatan game dan posisi dino, dan jarak di gambar Chrome tidak persis
sama dengan game ini. GA lalu menyetel ulang bobot tersebut, sehingga target tercapai dalam 3–8 generasi,
sekitar 10 kali lebih cepat dibanding GA dari bobot acak.

## Desain GA (sesuai slide)

| Komponen | Nilai | Tempat di kode |
|---|---|---|
| Kromosom | Bobot otak dino, bilangan real (91 gen untuk mode sensor) | `AI/Otak.cs` |
| Populasi | 50 dino | `Config.UkuranPopulasi` |
| Fitness | Skor yang dicapai sebelum menabrak | `Simulasi.AkhiriGenerasi` |
| Seleksi | Turnamen (k = 3) | `AI/AlgoritmaGenetika.cs` |
| Crossover | Uniform, peluang 0,9 | `AI/AlgoritmaGenetika.cs` |
| Mutasi | Noise Gaussian (σ = 0,3), peluang 10% per gen | `AI/AlgoritmaGenetika.cs` |
| Elitisme | 2 dino terbaik disalin apa adanya | `Config.JumlahElit` |
| Berhenti | Generasi ke-100 atau skor 5000 | `Config.GenerasiMaks`, `Config.SkorTarget` |

Dalam satu generasi, semua dino menghadapi **rintangan yang sama**, sehingga perbandingan fitness-nya adil. Setiap generasi memakai susunan rintangan baru, supaya dino tidak sekadar menghafal.

Hasil uji (mode tanpa jendela, populasi 50) ada di tabel perbandingan di atas: GA murni butuh 30 sampai 87 generasi, sedangkan ML + GA butuh 3 sampai 8 generasi.

## Struktur kode

```
Program.cs            jendela, kontrol keyboard, mode --headless
Config.cs             semua angka yang bisa diubah (populasi, peluang mutasi, fisika game, dll.)
Simulasi.cs           alur flowchart: inisialisasi -> main -> fitness -> berhenti? -> GA -> generasi baru
Tampilan.cs           gambar game, HUD, dan grafik fitness
Game/Dino.cs          fisika dino (lompat, menunduk, jatuh cepat)
Game/Dunia.cs         rintangan (kaktus, burung), kecepatan, skor
AI/Otak.cs            neural network: fitur -> aksi (diam / lompat / menunduk)
AI/FiturSensor.cs     "mata" versi sekarang: 7 angka dari keadaan game
AI/FiturCnn.cs        kerangka "mata" versi CNN (tidak dipakai; lihat alasan di bagian Alur ML + GA)
AI/AlgoritmaGenetika.cs  seleksi, crossover, mutasi, elitisme
ML/DatasetDino.cs     baca archive.zip, ubah gambar dataset menjadi 7 fitur
ML/PembagianData.cs   kelompok frame + pembagian latih/validasi/uji dan k-fold (stratified)
ML/PelatihanOtak.cs   latih otak (backpropagation, Adam, class weight, augmentasi, early stopping)
ML/Metrik.cs          confusion matrix, accuracy, precision, recall, F1, macro-F1
ML/PipelineMl.cs      seluruh tahap ML: latih, evaluasi, baseline, cross-validation, simpan laporan
```
