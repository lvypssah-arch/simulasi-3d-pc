using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;

// Menjadikan monitor di meja sebagai terminal perakitan.
// Memakai teks dan layar monitor yang SUDAH tersambung ke AssemblyManager (Monitor Text, Monitor Screen),
// jadi tidak ada sistem monitor kedua.
//  - Teks dipasang tepat di permukaan layar dan ukurannya mengikuti ukuran layar (sebelumnya terlalu kecil).
//  - Sebelum POWER   : status perakitan (progres, komponen terakhir, cek soket/pendingin/PSU).
//  - Saat POWER      : animasi booting yang memeriksa komponen yang benar-benar terpasang.
//  - Setelah booting : spesifikasi sistem dan kelas PC.
// Entry menampilkan "Berikutnya: ..."; Advance tidak, agar panduan tetap seketat desain level.
public class MonitorDisplay : MonoBehaviour
{
    [Range(0f, 0.3f)] public float margin = 0.07f;      // sisa tepi layar (pecahan dari lebar/tinggi)
    public float lift = 0.006f;                         // jarak teks di depan permukaan layar (meter)
    public Color textColor = new Color(0.62f, 1f, 0.86f, 1f);

    AssemblyManager am;
    TMP_Text txt;
    int lastPlaced = -1;
    bool ready, bootStarted;

    IEnumerator Start()
    {
        yield return null;
        yield return null;                         // tunggu AssemblyManager.Start dan kamera siap
        am = AssemblyManager.I;
        if (am == null || am.monitorText == null)
        {
            Debug.LogWarning("[MonitorDisplay] Monitor Text di AssemblyManager kosong, layar monitor tidak diubah.");
            yield break;
        }
        txt = am.monitorText;
        EnsureVisible(txt);
        FitToScreen();
        ready = true;
    }

    // Teks tidak akan terlihat kalau objek induknya nonaktif di scene.
    static void EnsureVisible(Component c)
    {
        var inactive = new List<GameObject>();
        for (Transform t = c.transform; t != null; t = t.parent)
            if (!t.gameObject.activeSelf) inactive.Add(t.gameObject);
        foreach (var g in inactive) g.SetActive(true);
        var tmp = c as TMP_Text;
        if (tmp != null) tmp.enabled = true;
    }

    static Vector3 AxisDir(Transform tr, int i)
    {
        return tr.TransformDirection(i == 0 ? Vector3.right : (i == 1 ? Vector3.up : Vector3.forward));
    }

