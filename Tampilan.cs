using EvolusiDino.Game;
using Raylib_cs;

namespace EvolusiDino;

public static class Tampilan
{
    static readonly Color LatarSiang = Warna(247, 247, 247);
    static readonly Color LatarMalam = Warna(32, 33, 36);
    static readonly Color TintaSiang = Warna(83, 83, 83);
    static readonly Color TintaMalam = Warna(224, 224, 224);
    static readonly Color BayanganSiang = Warna(83, 83, 83, 55);
    static readonly Color BayanganMalam = Warna(224, 224, 224, 65);
    static readonly Color AwanSiang = Warna(218, 218, 218);
    static readonly Color AwanMalam = Warna(64, 66, 72);
    static readonly Color Oranye = Warna(242, 140, 60);
    static readonly Color LatarHud = Warna(236, 236, 236);
    static readonly Color TeksHud = Warna(60, 60, 60);
    static readonly Color AbuGaris = Warna(150, 150, 150);

    static Color Warna(int r, int g, int b, int a = 255) => new((byte)r, (byte)g, (byte)b, (byte)a);

    static Color CampurWarna(Color a, Color b, float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return new Color(
            (byte)(a.R + (b.R - a.R) * t),
            (byte)(a.G + (b.G - a.G) * t),
            (byte)(a.B + (b.B - a.B) * t),
            (byte)(a.A + (b.A - a.A) * t)
        );
    }

    static readonly string[] BadanBerdiri =
    {
        "..............#######.",
        ".............#########",
        ".............##o######",
        ".............#########",
        ".............#########",
        ".............#####....",
        ".............#######..",
        "....#.#.#....#####....",
        "...###############....",
        "..################....",
        ".#################.##.",
        "##################..#.",
        "##################....",
        ".#################....",
        "..###############.....",
        "...#############......",
        "....###########.......",
        ".....##########.......",
    };
    static readonly string[][] KakiBerdiri =
    {
        new[] { ".....###....###", ".....##......##", ".....##......##", ".....##......##", ".....###.....###" },
        new[] { ".....###....###", ".....##......##", ".....###.....##", ".............##", ".............###" },
        new[] { ".....###....###", ".....##......##", ".....##......###", ".....##", ".....###" },
    };
    static readonly string[] BadanMenunduk =
    {
        "......................######.",
        "...#.#.#.............########",
        "..##########........##o######",
        ".#############......#########",
        "##################.##########",
        "#############################",
        ".##########################..",
        "..#######################....",
        "...######################....",
    };
    static readonly string[][] KakiMenunduk =
    {
        new[] { ".....###.........###", ".....##...........##", ".....##...........##", ".....###..........###" },
        new[] { ".....###.........###", ".....##...........##", "..................##", "..................###" },
    };

    static readonly string[] BulanSabit =
    {
        "....#####...",
        "..#######...",
        ".######.....",
        "######......",
        "#####.......",
        "#####.......",
        "#####.......",
        "######......",
        ".######.....",
        "..#######...",
        "....#####...",
    };

    const int Skala = 2;

    static void GambarGrid(string[] baris, int x, int y, Color warna, Color warnaMata)
    {
        for (int r = 0; r < baris.Length; r++)
            for (int c = 0; c < baris[r].Length; c++)
            {
                char ch = baris[r][c];
                if (ch == '#') Raylib.DrawRectangle(x + c * Skala, y + r * Skala, Skala, Skala, warna);
                else if (ch == 'o') Raylib.DrawRectangle(x + c * Skala, y + r * Skala, Skala, Skala, warnaMata);
            }
    }

    static void GambarDino(Dino d, Color warna, Color latar)
    {
        int x = (int)Dino.PosisiX;
        int bawah = Config.YTanahLayar - (int)d.Y;
        var mata = warna.A < 255 ? Warna(latar.R, latar.G, latar.B, warna.A) : latar;
        if (d.Menunduk)
        {
            int atas = bawah - (int)Dino.TinggiMenunduk;
            GambarGrid(BadanMenunduk, x, atas, warna, mata);
            GambarGrid(KakiMenunduk[(d.Langkah / 6) % 2], x, atas + BadanMenunduk.Length * Skala, warna, mata);
        }
        else
        {
            int atas = bawah - (int)Dino.TinggiBerdiri;
            GambarGrid(BadanBerdiri, x, atas, warna, mata);
            int frame = d.DiUdara ? 0 : 1 + (d.Langkah / 6) % 2;
            GambarGrid(KakiBerdiri[frame], x, atas + BadanBerdiri.Length * Skala, warna, mata);
        }
    }

    static void Kotak(float x, float y, float w, float h, Color c) =>
        Raylib.DrawRectangle((int)x, (int)y, (int)w, (int)h, c);

