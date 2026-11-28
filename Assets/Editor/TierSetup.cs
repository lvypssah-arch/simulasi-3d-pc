using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Alat sekali jalan: membedakan komponen Level Entry (kelas i3) dan Level Advance (kelas i7 atau i5)
// memakai model 3D yang SUDAH ada di Assets/Prefabs. Tidak membuat model baru.
//
//  - Entry   : PD_*.asset yang sudah ada diperbarui (prefab "... i3", spesifikasi kelas pemula, RAM 1 modul).
//  - Advance : dibuat PD_*_Adv.asset baru (prefab "... i7"/"... i5", spesifikasi lebih tinggi, RAM 2 modul),
//              lalu dipasang ke daftar Parts di AssemblyManager scene LevelAdvance.
//  - Motherboard, keyboard, mouse hanya punya satu model, jadi dipakai bersama oleh kedua level.
//
// Taruh file ini di folder Assets/Script/Editor/ (nama folder harus "Editor").
// Menu: RakitPC > Setup Tier Komponen. Aman dijalankan ulang.
public static class TierSetup
{
    const string DataDir = "Assets/Data";
    const string PrefabDir = "Assets/Prefabs";
    const string EntryScenePath = "Assets/Scenes/Level_Entry.unity";
    const string AdvanceScenePath = "Assets/Scenes/LevelAdvance.unity";

    class T
    {
        public string name, desc, specs, socket;
        public int tier, watts, copies;
        public T(string name, string desc, string specs, int tier = 0, int watts = 0, string socket = "", int copies = 1)
        {
            this.name = name; this.desc = desc; this.specs = specs;
            this.tier = tier; this.watts = watts; this.socket = socket; this.copies = copies;
        }
    }

    class Row
    {
        public PartType type;
        public string pd;            // nama asset PartData Entry yang sudah ada
        public string prefabBase;    // awalan nama prefab per kelas, null = satu model untuk semua kelas
        public T i3, i5, i7;
    }

