using TMPro;
using UnityEngine;
using UnityEngine.UI;

// ---------------------------------------------------------------------------
// THE HOLD'S RING (1 Nov 2026; his playtest, verify q1)
//
// An accidental ✕ on "Let me focus" at 03:47 of Day 1, while he carried Grace's camera and mashed ✕ for "Set down", silenced
// her stories into Day 2's "You need quiet" (StorytellerRun: Quiet is remembered). Now that prompt takes a hold
// (PlayerInteractor.TrackHold, FocusHoldSeconds), and this is the hold made visible: a gold ring that fills clockwise while
// ✕ / E stays down, and goes the moment it is let go or the hold takes.
//
//   HoldRing.OnPrompt(whose, fill)   a hold on anything: the ring round the prompt's own button at the bottom, fill 0 to 1
//   HoldRing.Hide()                  gone
//
// Drawn the way the drinks machine draws its pour ring (BeverageStation.RingSprite: a faint track under a gold ring that
// fills), the same size at any zoom. Built in code on its own screen canvas, sorted with the juice badges (76), hidden with the
// recap: nothing in the scene changes and no asset is added.
//
// NEVER BESIDE THE PERSON (8 Nov 2026, after run 1; Round 6 fix C2; the director's §6: "a ring fills beside Grace's head during
// 'Hold to ask Grace for quiet' ... a ring on a person is the first thing on his 7 Nov list"; his words: "we literally are doing a
// highlighted circle on everything and it looks so sooo ugly"). Until then a hold on a person drew this ring beside their head
// (Show, pinned the way the barks are). A person's hold fills a ring round the button the prompt already shows ("[E] Hold to ask
// Grace for quiet"): the button the player is holding is the one that fills, nothing is drawn on or by the person, and the
// prompt's glyph is found where TextMesh Pro drew it (ShopUI.TryGetPromptGlyph). Where the line shows no button, nothing is drawn:
// the hold still works.
//
// NOR ON THE THING (8 Nov 2026, after run 2; Round 6 fix C3; the director's §7 item 4: "The table wipe's hold ring, drawn on the
// table ... a grey ring about 50 px across with an orange arc, under the badge: two circles on one table. The prompt's own A has no
// ring, unlike Grace's hold"). Every other hold still drew this ring on the thing itself (ShowAt: the table's middle, the drinks
// machine's tray, paddle or stack). Grace's hold round the button was a Match, so every hold is that now: the table's ("Hold to wipe
// the table"), and the drinks machine's (its holds show their words in the machine's own line at the bottom, BeverageStation's,
// where the café's prompt line steps aside for it: the ring goes round that line's button, found the same way, ShopUI.TryGetGlyph).
// ShowAt and its point in the world are gone: the only ring left anywhere is the one round the button.
// ---------------------------------------------------------------------------
[DefaultExecutionOrder(915)]
public sealed class HoldRing : MonoBehaviour
{
    // Round the prompt's button: the ring this many times the glyph's side, so the ring sprite's hole (72 % of it) clears a key
    // cap's rounded corners (the cap fills its cell; corners about 16 % of its side) and a pad's round button with room.
    const float RoundTheButton = 1.8f;

    static HoldRing instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => instance = null;

    Canvas canvas;
    RectTransform badge;
    Image track, fill;
    Transform whose;
    bool onPrompt, drawn;
    float amount;
    ShopUI shop;
    float shopSearched = -10f;
    Rect glyphOnScreen, ringOnScreen;
    // 8 Nov 2026 (fix C3): the drinks machine whose line was last read, and that line (found by its words: see MachineLine).
    BeverageStation machine;
    TMP_Text machineLine;

    /// <summary>
    /// A hold on <paramref name="thing"/> ("Hold to ask Grace for quiet", "Hold to wipe the table", "Hold to put the cup back"),
    /// <paramref name="progress"/> of the way round (0 hides it): the ring round the prompt's own button at the bottom of the screen
    /// (8 Nov 2026: a person's since run 1, every hold's since run 2), never on the thing or beside a person.
    /// </summary>
    public static void OnPrompt(Transform thing, float progress)
    {
        if (!Application.isPlaying) return;
        if (progress <= 0f) { Hide(); return; }
        Ensure();
        instance.whose = thing;
        instance.onPrompt = true;
        instance.amount = Mathf.Clamp01(progress);
    }

    static void Ensure()
    {
        if (instance != null) return;
        var go = new GameObject("Hold ring (while playing)");
        instance = go.AddComponent<HoldRing>();
    }

    public static void Hide()
    {
        if (instance == null) return;
        instance.whose = null;
        instance.onPrompt = false;
        instance.amount = 0f;
    }

