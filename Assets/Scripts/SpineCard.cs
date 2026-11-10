using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// ---------------------------------------------------------------------------
// A CHAPTER'S CARD: THE KEYS, THE NEXT CITY (10 Nov 2026; the spine: see Spine)
//
// The big checkpoints get the whole screen for a moment: the cart's first morning ("Ace's cart"), its deposit paid ("The
// keys"), the second café's lease signed ("Ace's Seattle"). A dark curtain, one picture, a title and one line of at most seven
// words; it holds until a press (after a beat, so the press that brought it up can't take it down) or its seconds, then runs
// what comes next (the reload into the café), or fades away over the game. On real time: the recap holds the world still (time
// scale 0) while it shows, and a card that opens a chapter holds it itself (holdTheWorld: the clock, the street and Ace wait;
// the pause phone stays in his pocket while the time scale is 0). Over the phone (its 60 and the pause phone's 95), under the
// pad's cursor. Made when asked for; it goes with the scene.
//
// GREYBOX: the picture is the icon sheet's (the café's front); the keys want a drawing of their own.
// ---------------------------------------------------------------------------
[DisallowMultipleComponent]
public sealed class SpineCard : MonoBehaviour
{
    public const int SortingOrder = 96;
    const float FadeSeconds = .35f, HoldBeforePress = 1.1f;

    static SpineCard current;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => current = null;

    /// <summary>A chapter's card is on screen.</summary>
    public static bool Showing => current != null;
    /// <summary>Its words now ("The keys · Ace's is yours."), or "" (labs).</summary>
    public static string Words => current != null ? current.title.text + " · " + current.line.text : "";
    /// <summary>How many cards have been shown this session (labs).</summary>
    public static int Shown { get; private set; }

    /// <summary>A lab closes the card as a press would (false with none up).</summary>
    public static bool PressForLab()
    {
        if (current == null) return false;
        current.pressed = true;
        return true;
    }

    /// <summary>
    /// Shows a card: the picture (a packed icon's sheet name), its title, one line, for at most <paramref name="seconds"/>
    /// (a press ends it sooner); then <paramref name="then"/> runs once, with the curtain still dark (a reload cuts from it);
    /// with nothing next, the card fades away. <paramref name="holdTheWorld"/>: the card opens a chapter, so it is whole from
    /// its first frame (the scene has only just come in behind it) and the game waits under it (time scale 0) until it goes.
    /// </summary>
    public static void Show(string picture, string titleWords, string lineWords, float seconds, Action then, bool holdTheWorld = false)
    {
        if (!Application.isPlaying) { then?.Invoke(); return; }
        if (current != null) current.Finish();
        var go = new GameObject("Chapter card (while playing)");
        current = go.AddComponent<SpineCard>();
        current.Build(picture, titleWords, lineWords);
        current.until = Time.unscaledTime + Mathf.Max(1.5f, seconds);
        current.then = then;
        current.whole = holdTheWorld;
        if (holdTheWorld && Time.timeScale > 0f)
        {
            current.heldScale = Time.timeScale;
            Time.timeScale = 0f;
        }
        if (holdTheWorld) current.group.alpha = 1f;
        Shown++;
        Sfx.Play2D("intro.sting", .9f);
    }

    CanvasGroup group;
    TMP_Text title, line, hint;
    float shownAt, until, away;
    // heldScale: the time scale this card took to 0 (0: it took none). whole: no fade in. stays: the curtain keeps its dark
    // after what comes next has run (a reload takes it away with the scene).
    float heldScale;
    bool pressed, done, whole, stays;
    Action then;