    static List<Row> Rows()
    {
        const string S = "LGA1700";
        return new List<Row>
        {
            new Row { type = PartType.Case, pd = "PD_Case", prefabBase = "Casing",
                i3 = new T("Casing", "Rangka yang melindungi semua komponen. Kelas dasar untuk PC pemula.", "Mid Tower ATX, panel kaca\nMendukung kipas 120 mm dan GPU standar"),
                i5 = new T("Casing", "Rangka yang melindungi semua komponen.", "Mid Tower ATX, panel kaca\nMendukung kipas 120 mm dan GPU panjang"),
                i7 = new T("Casing", "Rangka yang melindungi semua komponen. Airflow tinggi untuk PC performa tinggi.", "ATX, airflow tinggi\nMendukung kipas 120 mm dan GPU panjang") },

            new Row { type = PartType.CPU, pd = "PD_CPU", prefabBase = "CPU",
                i3 = new T("Intel Core i3", "Otak komputer, memproses semua instruksi. Prosesor kelas pemula.", "4 inti 8 thread, 4,3 GHz\nTDP 60 W, soket LGA1700", 1, 60, S),
                i5 = new T("Intel Core i5", "Otak komputer, memproses semua instruksi. Prosesor kelas menengah.", "6 inti 12 thread, 4,4 GHz\nTDP 65 W, soket LGA1700", 2, 65, S),
                i7 = new T("Intel Core i7", "Otak komputer, memproses semua instruksi. Prosesor kelas performa tinggi.", "12 inti 20 thread, 5,0 GHz\nTDP 125 W, soket LGA1700", 3, 125, S) },

            new Row { type = PartType.Cooler, pd = "PD_Cooler", prefabBase = "Cooler CPU",
                i3 = new T("Cooler CPU", "Heatsink pembuang panas dari CPU.", "Heatsink standar, TDP 65 W\nKompatibel soket LGA1700", 0, 65, S),
                i5 = new T("Cooler CPU", "Heatsink pembuang panas dari CPU.", "Heatsink 9 sirip, TDP 95 W\nKompatibel soket LGA1700", 0, 95, S),
                i7 = new T("Cooler CPU", "Heatsink pembuang panas dari CPU. Kapasitas besar untuk CPU performa tinggi.", "Heatsink tinggi, TDP 150 W\nKompatibel soket LGA1700", 0, 150, S) },

            // RAM hanya punya satu model; bedanya jumlah modul: Entry 1 modul (single channel), Advance 2 modul (dual channel)
            new Row { type = PartType.RAM, pd = "PD_RAM", prefabBase = null,
                i3 = new T("RAM", "Memori sementara untuk data yang sedang dipakai.", "DDR4 8 GB, 3200 MHz\nSatu modul (single channel)", 0, 0, "", 1),
                i5 = new T("RAM", "Memori sementara untuk data yang sedang dipakai.", "DDR4 16 GB (2x8), 3200 MHz\nDua modul berpasangan (dual channel)", 0, 0, "", 2),
                i7 = new T("RAM", "Memori sementara untuk data yang sedang dipakai.", "DDR4 16 GB (2x8), 3200 MHz\nDua modul berpasangan (dual channel)", 0, 0, "", 2) },

            new Row { type = PartType.GPU, pd = "PD_GPU", prefabBase = "GPU",
                i3 = new T("GPU", "Memproses gambar dan tampilan di layar. Kelas pemula.", "4 GB GDDR6, PCIe x16\nOutput HDMI dan DisplayPort", 1, 75),
                i5 = new T("GPU", "Memproses gambar dan tampilan di layar. Kelas menengah.", "8 GB GDDR6, PCIe x16\nOutput HDMI dan DisplayPort", 2, 200),
                i7 = new T("GPU", "Memproses gambar dan tampilan di layar. Kelas performa tinggi.", "12 GB GDDR6X, PCIe x16\nOutput HDMI dan DisplayPort", 3, 320) },

            new Row { type = PartType.PSU, pd = "PD_PSU", prefabBase = "PSU",
                i3 = new T("Power Supply", "Mengubah listrik dinding menjadi daya komponen.", "450 W, 80+ Bronze\nKonektor 24-pin dan PCIe", 0, 450),
                i5 = new T("Power Supply", "Mengubah listrik dinding menjadi daya komponen.", "550 W, 80+ Bronze\nKonektor 24-pin dan PCIe", 0, 550),
                i7 = new T("Power Supply", "Mengubah listrik dinding menjadi daya komponen. Kapasitas besar untuk sistem performa tinggi.", "750 W, 80+ Gold\nKonektor 24-pin dan PCIe", 0, 750) },

            new Row { type = PartType.SSD, pd = "PD_SSD", prefabBase = "SSD",
                i3 = new T("SSD", "Penyimpanan permanen untuk sistem dan file.", "SSD 256 GB, 550 MB/s\nKapasitas dasar, baca hingga 550 MB/s"),
                i5 = new T("SSD", "Penyimpanan permanen untuk sistem dan file.", "SATA 2,5 inci, 512 GB\nBaca hingga 550 MB/s"),
                i7 = new T("SSD", "Penyimpanan permanen untuk sistem dan file.", "SSD 1 TB, 3.500 MB/s\nKapasitas besar, baca hingga 3.500 MB/s") },

            new Row { type = PartType.Fan, pd = "PD_Fan", prefabBase = "Kipas Casing",
                i3 = new T("Kipas Casing", "Mengalirkan udara agar PC tetap dingin.", "120 mm, 1200 RPM\nAliran udara 55 CFM"),
                i5 = new T("Kipas Casing", "Mengalirkan udara agar PC tetap dingin.", "120 mm, 1500 RPM\nAliran udara 65 CFM"),
                i7 = new T("Kipas Casing", "Mengalirkan udara agar PC tetap dingin.", "120 mm, 1800 RPM\nAliran udara 75 CFM") },

            new Row { type = PartType.Cable, pd = "PD_Cable", prefabBase = "Cable power",
                i3 = new T("Cable Power 24 Pin", "Menyalurkan daya dari PSU ke motherboard.", "24-pin ATX, panjang 30 cm\nMenghubungkan PSU ke motherboard"),
                i5 = new T("Cable Power 24 Pin", "Menyalurkan daya dari PSU ke motherboard.", "24-pin ATX, panjang 30 cm\nMenghubungkan PSU ke motherboard"),
                i7 = new T("Cable Power 24 Pin", "Menyalurkan daya dari PSU ke motherboard.", "24-pin ATX, panjang 30 cm\nMenghubungkan PSU ke motherboard") },
        };
    }

    [MenuItem("RakitPC/Setup Tier Komponen/Entry = i3, Advance = i7")]
    static void SetupI7() { Run("i7"); }

    [MenuItem("RakitPC/Setup Tier Komponen/Entry = i3, Advance = i5")]
    static void SetupI5() { Run("i5"); }