    /// <summary>For the labs: how full the ring is now (0 when hidden).</summary>
    public static float Fill => instance != null && instance.onPrompt ? instance.amount : 0f;
    /// <summary>For the labs: whose head the ring stands beside. Since 8 Nov 2026 it never stands beside a head: always null.</summary>
    public static Transform Who => null;
    /// <summary>For the labs (8 Nov 2026): whose hold the ring round the prompt's button shows (the person's, the table's, the machine
    /// part's), or null.</summary>
    public static Transform For => instance != null && instance.onPrompt ? instance.whose : null;
    /// <summary>For the labs (8 Nov 2026): the ring is round the prompt's button now, drawn this frame.</summary>
    public static bool OnThePrompt => instance != null && instance.onPrompt && instance.drawn;
    /// <summary>For the labs (8 Nov 2026): the prompt's button as found, and the ring as drawn round it (screen pixels from the bottom
    /// left), while the ring is on the prompt.</summary>
    public static Rect Glyph => OnThePrompt ? instance.glyphOnScreen : Rect.zero;
    public static Rect OnScreen => instance != null && instance.drawn ? instance.ringOnScreen : Rect.zero;

    void Awake()
    {
        if (instance != null && instance != this) { Destroy(gameObject); return; }
        instance = this;
        Build();
    }

    void OnEnable() => Canvas.willRenderCanvases += Place;
    void OnDisable() => Canvas.willRenderCanvases -= Place;

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    void Build()
    {
        canvas = UiSkin.ScreenCanvas("Hold ring (screen)", transform, 76, hud: true);
        badge = new GameObject("Ring", typeof(RectTransform)).GetComponent<RectTransform>();
        badge.SetParent(canvas.transform, false);
        badge.anchorMin = badge.anchorMax = Vector2.zero;
        badge.pivot = new Vector2(.5f, .5f);
        Sprite sprite = BeverageStation.RingSprite();
        track = Layer("Track", sprite, UiSkin.Band);
        fill = Layer("Fill", sprite, UiSkin.Gold);
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Radial360;
        fill.fillOrigin = (int)Image.Origin360.Top;
        fill.fillClockwise = true;
        fill.fillAmount = 0f;
        badge.gameObject.SetActive(false);
    }

    Image Layer(string name, Sprite sprite, Color colour)
    {
        var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        RectTransform r = image.rectTransform;
        r.SetParent(badge, false);
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
        image.sprite = sprite;
        image.type = Image.Type.Simple;
        image.preserveAspect = true;
        image.color = colour;
        image.raycastTarget = false;
        return image;
    }

    // Just before the canvases are drawn, after every camera has moved this frame (as the barks and the juice do).
    void Place()
    {
        if (canvas == null) return;
        bool on = onPrompt && amount > 0f && !RecapUI.Showing;
        float scale = canvas.scaleFactor > 0f ? canvas.scaleFactor : 1f;
        if (on)
        {
            // Round the prompt's own button, where TextMesh Pro drew it: the café's line (the first icon after the caption's line),
            // or, while the drinks machine's own line stands in its place (BeverageStation.LineUp), that line's first icon.
            if (shop == null && Time.unscaledTime - shopSearched > 1f)
            {
                shopSearched = Time.unscaledTime;
                shop = FindAnyObjectByType<ShopUI>();
            }
            Rect glyph = default;
            bool found = shop != null && shop.TryGetPromptGlyph(out glyph);
            if (!found && BeverageStation.LineUp)
            {
                TMP_Text line = MachineLine();
                found = line != null && ShopUI.TryGetGlyph(line, 0, out glyph);
            }
            if (!found) on = false;   // no button on the line: nothing drawn (never on the thing, never beside the person)
            else
            {
                glyphOnScreen = glyph;
                float side = Mathf.Max(glyph.width, glyph.height) * RoundTheButton;
                badge.sizeDelta = new Vector2(side / scale, side / scale);
                badge.anchoredPosition = glyph.center / scale;
                fill.fillAmount = amount;
                ringOnScreen = new Rect(glyph.center.x - side * .5f, glyph.center.y - side * .5f, side, side);
            }
        }
        drawn = on;
        if (badge.gameObject.activeSelf != on) badge.gameObject.SetActive(on);
    }

    // The drinks machine's own line (8 Nov 2026, fix C3): the hold's machine (the thing held is one of its parts), else the one in the
    // scene; its line is the text that reads what the machine says it reads (BeverageStation.ActionText), found once a change of words
    // and kept. The machine is Round 2's: nothing of it is changed here, it is only read.
    TMP_Text MachineLine()
    {
        BeverageStation station = whose != null ? whose.GetComponentInParent<BeverageStation>() : null;
        if (station == null) station = machine != null ? machine : FindAnyObjectByType<BeverageStation>();
        if (station == null) return null;
        string words = station.ActionText;
        if (string.IsNullOrEmpty(words)) return null;
        if (station == machine && machineLine != null && machineLine.text == words) return machineLine;
        machine = station;
        machineLine = null;
        foreach (TMP_Text text in station.GetComponentsInChildren<TMP_Text>(true))
            if (text != null && text.isActiveAndEnabled && text.text == words) { machineLine = text; break; }
        return machineLine;
    }
}
