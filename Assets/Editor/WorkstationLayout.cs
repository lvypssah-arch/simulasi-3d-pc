using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Alat sekali jalan: menggeser Keyboard_Socket dan Mouse_Socket agar keyboard berada tepat di depan monitor
// dan mouse di sisi kanan keyboard, di Level Entry dan Level Advance.
//
// Hanya posisi dua slot itu yang diubah (X dan Z; tinggi meja tetap). Monitor, meja, lingkungan, kamera,
// dan sistem perakitan tidak disentuh. Arah hadap monitor dipakai apa adanya.
// Letak dan ukuran dihitung dari model monitor, keyboard, dan mouse yang sebenarnya.
//
// Taruh di folder bernama "Editor". Menu: RakitPC > Rapikan Workstation (Keyboard dan Mouse).
// Commit dulu sebelum menjalankan. Perubahan juga bisa dibatalkan lewat Edit > Undo sebelum scene ditutup.
public static class WorkstationLayout
{
    const string DataDir = "Assets/Data";
    const string EntryScenePath = "Assets/Scenes/Level_Entry.unity";
    const string AdvanceScenePath = "Assets/Scenes/LevelAdvance.unity";

    const float GapMonitorKeyboard = 0.12f;      // jarak dari tepi depan monitor ke keyboard (meter)
    const float GapKeyboardMouse = 0.06f;        // jarak keyboard ke mouse

    class Plan
    {
        public SocketPoint kb, mouse;
        public Vector3 kbNew, mouseNew;          // posisi baru slot (dunia)
        public string summary = "";
        public bool ok;
    }

    [MenuItem("RakitPC/Rapikan Workstation (Keyboard dan Mouse)")]
    static void Run()
    {
        if (!EditorUtility.DisplayDialog("Rapikan Workstation",
            "Keyboard akan dipindah ke depan monitor dan mouse ke kanan keyboard di Level Entry dan Level Advance.\n" +
            "Disarankan commit dulu. Hitungannya ditampilkan sebelum diterapkan. Lanjutkan?", "Lanjutkan", "Batal")) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        // ---- Level Entry: hitung, tampilkan, lalu terapkan kalau disetujui
        var scene1 = EditorSceneManager.OpenScene(EntryScenePath, OpenSceneMode.Single);
        Plan p1 = Compute();
        if (!p1.ok) { EditorUtility.DisplayDialog("Rapikan Workstation", p1.summary, "OK"); return; }
        if (!EditorUtility.DisplayDialog("Rapikan Workstation - hasil hitungan", p1.summary, "Terapkan di kedua level", "Batal")) return;
        Apply(p1);
        EditorSceneManager.MarkSceneDirty(scene1);
        EditorSceneManager.SaveScene(scene1);

        // ---- Level Advance
        var scene2 = EditorSceneManager.OpenScene(AdvanceScenePath, OpenSceneMode.Single);
        Plan p2 = Compute();
        var log = new StringBuilder("Level_Entry:\n" + p1.summary + "\n\nLevelAdvance:\n");
        if (p2.ok)
        {
            Apply(p2);
            EditorSceneManager.MarkSceneDirty(scene2);
            EditorSceneManager.SaveScene(scene2);
            log.Append(p2.summary);
        }
        else log.Append("DILEWATI: " + p2.summary);
        Debug.Log("[WorkstationLayout] Selesai.\n" + log);
        EditorUtility.DisplayDialog("Rapikan Workstation", "Selesai. Rincian ada di Console (filter: WorkstationLayout).", "OK");
    }

