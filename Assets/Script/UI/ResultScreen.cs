using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Result Screen baru. HUDController.ShowResult meneruskan datanya ke sini; tombolnya memanggil
// fungsi HUDController yang sudah ada (OnRestartButton, OnMainMenuButton, OnNextButton).
public class ResultScreen : MonoBehaviour
{
    public static ResultScreen I;
    public static bool IsShowing { get { return I != null && I.showing; } }

    CanvasGroup group;
    RectTransform panel;
    TMP_Text tagTxt, title, subtitle, scoreVal, timeVal, mistakeVal, bestText;
    Image[] stars = new Image[3];
    GameObject starsRow;
    Button nextBtn, peekBtn;
    TMP_Text specHead, specBody, classHead, classBody;
    GameObject pcSection;
    RectTransform buttonsRt;
    CanvasGroup peekGroup;
    HUDController hud;
    bool built, showing, peeking;

    void Awake() { I = this; }
    void OnDestroy() { if (I == this) I = null; }

    public void Show(HUDController h, bool win, string levelName, int score, int mistakes, float time,
                     int starCount, bool hasNext, string reason)
    {
        hud = h;
        Build();
        showing = true;
        Color accent = win ? UIKit.Cyan : UIKit.Pink;

        tagTxt.text = string.IsNullOrEmpty(levelName) ? "LEVEL" : levelName;
        tagTxt.color = accent;
        title.text = win ? "PC MENYALA!" : "LEVEL GAGAL";
        title.color = win ? Color.white : UIKit.Pink;
        subtitle.text = win ? "SELAMAT, LEVEL SELESAI" : (string.IsNullOrEmpty(reason) ? "" : reason.ToUpper());
        timeVal.text = Util.FormatTime(time);
        mistakeVal.text = mistakes.ToString();
        scoreVal.text = "0";

        int best = AssemblyManager.I != null ? PlayerPrefs.GetInt("best_" + AssemblyManager.I.levelId, 0) : 0;
        bestText.text = (win && best > 0) ? "SKOR TERBAIK   " + best : "";

        starsRow.SetActive(win);
        for (int i = 0; i < 3; i++)
        {
            stars[i].color = (win && i < starCount) ? UIKit.Gold : new Color(0.3f, 0.3f, 0.35f, 0.9f);
            stars[i].rectTransform.localScale = Vector3.zero;
        }
        nextBtn.gameObject.SetActive(win && hasNext);
        FillPcSummary(win);

        peeking = false;
        peekGroup.alpha = 0f; peekGroup.interactable = false; peekGroup.blocksRaycasts = false;
        // kembalikan kamera ke pandangan awal supaya PC utuh terlihat saat panel disembunyikan
        if (win && SeatedLook.I != null) SeatedLook.I.ResetView(false);

        group.interactable = true; group.blocksRaycasts = true;
        StopAllCoroutines();
        StartCoroutine(Play(score, win, starCount));
    }

    // Spesifikasi dan kemampuan PC dari komponen yang benar-benar terpasang (lihat PcProfile).
    void FillPcSummary(bool win)
    {
        var am = AssemblyManager.I;
        bool hasPc = win && am != null;
        pcSection.SetActive(hasPc);
        peekBtn.gameObject.SetActive(hasPc);
        // kalah: tidak ada ringkasan PC, jadi panel dipendekkan dan tombol dinaikkan
        panel.sizeDelta = new Vector2(1180f, hasPc ? 900f : 640f);
        UIKit.TopLeft(buttonsRt, 70f, hasPc ? 790f : 520f, 1040f, 72f);
        if (!win || am == null) return;

        PcProfile.Summary sm = am.BuildSummary();
        specHead.text = "PC RAKITANMU";
        specBody.text = string.Join("\n", sm.specLines.ToArray());

        classHead.text = sm.tier > 0 ? "KELAS  " + sm.tierName : "RINGKASAN";
        var sb = new System.Text.StringBuilder();
        foreach (var a in sm.abilities) sb.AppendLine(a);
        if (sm.abilities.Count > 0) sb.AppendLine();
        foreach (var c in sm.compatLines) sb.AppendLine(c);
        if (sm.abilities.Count > 0) sb.AppendLine("\n<alpha=#88>" + sm.note);
        classBody.text = sb.ToString();
    }