    static void GambarRintangan(Rintangan r, Color tinta, Color latar)
    {
        int tanah = Config.YTanahLayar;
        if (r.Jenis == JenisRintangan.Burung)
        {
            float x = r.X, atas = tanah - (r.Bawah + r.Tinggi);
            Kotak(x, atas + 11, 6, 3, tinta);
            Kotak(x + 5, atas + 8, 10, 9, tinta);
            Kotak(x + 8, atas + 10, 2, 2, latar);
            Kotak(x + 13, atas + 11, 20, 8, tinta);
            Kotak(x + 32, atas + 12, 10, 4, tinta);
            if ((r.Usia / 10) % 2 == 0)
            { Kotak(x + 18, atas, 7, 11, tinta); Kotak(x + 22, atas + 4, 7, 7, tinta); }
            else
            { Kotak(x + 18, atas + 19, 7, 7, tinta); Kotak(x + 22, atas + 17, 7, 5, tinta); }
            return;
        }

        bool besar = r.Jenis == JenisRintangan.KaktusBesar;
        float unit = besar ? 24 : 16;
        float atasK = tanah - r.Tinggi;
        for (int k = 0; k < r.Jumlah; k++)
        {
            float cx = r.X + k * (unit + 2);
            if (besar)
            {
                Kotak(cx + 9, atasK, 6, 3, tinta);
                Kotak(cx + 8, atasK + 3, 8, r.Tinggi - 3, tinta);
                Kotak(cx, atasK + 14, 4, 14, tinta); Kotak(cx, atasK + 25, 8, 4, tinta);
                Kotak(cx + 20, atasK + 9, 4, 14, tinta); Kotak(cx + 16, atasK + 20, 8, 4, tinta);
            }
            else
            {
                Kotak(cx + 6, atasK, 4, 2, tinta);
                Kotak(cx + 5, atasK + 2, 6, r.Tinggi - 2, tinta);
                Kotak(cx, atasK + 12, 3, 9, tinta); Kotak(cx, atasK + 19, 5, 3, tinta);
                Kotak(cx + 13, atasK + 8, 3, 9, tinta); Kotak(cx + 11, atasK + 15, 5, 3, tinta);
            }
        }
    }

    static void GambarLatar(Dunia dunia, Color tinta, Color awanWarna)
    {
        if (dunia.FaktorMalam > 0.05f)
        {
            byte alfaMalam = (byte)(210 * dunia.FaktorMalam);
            var warnaBintang = Warna(235, 235, 245, alfaMalam);
            foreach (var (bx, by, ukuran) in dunia.Bintang)
                Kotak(bx, by, ukuran, ukuran, warnaBintang);

            var warnaBulan = Warna(235, 235, 240, alfaMalam);
            GambarGrid(BulanSabit, (int)dunia.PosisiBulanX, 46, warnaBulan, warnaBulan);
        }

        foreach (var (ax, ay) in dunia.Awan)
        {
            Kotak(ax, ay + 8, 70, 10, awanWarna);
            Kotak(ax + 12, ay, 34, 10, awanWarna);
            Kotak(ax + 40, ay + 3, 18, 7, awanWarna);
        }

        int tanah = Config.YTanahLayar;
        Kotak(0, tanah, Config.LebarLayar, 2, tinta);
        int geser = (int)(dunia.JarakTempuh % 1000);
        for (int i = 0; i < 45; i++)
        {
            int px = ((i * 97 + 1000 - geser) % 1000 + 1000) % 1000;
            int py = tanah + 6 + (i * 7) % 12;
            Kotak(px, py, 2 + (i % 3) * 2, 2, tinta);
        }
    }

    public static void Gambar(Simulasi sim, int kecepatanSimulasi, bool jeda)
    {
        float tMalam = sim.Dunia.FaktorMalam;
        var latar = CampurWarna(LatarSiang, LatarMalam, tMalam);
        var tinta = CampurWarna(TintaSiang, TintaMalam, tMalam);
        var bayangan = CampurWarna(BayanganSiang, BayanganMalam, tMalam);
        var awanWarna = CampurWarna(AwanSiang, AwanMalam, tMalam);

        Raylib.ClearBackground(latar);
        GambarLatar(sim.Dunia, tinta, awanWarna);
        foreach (var r in sim.Dunia.Rintangan) GambarRintangan(r, tinta, latar);

        bool adaElit = sim.Generasi > 1 || sim.EvolusiSelesai;
        for (int i = sim.Dinos.Length - 1; i >= 0; i--)
        {
            var d = sim.Dinos[i];
            if (!d.Hidup || (i == 0 && adaElit)) continue;
            GambarDino(d, bayangan, latar);
        }
        if (adaElit && sim.Dinos[0].Hidup) GambarDino(sim.Dinos[0], Oranye, latar);

        string gen = sim.EvolusiSelesai ? "DINO TERBAIK" : $"GEN {sim.Generasi}";
        Raylib.DrawText(gen, 20, 16, 20, tinta);
        string skor = $"HI {sim.SkorTerbaikSemua:00000}   SKOR {sim.Dunia.Skor:00000}";
        Raylib.DrawText(skor, Config.LebarLayar - 20 - Raylib.MeasureText(skor, 20), 16, 20, tinta);
        string tengah = jeda ? "JEDA" : $"x{kecepatanSimulasi}";
        Raylib.DrawText(tengah, (Config.LebarLayar - Raylib.MeasureText(tengah, 20)) / 2, 16, 20, AbuGaris);

        if (sim.EvolusiSelesai)
        {
            string pesan = $"Evolusi selesai: {sim.AlasanBerhenti}. Menampilkan dino terbaik.";
            Raylib.DrawText(pesan, (Config.LebarLayar - Raylib.MeasureText(pesan, 20)) / 2, 60, 20, Oranye);
        }

        GambarHud(sim);
    }

