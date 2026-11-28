using UnityEngine;

[CreateAssetMenu(fileName = "PD_New", menuName = "RakitPC/Part Data")]
public class PartData : ScriptableObject
{
    public PartType type;
    public string displayName;
    [TextArea(2, 4)] public string description;
    [TextArea(2, 6)] public string specs;   // baris 1 tampil di kartu, semua baris di info
    public Sprite icon;
    public GameObject prefab;
    public int copies = 1;                  // RAM Advance = 2

    // ---- Data tambahan: dipakai ringkasan PC, cek kompatibilitas, dan layar monitor ----
    // Tidak dipakai oleh logika perakitan, skor, atau level. Boleh dikosongkan.
    [Header("Data kelas dan kompatibilitas (opsional)")]
    [Range(0, 3)] public int perfTier;      // 0 = tidak dinilai, 1 = entry, 2 = menengah, 3 = tinggi (diisi untuk CPU dan GPU)
    public string socket;                   // contoh LGA1700 (diisi untuk CPU, Motherboard, Cooler)
    public int watts;                       // CPU/GPU = kebutuhan daya, PSU = kapasitas, Cooler = kemampuan pendingin (W)
}
