using System.Collections.Generic;
using System.Text;
using UnityEngine;

// Ringkasan PC dari komponen yang BENAR-BENAR terpasang. Semua angka dan kelas berasal dari
// data PartData (displayName, specs, perfTier, socket, watts), tidak ada angka performa buatan.
// Dipakai oleh layar monitor di meja dan Result Screen.
public static class PcProfile
{
    // perkiraan daya komponen lain (motherboard, RAM, SSD, kipas) untuk estimasi kebutuhan PSU
    public const int BasePowerW = 100;

    public class Summary
    {
        public int tier;                                        // 0 = belum bisa dinilai (CPU/GPU belum terpasang)
        public string tierName = "";
        public readonly List<string> specLines = new List<string>();     // "CPU   Intel Core i7: 12 inti 20 thread, 5,0 GHz"
        public readonly List<string> compatLines = new List<string>();   // diawali "OK" atau "CEK"
        public readonly List<string> abilities = new List<string>();
        public bool allCompatible = true;
        public string note = "Perkiraan berdasarkan kelas komponen, bukan hasil benchmark.";
    }

    static readonly PartType[] SpecOrder =
    {
        PartType.CPU, PartType.Mobo, PartType.RAM, PartType.GPU, PartType.SSD,
        PartType.PSU, PartType.Case, PartType.Cooler, PartType.Fan
    };

    static string Label(PartType t)
    {
        switch (t)
        {
            case PartType.CPU: return "CPU";
            case PartType.Mobo: return "MOBO";
            case PartType.RAM: return "RAM";
            case PartType.GPU: return "GPU";
            case PartType.SSD: return "SSD";
            case PartType.PSU: return "PSU";
            case PartType.Case: return "CASING";
            case PartType.Cooler: return "COOLER";
            case PartType.Fan: return "KIPAS";
            default: return t.ToString().ToUpper();
        }
    }

    public static string TierName(int tier)
    {
        switch (tier)
        {
            case 1: return "ENTRY-LEVEL";
            case 2: return "MENENGAH";
            case 3: return "PERFORMA TINGGI";
            default: return "";
        }
    }

    static string FirstLine(PartData p)
    {
        if (p == null || string.IsNullOrEmpty(p.specs)) return "";
        return p.specs.Replace("\r", "").Split('\n')[0].Trim();
    }

    public static Summary Build(IList<PartData> installed)
    {
        var s = new Summary();
        var byType = new Dictionary<PartType, PartData>();
        if (installed != null)
            foreach (var p in installed)
                if (p != null && !byType.ContainsKey(p.type)) byType[p.type] = p;

        PartData cpu, gpu, mobo, cooler, psu;
        byType.TryGetValue(PartType.CPU, out cpu);
        byType.TryGetValue(PartType.GPU, out gpu);
        byType.TryGetValue(PartType.Mobo, out mobo);
        byType.TryGetValue(PartType.Cooler, out cooler);
        byType.TryGetValue(PartType.PSU, out psu);

        // ---- baris spesifikasi
        foreach (var t in SpecOrder)
        {
            PartData p;
            if (!byType.TryGetValue(t, out p)) continue;
            string first = FirstLine(p);
            string name = p.displayName;
            // CPU: nama produk ditampilkan; komponen lain: baris pertama spesifikasi sudah cukup
            string line = t == PartType.CPU
                ? (string.IsNullOrEmpty(first) ? name : name + ": " + first)
                : (string.IsNullOrEmpty(first) ? name : first);
            s.specLines.Add(Label(t).PadRight(7) + line);
        }
        var periph = new List<string>();
        PartData k, m;
        if (byType.TryGetValue(PartType.Keyboard, out k)) periph.Add(k.displayName);
        if (byType.TryGetValue(PartType.Mouse, out m)) periph.Add(m.displayName);
        if (periph.Count > 0) s.specLines.Add("PERIFERAL".PadRight(7) + string.Join(", ", periph.ToArray()));

        // ---- kelas PC: ditentukan komponen terlemah antara CPU dan GPU (bottleneck)
        int ct = cpu != null ? cpu.perfTier : 0, gt = gpu != null ? gpu.perfTier : 0;
        if (ct > 0 && gt > 0) s.tier = Mathf.Min(ct, gt);
        s.tierName = TierName(s.tier);
        AddAbilities(s);

        // ---- kompatibilitas (hanya dari komponen yang sudah terpasang)
        var socks = new List<string>(); var who = new List<string>();
        AddSocket(cpu, "CPU", socks, who);
        AddSocket(mobo, "Motherboard", socks, who);
        AddSocket(cooler, "Cooler", socks, who);
        if (socks.Count >= 2)
        {
            bool same = true;
            foreach (var x in socks) if (x != socks[0]) same = false;
            if (same) s.compatLines.Add("OK   Soket " + socks[0] + " cocok (" + string.Join(", ", who.ToArray()) + ")");
            else { s.compatLines.Add("CEK  Soket tidak sama (" + string.Join(" / ", socks.ToArray()) + ")"); s.allCompatible = false; }
        }
        if (cpu != null && cooler != null && cpu.watts > 0 && cooler.watts > 0)
        {
            bool ok = cooler.watts >= cpu.watts;
            s.compatLines.Add((ok ? "OK   " : "CEK  ") + "Pendingin " + cooler.watts + " W untuk CPU " + cpu.watts + " W");
            if (!ok) s.allCompatible = false;
        }
        if (psu != null && psu.watts > 0 && (cpu != null || gpu != null))
        {
            int need = BasePowerW + (cpu != null ? cpu.watts : 0) + (gpu != null ? gpu.watts : 0);
            bool ok = psu.watts >= need;
            s.compatLines.Add((ok ? "OK   " : "CEK  ") + "PSU " + psu.watts + " W, estimasi kebutuhan sekitar " + need + " W");
            if (!ok) s.allCompatible = false;
        }
        return s;
    }