    static void GambarHud(Simulasi sim)
    {
        int y0 = Config.TinggiAreaGame;
        Kotak(0, y0, Config.LebarLayar, Config.TinggiLayar - y0, LatarHud);

        int x = 24, xNilai = 200, y = y0 + 16, jarak = 24;
        void Baris(string label, string nilai)
        {
            Raylib.DrawText(label, x, y, 18, TeksHud);
            Raylib.DrawText(": " + nilai, xNilai, y, 18, TeksHud);
            y += jarak;
        }

        if (sim.EvolusiSelesai)
        {
            Baris("Generasi selesai", $"{sim.Generasi}");
            Baris("Dino terbaik", $"main ke-{sim.PutaranTonton}");
        }
        else
        {
            Baris("Generasi", $"{sim.Generasi} / {Config.GenerasiMaks}");
            Baris("Dino hidup", $"{sim.JumlahHidup} / {sim.Dinos.Length}");
        }
        Baris("Skor saat ini", $"{sim.Dunia.Skor:F0}");
        Baris("Skor terbaik", $"{sim.SkorTerbaikSemua:F0}");
        Baris("Kecepatan game", $"{sim.Dunia.Kecepatan:F1}");
        Baris("Bobot awal", sim.SumberBobotAwal);
        Baris("Otak", $"{string.Join("-", sim.UkuranOtak)} ({sim.JumlahGen} bobot)");
        Baris("Fitur (mata)", sim.SumberFitur.Nama);

        Raylib.DrawText("[1-4] kecepatan x1/x5/x20/x100   [Spasi] jeda   [R] mulai ulang   [Esc] keluar",
            x, Config.TinggiLayar - 24, 16, AbuGaris);

        GambarGrafik(sim);
    }

    static void GambarGrafik(Simulasi sim)
    {
        int gx = 560, gy = Config.TinggiAreaGame + 14, gw = 416, gh = 186;
        Kotak(gx, gy, gw, gh, Warna(252, 252, 252));
        Raylib.DrawRectangleLines(gx, gy, gw, gh, AbuGaris);
        Raylib.DrawText("Fitness (skor) per generasi", gx + 10, gy + 8, 16, TeksHud);

        Kotak(gx + 236, gy + 12, 14, 4, Oranye);
        Raylib.DrawText("terbaik", gx + 254, gy + 7, 14, TeksHud);
        Kotak(gx + 316, gy + 12, 14, 4, AbuGaris);
        Raylib.DrawText("rata-rata", gx + 334, gy + 7, 14, TeksHud);

        int px = gx + 44, py = gy + 34, pw = gw - 60, ph = gh - 62;
        Raylib.DrawLine(px, py + ph, px + pw, py + ph, AbuGaris);
        Raylib.DrawLine(px, py, px, py + ph, AbuGaris);

        var data = sim.Riwayat;
        double maks = Math.Max(100, data.Count == 0 ? 0 : data.Max(d => d.Terbaik)) * 1.1;
        Raylib.DrawText($"{maks:F0}", gx + 4, py - 6, 12, AbuGaris);
        Raylib.DrawText("0", gx + 30, py + ph - 6, 12, AbuGaris);
        string labelX = data.Count <= 1 ? "generasi" : $"generasi 1 - {data.Count}";
        Raylib.DrawText(labelX, px + pw - Raylib.MeasureText(labelX, 12), py + ph + 6, 12, AbuGaris);

        if (data.Count == 0)
        {
            Raylib.DrawText("menunggu generasi pertama selesai...", px + 20, py + ph / 2 - 8, 14, AbuGaris);
            return;
        }

        int n = Math.Max(10, data.Count);
        float SkalaX(int i) => px + (n == 1 ? 0 : i * pw / (float)(n - 1));
        float SkalaY(double v) => py + ph - (float)(v / maks * ph);

        for (int i = 1; i < data.Count; i++)
        {
            Raylib.DrawLineEx(new(SkalaX(i - 1), SkalaY(data[i - 1].RataRata)), new(SkalaX(i), SkalaY(data[i].RataRata)), 2, AbuGaris);
            Raylib.DrawLineEx(new(SkalaX(i - 1), SkalaY(data[i - 1].Terbaik)), new(SkalaX(i), SkalaY(data[i].Terbaik)), 2, Oranye);
        }
        for (int i = 0; i < data.Count; i++)
        {
            Raylib.DrawCircle((int)SkalaX(i), (int)SkalaY(data[i].Terbaik), 3, Oranye);
            Raylib.DrawCircle((int)SkalaX(i), (int)SkalaY(data[i].RataRata), 2, AbuGaris);
        }
    }
}
