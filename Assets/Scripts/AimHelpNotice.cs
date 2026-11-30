using TMPro;
using UnityEngine;

// ---------------------------------------------------------------------------
// THE ONE-TIME AIM HELP LINE (Round 1, 1 Nov 2026; his D1: "... and a one-time 'Aim help: Light. Change it in Settings.'")
//
// "Bro, I'm a hater with these aim helpers, bro" (N173, 41:32). The help stays on by default (Light: his girlfriend's hands
// said "Better? Yeah." with it on, 19 Oct), so a hater has to be told, once, that it is on and where it goes off. The first time a
// pad is in use while a day is running (the title screen, the morning's intro, the pause and the recap aside), one line in the
// café's controls-strip look sits at the bottom middle, above the strip, for five seconds, then fades: "Aim help: Light. Change
// it in Settings." (its level as it stands; nothing when the help is off: nothing to tell). Said once per machine, kept with
// the settings (PlayerPrefs, ToldKey: the settings' store, as AimAssist keeps its switch and GameSettings its one-time reset
// of 19 Oct). A LAB NEVER WRITES IT: in a lab session (CafeLab.Active) the line counts as told unless the lab asks for it
// (ForgetForLab), and then it is remembered for that Play session only, so his own first-time line is his.
//
// Built in code on its own screen canvas (nothing in the scene changes), made by PlayerInteractor while playing (Ensure).
// ---------------------------------------------------------------------------
[DefaultExecutionOrder(920)]
public sealed class AimHelpNotice : MonoBehaviour
{
    /// <summary>Kept with the settings once the line has been said (1): never said again on this machine.</summary>
    public const string ToldKey = "FixitFidget.AimHelp.Told";
    /// <summary>How long the line stays, seconds (its last 0.6 s a fade).</summary>
    public const float Seconds = 5f;
    const float FadeSeconds = .6f;
    // The controls strip's look (ShopUI: 26 px semibold on the dark rounded plate), one strip's height above it.
    const float Size = 26f, Height = 34f, Bottom = 72f, PadX = 18f, PadY = 7f;

    static AimHelpNotice instance;
    static bool toldInLab = true;   // a lab's own first-time line only when it asks (ForgetForLab)

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        instance = null;
        toldInLab = true;
    }

    /// <summary>The line's words for the help as it stands.</summary>
    public static string Words(AimHelpLevel level) => $"Aim help: {level}. Change it in Settings.";

    /// <summary>Whether the line has been said (kept with the settings; in a lab, this Play session's own memory).</summary>
    public static bool Told => CafeLab.Active ? toldInLab : PlayerPrefs.GetInt(ToldKey, 0) == 1;

    /// <summary>For a lab: the line is to be said again (this Play session only; his settings are never touched).</summary>
    public static void ForgetForLab()
    {
        if (!CafeLab.Active) return;
        toldInLab = false;
        if (instance != null) instance.Hide();
    }

    /// <summary>
    /// A new game forgets that the line was said (29 Nov 2026; as FloorMarker.ForgetTaught and RefillGuide.ForgetTaught: New Game
    /// is the one moment a one-time lesson starts again, Continue keeps the memory). The line is then said again the first time
    /// a pad is in use while a day runs. Never in a lab (a lab session's memory is its own; his settings are never touched).
    /// </summary>
    public static void ForgetTaught()
    {
        if (CafeLab.Active) return;
        PlayerPrefs.DeleteKey(ToldKey);
        PlayerPrefs.Save();
    }

    /// <summary>The line is on the screen now (labs), and its words.</summary>
    public static bool Showing => instance != null && instance.shownAt >= 0f;
    public static string Text => Showing ? instance.words.text : "";

    /// <summary>The notice exists while playing (PlayerInteractor makes it; harmless to call twice).</summary>
    public static AimHelpNotice Ensure()
    {
        if (!Application.isPlaying) return null;
        if (instance != null) return instance;
        var go = new GameObject("Aim help notice (while playing)");
        instance = go.AddComponent<AimHelpNotice>();
        return instance;
    }

    Canvas canvas;
    RectTransform plate;
    TextMeshProUGUI words;
    CanvasGroup group;
    float shownAt = -1f;

    void Awake()
    {
        if (instance != null && instance != this) { Destroy(gameObject); return; }
        instance = this;
        canvas = UiSkin.ScreenCanvas("Aim help notice (screen)", transform, 13, hud: true);
        plate = new GameObject("Plate", typeof(RectTransform)).GetComponent<RectTransform>();
        plate.SetParent(canvas.transform, false);
        plate.anchorMin = plate.anchorMax = new Vector2(.5f, 0f);
        plate.pivot = new Vector2(.5f, 0f);
        plate.anchoredPosition = new Vector2(0f, Bottom - PadY);
        UiSkin.Paint(plate, UiSkin.Band, UiSkin.Radius);
        words = UiSkin.Text("Words", plate, Size, UiSkin.BandText, TextAlignmentOptions.Center, UiSkin.SemiBold);
        RectTransform r = words.rectTransform;
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
        words.textWrappingMode = TextWrappingModes.NoWrap;
        group = plate.gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;
        plate.gameObject.SetActive(false);
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    void Update()
    {
        if (shownAt >= 0f)
        {
            float age = Time.unscaledTime - shownAt;
            if (age >= Seconds) { Hide(); return; }
            group.alpha = age > Seconds - FadeSeconds ? Mathf.InverseLerp(Seconds, Seconds - FadeSeconds, age) : 1f;
            return;
        }
        if (Told || !PadInput.UsingPad || !AimAssist.Enabled || !DayRunning) return;
        Show(Words(AimAssist.Level));
        MarkTold();
    }

    // A day is being played: open, not over, not paused, no title or morning or recap over it, and not the night.
    static bool DayRunning =>
        DayClock.Instance != null && DayClock.Instance.IsOpen && !DayClock.Instance.DayOver && Time.timeScale > 0f
        && !TitleScreen.Up && !DayIntro.Playing && !PausePhone.Paused && !RecapUI.Showing
        && !(NightWalk.Instance != null && NightWalk.Instance.Active);

    void Show(string line)
    {
        words.text = line;
        float width = words.GetPreferredValues(line, 4000f, 0f).x;
        plate.sizeDelta = new Vector2(Mathf.Ceil(width) + PadX * 2f, Height + PadY * 2f);
        group.alpha = 1f;
        plate.gameObject.SetActive(true);
        shownAt = Time.unscaledTime;
    }

    void Hide()
    {
        shownAt = -1f;
        if (plate != null && plate.gameObject.activeSelf) plate.gameObject.SetActive(false);
    }

    static void MarkTold()
    {
        if (CafeLab.Active) { toldInLab = true; return; }   // never his settings from a lab
        PlayerPrefs.SetInt(ToldKey, 1);
        PlayerPrefs.Save();
    }
}