    // ------------------------------------------------------------------------------------
    static Plan Compute()
    {
        var plan = new Plan();
        var am = Object.FindObjectOfType<AssemblyManager>();
        if (am == null) { plan.summary = "AssemblyManager tidak ditemukan di scene ini."; return plan; }

        foreach (var s in Object.FindObjectsOfType<SocketPoint>(true))
        {
            if (s.accepts == PartType.Keyboard) plan.kb = s;
            if (s.accepts == PartType.Mouse) plan.mouse = s;
        }
        if (plan.kb == null || plan.mouse == null) { plan.summary = "Keyboard_Socket atau Mouse_Socket tidak ditemukan."; return plan; }

        // ---- monitor
        Transform monitor = FindMonitorRoot(am);
        if (monitor == null) { plan.summary = "Objek Monitor tidak ditemukan."; return plan; }
        Bounds mb = BoundsOf(monitor.gameObject);

        // arah depan monitor: sumbu paling tipis dari mesh layar, tanda dipilih ke arah slot keyboard (sisi pemain)
        Vector3 n = ScreenNormal(am, mb);
        n.y = 0f;
        if (n.sqrMagnitude < 0.25f) { plan.summary = "Arah depan layar monitor tidak horizontal, dibatalkan agar aman."; return plan; }
        n.Normalize();
        Vector3 toKb = plan.kb.transform.position - mb.center; toKb.y = 0f;
        if (Vector3.Dot(n, toKb) < 0f) n = -n;
        Vector3 right = Vector3.Cross(Vector3.up, -n).normalized;           // kanan pemain yang menghadap monitor

        float frontExtent = 0f;                                             // jarak tepi depan monitor dari pusatnya
        foreach (var c in Corners(mb)) frontExtent = Mathf.Max(frontExtent, Vector3.Dot(c - mb.center, n));

        // ---- ukuran keyboard dan mouse (diukur dengan orientasi pemasangan yang sama dengan game)
        Vector3 kbOff, kbSize, msOff, msSize;
        if (!Measure(plan.kb, "PD_Keyboard", out kbOff, out kbSize) || !Measure(plan.mouse, "PD_Mouse", out msOff, out msSize))
        { plan.summary = "Prefab keyboard atau mouse tidak ditemukan di " + DataDir + "/PD_Keyboard.asset dan PD_Mouse.asset."; return plan; }

        float kbDepth = Mathf.Abs(n.x) * kbSize.x + Mathf.Abs(n.z) * kbSize.z;
        float kbWidth = Mathf.Abs(right.x) * kbSize.x + Mathf.Abs(right.z) * kbSize.z;
        float msWidth = Mathf.Abs(right.x) * msSize.x + Mathf.Abs(right.z) * msSize.z;

        // ---- posisi target (pusat keyboard dan mouse)
        Vector3 kbCenter = mb.center + n * (frontExtent + GapMonitorKeyboard + kbDepth * 0.5f);
        Vector3 msCenter = kbCenter + right * (kbWidth * 0.5f + GapKeyboardMouse + msWidth * 0.5f);

        // slot = pusat target dikurangi selisih pusat model terhadap titik pasang slot (tinggi tidak diubah)
        plan.kbNew = new Vector3(kbCenter.x - kbOff.x, plan.kb.transform.position.y, kbCenter.z - kbOff.z);
        plan.mouseNew = new Vector3(msCenter.x - msOff.x, plan.mouse.transform.position.y, msCenter.z - msOff.z);

        var sb = new StringBuilder();
        sb.AppendLine("Posisi slot (dunia):");
        sb.AppendLine("Keyboard: " + F(plan.kb.transform.position) + " -> " + F(plan.kbNew));
        sb.AppendLine("Mouse: " + F(plan.mouse.transform.position) + " -> " + F(plan.mouseNew));
        sb.AppendLine("Arah depan monitor: " + F(n) + "   Kanan pemain: " + F(right));
        sb.AppendLine("Ukuran keyboard (lebar x dalam): " + kbWidth.ToString("0.00") + " x " + kbDepth.ToString("0.00") + " m");

        // ---- pemeriksaan (peringatan saja)
        if (kbWidth < kbDepth)
            sb.AppendLine("\nPERINGATAN: keyboard tampak berputar 90 derajat terhadap monitor. Setelah dijalankan, putar Keyboard_Socket (Rotation Y 90 atau -90) bila perlu.");
        var kbBox = new Bounds(kbCenter, new Vector3(Mathf.Max(0.05f, kbSize.x), 0.05f, Mathf.Max(0.05f, kbSize.z)));
        var msBox = new Bounds(msCenter, new Vector3(Mathf.Max(0.03f, msSize.x), 0.05f, Mathf.Max(0.03f, msSize.z)));
        Bounds flatMonitor = new Bounds(new Vector3(mb.center.x, kbCenter.y, mb.center.z), new Vector3(mb.size.x, 0.05f, mb.size.z));
        if (kbBox.Intersects(flatMonitor) || msBox.Intersects(flatMonitor))
            sb.AppendLine("\nPERINGATAN: keyboard atau mouse masih beririsan dengan monitor, naikkan GapMonitorKeyboard di script.");

        var table = GameObject.Find("joined table");
        if (table != null)
        {
            Bounds tb = BoundsOf(table);
            bool inside(Vector3 p, float margin) { return p.x > tb.min.x + margin && p.x < tb.max.x - margin && p.z > tb.min.z + margin && p.z < tb.max.z - margin; }
            if (!inside(kbCenter, 0.2f) || !inside(msCenter, 0.1f))
                sb.AppendLine("\nPERINGATAN: posisi baru tampak di tepi atau di luar permukaan meja. Periksa di Scene view.");
        }
        Vector3 casePos = Vector3.zero; bool hasCase = false;
        foreach (var s in Object.FindObjectsOfType<SocketPoint>(true))
            if (s.accepts == PartType.Case) { casePos = s.transform.position; hasCase = true; }
        if (hasCase)
        {
            Vector3 d = kbCenter - casePos; d.y = 0f;
            if (d.magnitude < kbWidth * 0.5f + 0.3f)
                sb.AppendLine("\nPERINGATAN: keyboard dekat dengan posisi casing, bisa menghalangi perakitan.");
        }

        plan.summary = sb.ToString();
        plan.ok = true;
        return plan;
    }