    // ------------------------------------------------------------------------------------
    static void Run(string advTier)
    {
        if (!EditorUtility.DisplayDialog("Setup Tier Komponen",
            "Entry akan memakai komponen kelas i3, Advance kelas " + advTier + ".\n\n" +
            "PD_*.asset Entry diperbarui, PD_*_Adv.asset dibuat, lalu scene LevelAdvance disimpan.\n" +
            "Disarankan commit atau backup project dulu. Lanjutkan?", "Lanjutkan", "Batal")) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        var log = new StringBuilder();
        var adv = new Dictionary<PartType, PartData>();

        foreach (var r in Rows())
        {
            PartData entry = LoadPD(r.pd);
            if (entry == null) { log.AppendLine("TIDAK ADA asset: " + DataDir + "/" + r.pd + ".asset"); continue; }

            // ---- Entry (i3)
            string before = entry.prefab != null ? entry.prefab.name : "(kosong)";
            GameObject p3 = r.prefabBase != null ? LoadPrefab(r.prefabBase, "i3", log) : null;
            Fill(entry, r.type, r.i3, p3, entry.icon);
            log.AppendLine("Entry   " + r.type + ": " + before + " -> " + (entry.prefab != null ? entry.prefab.name : "(kosong)"));

            // ---- Advance (i7 atau i5)
            T ta = advTier == "i5" ? r.i5 : r.i7;
            GameObject pa = null;
            if (r.prefabBase != null)
            {
                pa = LoadPrefab(r.prefabBase, advTier, log);
                if (pa == null) { log.AppendLine("Advance " + r.type + ": DILEWATI (prefab tidak ditemukan), tetap memakai komponen Entry"); continue; }
            }
            string advPath = DataDir + "/" + r.pd + "_Adv.asset";
            PartData ad = AssetDatabase.LoadAssetAtPath<PartData>(advPath);
            if (ad == null)
            {
                ad = ScriptableObject.CreateInstance<PartData>();
                AssetDatabase.CreateAsset(ad, advPath);
            }
            Fill(ad, r.type, ta, pa != null ? pa : entry.prefab, entry.icon);
            adv[r.type] = ad;
            log.AppendLine("Advance " + r.type + ": " + (ad.prefab != null ? ad.prefab.name : "(kosong)"));
        }

        // Motherboard: satu model untuk kedua level, hanya melengkapi data soket untuk cek kompatibilitas
        PartData mobo = LoadPD("PD_Mobo");
        if (mobo != null) { mobo.socket = "LGA1700"; EditorUtility.SetDirty(mobo); }

        AssetDatabase.SaveAssets();

        // ---- pasang daftar Advance ke scene LevelAdvance
        var sceneAdv = EditorSceneManager.OpenScene(AdvanceScenePath, OpenSceneMode.Single);
        var amAdv = UnityEngine.Object.FindObjectOfType<AssemblyManager>();
        if (amAdv == null) log.AppendLine("\nAssemblyManager tidak ditemukan di " + AdvanceScenePath);
        else
        {
            var so = new SerializedObject(amAdv);
            var parts = so.FindProperty("parts");
            for (int i = 0; i < parts.arraySize; i++)
            {
                var cur = parts.GetArrayElementAtIndex(i).objectReferenceValue as PartData;
                PartData rep;
                if (cur != null && adv.TryGetValue(cur.type, out rep)) parts.GetArrayElementAtIndex(i).objectReferenceValue = rep;
            }
            so.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(sceneAdv);
            EditorSceneManager.SaveScene(sceneAdv);
            Report("LevelAdvance", amAdv, log);
        }

        // ---- cek Entry (hanya dibaca)
        EditorSceneManager.OpenScene(EntryScenePath, OpenSceneMode.Single);
        var amEntry = UnityEngine.Object.FindObjectOfType<AssemblyManager>();
        if (amEntry != null) Report("Level_Entry", amEntry, log);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[TierSetup] Selesai.\n" + log);
        EditorUtility.DisplayDialog("Setup Tier Komponen", "Selesai. Rincian ada di Console (filter: TierSetup).", "OK");
    }

    // ------------------------------------------------------------------------------------
    static PartData LoadPD(string name)
    {
        return AssetDatabase.LoadAssetAtPath<PartData>(DataDir + "/" + name + ".asset");
    }

    static GameObject LoadPrefab(string baseName, string tier, StringBuilder log)
    {
        string path = PrefabDir + "/" + baseName + " " + tier + ".prefab";
        var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (go == null) log.AppendLine("PREFAB TIDAK ADA: " + path);
        return go;
    }

    static void Fill(PartData pd, PartType type, T t, GameObject prefab, Sprite icon)
    {
        pd.type = type;
        pd.displayName = t.name;
        pd.description = t.desc;
        pd.specs = t.specs;
        pd.copies = t.copies;
        pd.perfTier = t.tier;
        pd.socket = t.socket;
        pd.watts = t.watts;
        if (prefab != null) pd.prefab = prefab;
        if (pd.icon == null) pd.icon = icon;
        EditorUtility.SetDirty(pd);
    }

    static void Report(string label, AssemblyManager am, StringBuilder log)
    {
        log.AppendLine("\n" + label + ": daftar Parts di AssemblyManager");
        if (am.parts == null) return;
        foreach (var p in am.parts)
            if (p != null) log.AppendLine("  " + p.type + " = " + p.name + "  (prefab: " + (p.prefab != null ? p.prefab.name : "kosong") + ")");
    }
}
