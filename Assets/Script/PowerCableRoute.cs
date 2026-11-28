using System.Collections;
using UnityEngine;

// Merapikan Cable Power 24 Pin di Level Entry dan Level Advance.
//
// Masalah: model kabel yang dipasang di konektor 24-pin motherboard punya ujung lain yang tidak terhubung
// ke apa pun, sehingga terlihat melayang di atas meja.
// Perbaikan: setelah kabel terpasang, model aslinya disembunyikan, lalu digambar kabel melengkung dengan
// titik awal di konektor 24-pin motherboard dan titik akhir di permukaan PSU yang terpasang, lengkap dengan
// colokan di kedua ujung. Warna kabel diambil dari material model aslinya.
//
// Tidak mengubah logika perakitan: slot, skor, dan urutan pemasangan tetap dipegang AssemblyManager dan SocketPoint.
// Kabel baru tidak punya collider, jadi tidak mengganggu klik dan drag and drop.
public class PowerCableRoute : MonoBehaviour
{
    public float cableWidth = 0.014f;            // tebal kabel (meter)
    public float plugSize = 0.03f;               // ukuran colokan
    public float leaveBoard = 0.07f;             // seberapa jauh kabel keluar dari motherboard sebelum melengkung
    public float leavePsu = 0.07f;               // seberapa jauh kabel keluar dari PSU sebelum melengkung
    public int segments = 28;

    AssemblyManager am;
    SocketPoint cableSocket, psuSocket;
    GameObject root;
    Material cableMat;
    bool ready, built, psuPresentWhenBuilt;
    float installedAt = -1f;

    IEnumerator Start()
    {
        yield return null;
        yield return null;                         // tunggu AssemblyManager.Start selesai
        am = AssemblyManager.I;
        if (am == null || am.allSockets == null) yield break;
        foreach (var s in am.allSockets)
        {
            if (s == null) continue;
            if (s.accepts == PartType.Cable && cableSocket == null) cableSocket = s;
            if (s.accepts == PartType.PSU && psuSocket == null) psuSocket = s;
        }
        if (cableSocket == null) { Debug.LogWarning("[PowerCableRoute] Slot Cable tidak ditemukan."); yield break; }
        ready = true;
    }

    void Update()
    {
        if (!ready) return;
        if (!cableSocket.Occupied) return;
        if (installedAt < 0f) installedAt = Time.time;
        if (Time.time - installedAt < 0.45f) return;           // tunggu animasi pasang selesai

        bool psuNow = psuSocket != null && psuSocket.Occupied;
        if (built && psuNow == psuPresentWhenBuilt) return;
        Build(psuNow);
    }

    void OnDestroy() { if (root != null) Destroy(root); }

    // ------------------------------------------------------------------------------------
    void Build(bool psuPresent)
    {
        built = true;
        psuPresentWhenBuilt = psuPresent;
        if (root != null) Destroy(root);

        HideOriginalModel();

        Transform sock = cableSocket.transform;
        Vector3 a = sock.position;
        Vector3 n = sock.up;                                    // sisi komponen motherboard

        Vector3 b, bDir;
        if (psuPresent)
        {
            Bounds pb = BoundsOf(psuSocket.installed);
            b = pb.ClosestPoint(a);
            Vector3 d = b - pb.center;
            bDir = d.sqrMagnitude > 1e-6f ? d.normalized : Vector3.up;
        }
        else
        {
            b = psuSocket != null ? psuSocket.transform.position + Vector3.up * 0.03f : a + Vector3.down * 0.3f;
            bDir = Vector3.up;
        }

        Vector3 p0 = a;
        Vector3 p1 = a + n * leaveBoard;
        Vector3 p2 = b + bDir * leavePsu + n * 0.02f;
        Vector3 p3 = b;

        root = new GameObject("PowerCable_Route");
        root.transform.SetParent(sock, true);

        // kabel
        var lr = root.AddComponent<LineRenderer>();
        lr.useWorldSpace = true;
        lr.positionCount = segments + 1;
        for (int i = 0; i <= segments; i++) lr.SetPosition(i, Bezier(p0, p1, p2, p3, i / (float)segments));
        lr.widthMultiplier = cableWidth;
        lr.numCapVertices = 6;
        lr.numCornerVertices = 6;
        lr.textureMode = LineTextureMode.Stretch;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lr.receiveShadows = false;
        lr.sharedMaterial = MakeMat(new Color(0.06f, 0.06f, 0.07f, 1f));

        // colokan di kedua ujung (menghadap arah masuk ke komponen)
        MakePlug("Plug_Mobo", a + n * (plugSize * 0.5f), Quaternion.FromToRotation(Vector3.forward, n));
        MakePlug("Plug_PSU", b + bDir * (plugSize * 0.5f), Quaternion.FromToRotation(Vector3.forward, bDir));
    }

    void MakePlug(string name, Vector3 pos, Quaternion rot)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        var col = go.GetComponent<Collider>();
        if (col != null) Destroy(col);                           // tidak boleh menghalangi klik
        go.transform.SetParent(root.transform, true);
        go.transform.position = pos;
        go.transform.rotation = rot;
        go.transform.localScale = new Vector3(plugSize, plugSize * 0.7f, plugSize);
        var r = go.GetComponent<Renderer>();
        r.sharedMaterial = MakeMat(new Color(0.82f, 0.82f, 0.78f, 1f));
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    void HideOriginalModel()
    {
        GameObject inst = cableSocket.installed;
        if (inst == null) return;
        foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
        {
            if (cableMat == null && r.sharedMaterial != null) cableMat = r.sharedMaterial;
            r.enabled = false;
        }
    }

    Material MakeMat(Color c)
    {
        Material m;
        if (cableMat != null) m = new Material(cableMat);
        else
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Standard");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            m = new Material(sh);
        }
        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", null);
        if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", null);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 0f);       // pastikan tidak transparan
        return m;
    }

    static Vector3 Bezier(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t)
    {
        float u = 1f - t;
        return u * u * u * a + 3f * u * u * t * b + 3f * u * t * t * c + t * t * t * d;
    }

    static Bounds BoundsOf(GameObject go)
    {
        var rs = go != null ? go.GetComponentsInChildren<Renderer>() : new Renderer[0];
        bool any = false;
        Bounds b = new Bounds(go != null ? go.transform.position : Vector3.zero, Vector3.one * 0.1f);
        foreach (var r in rs)
        {
            if (!r.enabled || r is ParticleSystemRenderer || r is LineRenderer) continue;
            if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
        }
        return b;
    }
}