    // Letakkan teks di permukaan layar menghadap pemain, dan sesuaikan ukurannya dengan ukuran layar.
    void FitToScreen()
    {
        Renderer scr = am.monitorScreen;
        if (scr == null)
        {
            Debug.LogWarning("[MonitorDisplay] Monitor Screen kosong, posisi dan ukuran teks tidak disesuaikan.");
            return;
        }

        Transform tr = scr.transform;
        Vector3 center, normal, upDir;
        float width, height, thickness;

        var mf = scr.GetComponent<MeshFilter>();
        if (mf != null && mf.sharedMesh != null)
        {
            Bounds lb = mf.sharedMesh.bounds;
            Vector3 ls = tr.lossyScale;
            Vector3 size = new Vector3(lb.size.x * Mathf.Abs(ls.x), lb.size.y * Mathf.Abs(ls.y), lb.size.z * Mathf.Abs(ls.z));
            int n = 0;
            if (size.y < size[n]) n = 1;
            if (size.z < size[n]) n = 2;                    // sumbu paling tipis = arah depan layar
            int a = (n + 1) % 3, b = (n + 2) % 3;
            Vector3 dn = AxisDir(tr, n), da = AxisDir(tr, a), db = AxisDir(tr, b);
            center = tr.TransformPoint(lb.center);
            normal = dn;
            bool aIsUp = Mathf.Abs(Vector3.Dot(da, Vector3.up)) >= Mathf.Abs(Vector3.Dot(db, Vector3.up));
            upDir = aIsUp ? da : db;
            height = aIsUp ? size[a] : size[b];
            width = aIsUp ? size[b] : size[a];
            thickness = size[n];
        }
        else
        {
            // cadangan: pakai kotak batas dunia
            Bounds wb = scr.bounds;
            Vector3 size = wb.size;
            int n = 0;
            if (size.y < size[n]) n = 1;
            if (size.z < size[n]) n = 2;
            center = wb.center;
            normal = n == 0 ? Vector3.right : (n == 1 ? Vector3.up : Vector3.forward);
            upDir = Vector3.up;
            height = size.y;
            width = n == 0 ? size.z : size.x;
            thickness = size[n];
        }

        // sisi depan = sisi yang menghadap kamera pemain
        Vector3 viewer = am.cam != null ? am.cam.transform.position : center + Vector3.back;
        if (Vector3.Dot(normal, viewer - center) < 0f) normal = -normal;
        if (Vector3.Dot(upDir, Vector3.up) < 0f) upDir = -upDir;
        if (Mathf.Abs(Vector3.Dot(upDir, normal)) > 0.99f) upDir = Vector3.up;

        // TMP 3D terbaca dari sisi belakangnya: arah depan teks menjauhi pemain
        txt.transform.rotation = Quaternion.LookRotation(-normal, upDir);
        txt.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        txt.transform.position = center + normal * (thickness * 0.5f + lift);

        Vector3 s = txt.transform.lossyScale;
        float fw = width * (1f - 2f * margin) / Mathf.Max(1e-5f, Mathf.Abs(s.x));
        float fh = height * (1f - 2f * margin) / Mathf.Max(1e-5f, Mathf.Abs(s.y));
        txt.rectTransform.sizeDelta = new Vector2(fw, fh);

        txt.alignment = TextAlignmentOptions.TopLeft;
        txt.margin = Vector4.zero;
        txt.enableWordWrapping = true;
        txt.richText = true;
        txt.lineSpacing = 4f;
        txt.color = textColor;
        txt.enableAutoSizing = true;
        txt.fontSizeMax = fh / 16f;                         // cukup untuk sekitar 13 baris
        txt.fontSizeMin = fh / 45f;
        txt.fontSize = fh / 16f;
    }

    void Update()
    {
        if (!ready || am == null || txt == null) return;
        if (am.PowerStarted)
        {
            if (!bootStarted) { bootStarted = true; StartCoroutine(BootRoutine()); }
            return;
        }
        if (am.PlacedCount == lastPlaced) return;
        lastPlaced = am.PlacedCount;
        Refresh();
    }

    void Refresh()
    {
        var parts = am.InstalledParts;
        string last = parts.Count > 0 ? parts[parts.Count - 1].displayName : "";
        string next = am.GuideVisible ? am.NextPartName() : "";
        txt.text = PcProfile.StandbyText(am.levelTitle, am.PlacedCount, am.TotalSteps, last, next, am.BuildSummary());
    }

    // Booting: memeriksa komponen yang benar-benar terpasang satu per satu (total kurang dari 3,5 detik,
    // sama dengan lama BootSequence di AssemblyManager), lalu menampilkan ringkasan sistem.
    IEnumerator BootRoutine()
    {
        PcProfile.Summary s = am.BuildSummary();
        var sb = new StringBuilder();
        sb.AppendLine("<b>POWER ON</b>");
        txt.text = sb.ToString();
        yield return new WaitForSeconds(0.3f);

        sb.AppendLine("Memeriksa perangkat keras...");
        txt.text = sb.ToString();
        yield return new WaitForSeconds(0.3f);

        float step = s.specLines.Count > 0 ? Mathf.Min(0.2f, 2.3f / s.specLines.Count) : 0f;
        foreach (var line in s.specLines)
        {
            sb.AppendLine(line + "  <color=#7CFFB0>OK</color>");
            txt.text = sb.ToString();
            yield return new WaitForSeconds(step);
        }

        txt.text = PcProfile.BootText(s);
    }
}