    void Build(string picture, string titleWords, string lineWords)
    {
        Canvas canvas = UiSkin.ScreenCanvas("Chapter card canvas", transform, SortingOrder, true);
        var root = (RectTransform)canvas.transform;
        var curtain = new GameObject("Curtain", typeof(RectTransform)).GetComponent<RectTransform>();
        curtain.SetParent(root, false);
        curtain.anchorMin = Vector2.zero; curtain.anchorMax = Vector2.one; curtain.offsetMin = curtain.offsetMax = Vector2.zero;
        Image dark = curtain.gameObject.AddComponent<Image>();
        dark.color = new Color(.07f, .06f, .05f, 1f);   // whole: at .96 the phone behind showed through it at a quarter of its light (linear blending)
        dark.raycastTarget = true;   // nothing under it takes a click meanwhile
        group = curtain.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;

        Sprite drawn = NoteIcons.SpriteOf(picture);
        if (drawn != null)
        {
            var box = new GameObject("Picture", typeof(RectTransform)).GetComponent<RectTransform>();
            box.SetParent(curtain, false);
            box.anchorMin = box.anchorMax = new Vector2(.5f, .5f);
            box.pivot = new Vector2(.5f, .5f);
            box.anchoredPosition = new Vector2(0f, 150f);
            box.sizeDelta = new Vector2(220f, 220f);
            Image image = box.gameObject.AddComponent<Image>();
            image.sprite = drawn;
            image.preserveAspect = true;
            image.raycastTarget = false;
        }
        title = UiSkin.Text("Title", curtain, 72f, UiSkin.Gold, TextAlignmentOptions.Center, FontStyles.Bold);
        Centre(title.rectTransform, -20f, 1400f, 90f);
        title.text = titleWords ?? "";
        line = UiSkin.Text("Line", curtain, 34f, UiSkin.BandText, TextAlignmentOptions.Center, FontStyles.Bold);
        Centre(line.rectTransform, -100f, 1400f, 48f);
        line.text = lineWords ?? "";
        hint = UiSkin.Text("Press", curtain, 24f, UiSkin.BandFaint, TextAlignmentOptions.Center, FontStyles.Bold);
        Centre(hint.rectTransform, -190f, 900f, 34f);
        hint.text = "";
        shownAt = Time.unscaledTime;
    }

    static void Centre(RectTransform rect, float y, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
        rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition = new Vector2(0f, y);
        rect.sizeDelta = new Vector2(width, height);
    }

    void Update()
    {
        if (done)
        {
            // Nothing came next: the card fades away over the game, which is already running again.
            if (stays) return;
            away += Time.unscaledDeltaTime;
            group.alpha = 1f - Mathf.Clamp01(away / FadeSeconds);
            if (away >= FadeSeconds) Destroy(gameObject);
            return;
        }
        float t = Time.unscaledTime - shownAt;
        group.alpha = whole ? 1f : Mathf.Clamp01(t / FadeSeconds);
        if (t > HoldBeforePress)
        {
            if (hint.text.Length == 0) hint.text = PadInput.UsingPad ? PadInput.Label(PadButton.South) + " Continue" : "Press any key";
            if (AnyPress()) pressed = true;
        }
        if (pressed && t > HoldBeforePress || Time.unscaledTime >= until) Finish();
    }

    // The world is given back, and what comes next runs once, under the dark (the curtain then stays: the scene's reload takes
    // it away with everything else); a card with nothing next fades away (Update).
    void Finish()
    {
        if (done) return;
        done = true;
        GiveTheWorldBack();
        Action next = then;
        then = null;
        if (current == this) current = null;
        if (next == null) return;
        stays = true;
        try { next(); }
        catch (Exception e) { Debug.LogError("[Spine] After a chapter's card: " + e); Destroy(gameObject); }
    }

    void GiveTheWorldBack()
    {
        if (heldScale <= 0f) return;
        if (Time.timeScale <= 0f) Time.timeScale = heldScale;   // only if nothing else has set it going since
        heldScale = 0f;
    }

    void OnDestroy()
    {
        GiveTheWorldBack();
        if (current == this) current = null;
    }

    static bool AnyPress()
    {
        Keyboard kb = Keyboard.current;
        if (kb != null && kb.anyKey.wasPressedThisFrame) return true;
        Mouse mouse = Mouse.current;
        if (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame)) return true;
        return PadInput.Pressed(PadButton.South) || PadInput.Pressed(PadButton.East) || PadInput.Pressed(PadButton.Start);
    }
}