    static void AddSocket(PartData p, string who, List<string> socks, List<string> names)
    {
        if (p == null || string.IsNullOrEmpty(p.socket)) return;
        socks.Add(p.socket); names.Add(who);
    }

    // Pernyataan kemampuan bersifat umum untuk kelas komponen, bukan angka performa.
    static void AddAbilities(Summary s)
    {
        switch (s.tier)
        {
            case 1:
                s.abilities.Add("Cocok untuk komputasi harian: browsing, dokumen, streaming video, dan multitasking ringan.");
                s.abilities.Add("Gaming ringan dan game esports pada pengaturan grafis rendah hingga menengah.");
                break;
            case 2:
                s.abilities.Add("Cocok untuk multitasking, pekerjaan kreatif ringan, dan produktivitas harian.");
                s.abilities.Add("Gaming Full HD pada pengaturan grafis menengah hingga tinggi.");
                break;
            case 3:
                s.abilities.Add("Mampu menjalankan aplikasi berat: editing video, rendering, dan banyak aplikasi sekaligus.");
                s.abilities.Add("Gaming modern pada pengaturan grafis tinggi dengan ruang performa lebih besar.");
                break;
        }
    }

    // ---- teks untuk layar monitor ------------------------------------------------------

    // Saat PC belum dinyalakan: status perakitan.
    public static string StandbyText(string levelTitle, int placed, int total, string lastPart, string nextPart, Summary s)
    {
        var sb = new StringBuilder();
        sb.AppendLine("<b>TERMINAL RAKITAN</b>");
        sb.AppendLine(levelTitle);
        int bars = total > 0 ? Mathf.RoundToInt(12f * placed / total) : 0;
        sb.AppendLine("[" + new string('#', bars) + new string('-', 12 - bars) + "]  " + placed + " / " + total);
        if (placed == 0) { sb.AppendLine("Menunggu komponen..."); }
        else
        {
            if (!string.IsNullOrEmpty(lastPart)) sb.AppendLine("Terakhir: " + lastPart);
            foreach (var c in s.compatLines) sb.AppendLine(c);
        }
        if (!string.IsNullOrEmpty(nextPart)) sb.AppendLine("Berikutnya: " + nextPart);
        if (placed == total && total > 0) sb.AppendLine("<b>Semua terpasang. Tekan POWER.</b>");
        return sb.ToString();
    }

    // Setelah PC menyala: spesifikasi sistem yang terpasang.
    public static string BootText(Summary s)
    {
        var sb = new StringBuilder();
        sb.AppendLine("<b>SISTEM BERHASIL MENYALA</b>");
        if (s.tier > 0) sb.AppendLine("KELAS: " + s.tierName);
        foreach (var l in s.specLines) sb.AppendLine(l);
        sb.AppendLine(s.allCompatible ? "Kompatibilitas: semua OK" : "Kompatibilitas: ada yang perlu dicek");
        return sb.ToString();
    }
}