    static void Apply(Plan p)
    {
        Undo.RecordObject(p.kb.transform, "Rapikan keyboard");
        p.kb.transform.position = p.kbNew;
        Undo.RecordObject(p.mouse.transform, "Rapikan mouse");
        p.mouse.transform.position = p.mouseNew;
        EditorUtility.SetDirty(p.kb.transform);
        EditorUtility.SetDirty(p.mouse.transform);
    }

    // ------------------------------------------------------------------------------------
    // Ukur model dengan orientasi yang sama seperti SocketPoint.Install/ShowGhost.
    // offset = pusat model dikurangi titik pasang slot; size = ukuran kotak batas dunia.
    static bool Measure(SocketPoint socket, string pdName, out Vector3 offset, out Vector3 size)
    {
        offset = Vector3.zero; size = Vector3.one * 0.1f;
        var pd = AssetDatabase.LoadAssetAtPath<PartData>(DataDir + "/" + pdName + ".asset");
        if (pd == null || pd.prefab == null) return false;

        var go = (GameObject)PrefabUtility.InstantiatePrefab(pd.prefab, socket.transform);
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = pd.prefab.transform.localRotation;
        go.transform.localScale = pd.prefab.transform.localScale;
        Bounds b = BoundsOf(go);
        offset = b.center - socket.transform.position;
        size = b.size;
        Object.DestroyImmediate(go);
        return true;
    }

    static Transform FindMonitorRoot(AssemblyManager am)
    {
        Transform t = am.monitorScreen != null ? am.monitorScreen.transform : null;
        while (t != null)
        {
            if (t.name == "Monitor") return t;
            t = t.parent;
        }
        var go = GameObject.Find("Monitor");
        return go != null ? go.transform : null;
    }

    // Normal layar dari sumbu paling tipis mesh layar; kalau mesh tidak tersedia, dari kotak batas monitor.
    static Vector3 ScreenNormal(AssemblyManager am, Bounds fallback)
    {
        var scr = am.monitorScreen;
        if (scr != null)
        {
            var mf = scr.GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh != null)
            {
                Vector3 ls = scr.transform.lossyScale, sz = mf.sharedMesh.bounds.size;
                Vector3 size = new Vector3(sz.x * Mathf.Abs(ls.x), sz.y * Mathf.Abs(ls.y), sz.z * Mathf.Abs(ls.z));
                int axis = 0;
                if (size.y < size[axis]) axis = 1;
                if (size.z < size[axis]) axis = 2;
                Vector3 local = axis == 0 ? Vector3.right : (axis == 1 ? Vector3.up : Vector3.forward);
                return scr.transform.TransformDirection(local);
            }
        }
        Vector3 s = fallback.size;
        return s.x < s.z ? Vector3.right : Vector3.forward;
    }

    static Bounds BoundsOf(GameObject go)
    {
        bool any = false;
        Bounds b = new Bounds(go.transform.position, Vector3.one * 0.1f);
        foreach (var r in go.GetComponentsInChildren<Renderer>())
        {
            if (!r.enabled || r is ParticleSystemRenderer || r is LineRenderer) continue;
            if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
        }
        return b;
    }

    static Vector3[] Corners(Bounds b)
    {
        var c = new Vector3[8];
        int i = 0;
        for (int x = -1; x <= 1; x += 2)
            for (int y = -1; y <= 1; y += 2)
                for (int z = -1; z <= 1; z += 2)
                    c[i++] = b.center + Vector3.Scale(b.extents, new Vector3(x, y, z));
        return c;
    }

    static string F(Vector3 v) { return "(" + v.x.ToString("0.00") + ", " + v.y.ToString("0.00") + ", " + v.z.ToString("0.00") + ")"; }
}