    // "LIHAT PC": sembunyikan panel agar PC rakitan dan layar monitornya terlihat; tombol HASIL atau ESC memunculkannya lagi.
    void Peek(bool on)
    {
        if (!showing || peeking == on) return;
        if (on && group.alpha < 0.99f) return;       // tunggu animasi masuk selesai
        peeking = on;
        StartCoroutine(FadeTo(group, on ? 0f : 1f, 0.25f));
        group.interactable = !on; group.blocksRaycasts = !on;
        peekGroup.interactable = on; peekGroup.blocksRaycasts = on;
        StartCoroutine(FadeTo(peekGroup, on ? 1f : 0f, 0.25f));
    }

    static IEnumerator FadeTo(CanvasGroup g, float to, float dur)
    {
        float from = g.alpha, t = 0f;
        while (t < dur)
        {
            t += Time.unscaledDeltaTime;
            g.alpha = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / dur)));
            yield return null;
        }
        g.alpha = to;
    }

    void Update()
    {
        if (peeking && Input.GetKeyDown(KeyCode.Escape)) Peek(false);
    }

    IEnumerator Play(int score, bool win, int starCount)
    {
        float t = 0f, dur = 0.45f;
        while (t < dur)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / dur));
            group.alpha = k;
            panel.localScale = Vector3.one * Mathf.Lerp(0.94f, 1f, k);
            yield return null;
        }
        group.alpha = 1f; panel.localScale = Vector3.one;

        // hitung naik skor
        t = 0f; dur = 0.9f;
        while (t < dur)
        {
            t += Time.unscaledDeltaTime;
            float k = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / dur), 3f);
            scoreVal.text = Mathf.RoundToInt(score * k).ToString();
            yield return null;
        }
        scoreVal.text = score.ToString();

        if (win)
            for (int i = 0; i < 3; i++)
            {
                float s = 0f;
                while (s < 0.25f)
                {
                    s += Time.unscaledDeltaTime;
                    float k = Mathf.Clamp01(s / 0.25f);
                    stars[i].rectTransform.localScale = Vector3.one * (k < 0.7f ? k / 0.7f * 1.25f : Mathf.Lerp(1.25f, 1f, (k - 0.7f) / 0.3f));
                    yield return null;
                }
                stars[i].rectTransform.localScale = Vector3.one;
            }
    }

    // ---------------------------------------------------------------- UI
    void Build()
    {
        if (built) return;
        built = true;
        var cv = UIKit.Overlay("MM_Result", 90, transform);
        group = cv.GetComponent<CanvasGroup>();
        group.alpha = 0f; group.interactable = false; group.blocksRaycasts = false;

        var dim = UIKit.Img(cv.transform, "Dim", new Color(UIKit.Ink.r, UIKit.Ink.g, UIKit.Ink.b, 0.74f), true);
        UIKit.Stretch(dim.rectTransform);

        panel = UIKit.Panel(cv.transform, "Panel", 0.93f);
        UIKit.Anchor(panel, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1180f, 900f));

        tagTxt = UIKit.Label(panel, "Tag", "LEVEL", 22f, UIKit.Cyan, TextAlignmentOptions.TopLeft, FontStyles.Bold, 12f, false);
        UIKit.TopLeft(tagTxt.rectTransform, 70f, 44f, 700f, 30f);
        title = UIKit.Label(panel, "Title", "PC MENYALA!", 76f, Color.white, TextAlignmentOptions.TopLeft, FontStyles.Bold, 8f, true);
        UIKit.TopLeft(title.rectTransform, 70f, 76f, 800f, 100f);
        subtitle = UIKit.Label(panel, "Subtitle", "", 24f, new Color(1f, 1f, 1f, 0.65f), TextAlignmentOptions.TopLeft, FontStyles.Normal, 6f, false);
        UIKit.TopLeft(subtitle.rectTransform, 70f, 176f, 900f, 36f);

        // bintang (berlian)
        starsRow = UIKit.Rect("Stars", panel).gameObject;
        UIKit.TopLeft((RectTransform)starsRow.transform, 860f, 90f, 250f, 60f);
        for (int i = 0; i < 3; i++)
        {
            var im = UIKit.Img(starsRow.transform, "Star" + (i + 1), UIKit.Gold);
            UIKit.TopLeft(im.rectTransform, i * 84f + 6f, 8f, 44f, 44f);
            im.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            im.rectTransform.anchoredPosition = new Vector2(i * 84f + 30f, -30f);
            im.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            stars[i] = im;
        }

        UIKit.GradLine(panel, 70f, 226f, 1040f, 2f);

        scoreVal = Stat(70f, "SKOR");
        timeVal = Stat(430f, "WAKTU");
        mistakeVal = Stat(790f, "KESALAHAN");

        bestText = UIKit.Label(panel, "Best", "", 22f, UIKit.Cyan, TextAlignmentOptions.TopLeft, FontStyles.Normal, 6f, false);
        UIKit.TopLeft(bestText.rectTransform, 70f, 372f, 700f, 34f);

        // ---- ringkasan PC rakitan (hanya saat menang)
        pcSection = UIKit.Rect("PcSection", panel).gameObject;
        var ps = (RectTransform)pcSection.transform;
        UIKit.TopLeft(ps, 0f, 416f, 1180f, 330f);
        UIKit.GradLine(ps, 70f, 0f, 1040f, 2f);
        specHead = UIKit.Label(ps, "SpecHead", "PC RAKITANMU", 20f, UIKit.Cyan, TextAlignmentOptions.TopLeft, FontStyles.Bold, 10f, false);
        UIKit.TopLeft(specHead.rectTransform, 70f, 22f, 480f, 28f);
        specBody = UIKit.Label(ps, "SpecBody", "", 19f, new Color(1f, 1f, 1f, 0.85f), TextAlignmentOptions.TopLeft, FontStyles.Normal, 1f, false);
        specBody.lineSpacing = 12f;
        UIKit.TopLeft(specBody.rectTransform, 70f, 58f, 520f, 270f);
        classHead = UIKit.Label(ps, "ClassHead", "", 20f, UIKit.Gold, TextAlignmentOptions.TopLeft, FontStyles.Bold, 8f, false);
        UIKit.TopLeft(classHead.rectTransform, 630f, 22f, 480f, 28f);
        classBody = UIKit.Label(ps, "ClassBody", "", 18f, new Color(1f, 1f, 1f, 0.78f), TextAlignmentOptions.TopLeft, FontStyles.Normal, 1f, false);
        classBody.lineSpacing = 6f;
        UIKit.TopLeft(classBody.rectTransform, 630f, 58f, 480f, 270f);

        var row = UIKit.Rect("Buttons", panel);
        buttonsRt = row;
        UIKit.TopLeft(row, 70f, 790f, 1040f, 72f);
        var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.spacing = 24f; h.childAlignment = TextAnchor.MiddleLeft;
        h.childControlWidth = true; h.childControlHeight = true;
        h.childForceExpandWidth = false; h.childForceExpandHeight = false;
        var sz = new Vector2(240f, 72f);
        UIKit.MakeButton(row, "Retry", "ULANGI", UIKit.Cyan, sz, () => { if (hud != null) hud.OnRestartButton(); }, 22f);
        UIKit.MakeButton(row, "MainMenu", "MENU UTAMA", UIKit.Pink, sz, () => { if (hud != null) hud.OnMainMenuButton(); }, 22f);
        UIKit.MakeButton(row, "ViewPc", "LIHAT PC", UIKit.Cyan, sz, () => Peek(true), 22f);
        nextBtn = UIKit.MakeButton(row, "Next", "BERIKUTNYA", UIKit.Cyan, sz, () => { if (hud != null) hud.OnNextButton(); }, 22f);

        // tombol kecil untuk kembali ke panel hasil saat mode LIHAT PC
        var pcv = UIKit.Overlay("MM_ResultPeek", 91, transform);
        peekGroup = pcv.GetComponent<CanvasGroup>();
        peekGroup.alpha = 0f; peekGroup.interactable = false; peekGroup.blocksRaycasts = false;
        peekBtn = UIKit.MakeButton(pcv.transform, "ShowResult", "HASIL", UIKit.Cyan, new Vector2(200f, 60f), () => Peek(false), 22f);
        peekBtn.GetComponent<LayoutElement>().ignoreLayout = true;
        UIKit.Anchor((RectTransform)peekBtn.transform, new Vector2(1f, 0f), new Vector2(-48f, 48f), new Vector2(200f, 60f));
    }

    TMP_Text Stat(float x, string label)
    {
        var l = UIKit.Label(panel, "L_" + label, label, 20f, UIKit.Cyan, TextAlignmentOptions.TopLeft, FontStyles.Bold, 10f, false);
        UIKit.TopLeft(l.rectTransform, x, 252f, 320f, 28f);
        var v = UIKit.Label(panel, "V_" + label, "0", 64f, Color.white, TextAlignmentOptions.TopLeft, FontStyles.Bold, 4f, true);
        UIKit.TopLeft(v.rectTransform, x, 284f, 320f, 84f);
        return v;
    }
}
