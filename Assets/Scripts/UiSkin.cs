using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// ---------------------------------------------------------------------------
// ONE UI SKIN (playtest 3, session 3, 7 Oct 2026; claude/playtest-3-sessions-2-6-plan.md §3.1)
//
// Mansoor's playtest: "the UI isn't game-ready". Every screen had grown its own look: seven pasted copies of the "find a
// font" code, four different text shadows, palettes copied across ten files, three different rounded-corner sprites.
// This is the one family they all draw from now:
//
//   Colours   the recap phone's (its cream screen, its white cards, its dark ink, its warm accent and gold), plus the brand
//             green from the style guide (#2E7D5B, used nowhere in the UI until now): money, OPEN, the day's progress.
//             Text over the café (barks, subtitles, tooltips, the night's notes) sits on Band, the phone's ink, see-through.
//   Font      UiSkin.Font. One swap point: a TextMesh Pro font asset at Resources/UI/UI font, if there is one (the font
//             Mansoor picks goes there); otherwise the HUD's own lettering, as before; otherwise TextMesh Pro's default.
//   Shadow    UiSkin.Shadowed(text): one soft dark underlay, on one material shared by every text that uses it (it used
//             to be a material per screen). For text drawn over the world; text on a card needs none.
//   Corners   one rounded sprite (the phone's: a 96 px square, its corner 40 px) that draws any radius by its pixels-per-
//             unit (Round). Radius is the HUD's cards and bands; the phone keeps its own sizes for its own parts.
//   Drop      UiSkin.DropShadow(card): one soft shadow under a card, a sibling drawn first.
//
// Everything here is made in code while playing, once, and never saved: nothing in the scene or the project changes.
// No screen's drawing order changes either (the checks rely on it: the night's notebook 40, the straight face 45, the
// counter phone 55, the recap phone 60, the juice 75, her mark 76, the barks and the circuit 80, the night's card 90, the
// pad's cursor 5000); the new HUD corners draw at 2, under all of them, and the phone by day at 95, over all but the cursor.
//
// THE READING SET (7 Nov 2026, Round 5; his D8 A of 1 Nov: "a dyslexia-friendly text toggle in Settings (font and spacing),
// the BDA guide's numbers as the default"; his girlfriend is dyslexic and reads every line on a PlayStation pad). Overcooked!
// All You Can Eat added the same: "you can select dyslexia-friendly text for all dialogue boxes". So it is the dialogue's: the
// conversation's panel (ConversationUI) and the plates over people's heads (Barks), where a whole sentence has to be read;
// the HUD's labels keep the skin's own lettering. With GameSettings.DyslexiaText on, Reading(text, bold) gives a text:
//   Font      Open Sans (SemiBold as its body, Bold as its bold weight), SIL OFL 1.1, at Resources/UI/Reading/ (OFL.txt beside
//             it). Plain, open, evenly spaced: the British Dyslexia Association's style guide asks for "a plain, evenly spaced
//             sans serif font" (Arial, Comic Sans, Verdana, Tahoma, Century Gothic, Trebuchet; its 2018 edition adds Calibri and
//             Open Sans), and Open Sans is the one of those we may ship. Made while playing from the .ttf (a dynamic SDF font,
//             no editor step), the skin's own font as its fallback for any sign Open Sans lacks (the ► of a lit reply).
//   Spacing   the guide's numbers, measured on Open Sans itself (fontTools, its 26 lowercase letters): "inter-letter spacing ...
//             ideally around 35% of the average letter width" (SemiBold's letters are 0.455 em wide on average and sit 0.090 em
//             apart: +0.070 em, TextMesh Pro's character spacing 7); "inter-word spacing should be at least 3.5 times the
//             inter-letter spacing" (+0.069 em more on each space: word spacing 7); "line spacing of 1.5" (its line box is 1.362
//             em: +0.138 em, line spacing 14). Bold's letters are wider: 8.5, 8 and 14.
//   The rest of the guide is already the skin's: left-aligned and ragged (the panel), bold not italics, no block capitals,
//   dark writing on a light ground or light on the dark band, never pure white on pure black.
// Off, Reading puts the skin's own font back with no added spacing, so the toggle works both ways while a line is up.
// ---------------------------------------------------------------------------
public static class UiSkin
{
    static Color Hex(int rgb, float alpha = 1f) =>
        new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, alpha);

    // ------------------------------------------------------------------ the colours

    /// <summary>The phone's screen: the HUD's paper (tabs, the sign's face, cards over the café).</summary>
    public static readonly Color Paper = Hex(0xf7f3ee);
    /// <summary>A card on the paper.</summary>
    public static readonly Color Card = Color.white;
    /// <summary>Dark writing, and dark cards (the day's takings on the phone).</summary>
    public static readonly Color Ink = Hex(0x1f1b17);
    public static readonly Color InkSoft = Hex(0x6b645c);
    public static readonly Color InkFaint = Hex(0xa39b91);
    /// <summary>A rule across a card; a track under a bar.</summary>
    public static readonly Color Rule = Hex(0xece6de);
    public static readonly Color Track = Hex(0xefe9e1);

    /// <summary>The brand green (the style guide's): money, OPEN, the day so far.</summary>
    public static readonly Color Brand = Hex(0x2e7d5b);
    /// <summary>The brand green lightened for the dark: a key's letters over the café, a glow.</summary>
    public static readonly Color BrandBright = Hex(0x7fd3a8);
    public static readonly Color BrandSoft = Hex(0xdcefe1);
    /// <summary>The brand green darkened: a bill's edge, a pressed button.</summary>
    public static readonly Color BrandDeep = Hex(0x1f5a41);

    /// <summary>The phone's warm accent: low stock, losing patience.</summary>
    public static readonly Color Accent = Hex(0xc9702d);
    public static readonly Color AccentSoft = Hex(0xf6e3d3);
    /// <summary>Gold: stars, last orders.</summary>
    public static readonly Color Gold = Hex(0xf2a61f);
    public static readonly Color GoldSoft = Hex(0xfdebd0);
    public static readonly Color GoldInk = Hex(0xa8620f);
    public static readonly Color Red = Hex(0xb8483c);
    public static readonly Color RedSoft = Hex(0xf6d9d4);

    /// <summary>The band behind text over the café: the phone's ink, see-through.</summary>
    public static readonly Color Band = Hex(0x1f1b17, .86f);
    /// <summary>Writing on the band (the phone's text on its dark card).</summary>
    public static readonly Color BandText = Hex(0xf7efe6);
    public static readonly Color BandFaint = Hex(0xcbbfb2);
    public static readonly Color BandLine = Hex(0x3a332d);

    /// <summary>"#RRGGBB" for rich text.</summary>
    public static string HexOf(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c);

    // ------------------------------------------------------------------ the sizes (reference pixels, 1920 x 1080)

    /// <summary>The HUD's corner radius: cards, bands, chips.</summary>
    public const float Radius = 12f;
    /// <summary>The space kept clear at the screen's edges by the HUD's corners.</summary>
    public const float Margin = 24f;

    // ------------------------------------------------------------------ the HUD's size (15 Nov 2026: the UI pass)
    //
    // His note (15 Nov, 02:05): "i like it, it just overall feels big ... i do want it to look like a game ui, like how most
    // games do it". Measured on games that sold, on their own 1080p screenshots (claude/ui-pass-2026-11-15-proposal.md): the
    // pieces that are always up covered 11% of the screen, where Supermarket Simulator's cover about 4%, PowerWash Simulator's
    // 5%, Dave the Diver's service 7 to 9% and Fields of Mistria's 9%. So the HUD is one scale smaller (about 8% at Medium),
    // and the player picks the scale (Settings › Picture: Small, Medium, Large; Stardew Valley's UI scale and Overcooked! All
    // You Can Eat's scalable UI are the pattern). The scale is the canvas's own: a HUD canvas's reference resolution is
    // 1920 x 1080 divided by UiScale, so every piece and its words come out UiScale times the size they are written at, hung
    // from the same corners, and nothing in a piece's own layout changes. Sizes in the HUD's files are canvas units ("at
    // Large": the boxes are the size the game's were before the pass). Two rules sit on top:
    //   * What people SAY is one size everywhere (Speech): the hits' dialogue capitals are 21 to 40 px tall at 1080p and the
    //     panel's were 17 (the plates' 20), so the panel came up to the plates, not the plates down.
    //   * Nothing on the HUD is under 22 px at Medium (Hud(): the 26 Oct 2026 readability floor, the HUD lab's 21.5): a label
    //     written smaller is drawn at Label units, so the pieces shrink and the smallest words in them stop. The floor is in
    //     canvas units, so Small is Medium shrunk whole (labels 19.8 px there, over Xbox's 18 px for a PC) and Large is
    //     Medium grown whole (labels 26 px): one layout at three sizes.

    /// <summary>The three sizes' scales (GameSettings.UiSize): Large is the size before 15 Nov 2026.</summary>
    public const float SmallScale = .76f, MediumScale = .86f, LargeScale = 1f;

    /// <summary>The scale every HUD canvas is drawn at now.</summary>
    public static float UiScale => GameSettings.UiSize switch
    {
        UiSizeMode.Small => SmallScale,
        UiSizeMode.Large => LargeScale,
        _ => MediumScale,
    };

    /// <summary>What people say, on the plates over their heads and in the panel alike: 30 px to the em at Medium on a 1080p
    /// screen (35 at Large, 27 at Small). Sentences in the font's semibold; names in its bold.</summary>
    public const float Speech = 35f;
    /// <summary>A speaker's name over their line: 26 px at Medium.</summary>
    public const float SpeechName = 30f;
    /// <summary>The keys' line under what is said: 22 px at Medium.</summary>
    public const float SpeechKeys = 26f;

    static readonly List<CanvasScaler> hudScalers = new();

    /// <summary>Makes a canvas one of the HUD's: it is drawn at UiScale from now on, and follows the setting as it changes.
    /// For the scene's own canvas (ShopUI) and any other not made by ScreenCanvas.</summary>
    public static void HudCanvas(Canvas canvas)
    {
        if (canvas == null) return;
        var scaler = canvas.rootCanvas.GetComponent<CanvasScaler>();
        if (scaler == null) return;
        if (!hudScalers.Contains(scaler)) hudScalers.Add(scaler);
        Scale(scaler);
    }

    /// <summary>The setting changed (GameSettings.UiSize): every HUD canvas takes the new scale at once.</summary>
    public static void ApplyUiScale()
    {
        for (int i = hudScalers.Count - 1; i >= 0; i--)
        {
            if (hudScalers[i] == null) { hudScalers.RemoveAt(i); continue; }
            Scale(hudScalers[i]);
        }
        // (No Canvas.ForceUpdateCanvases here: each canvas's scaler takes the new size on its own next frame. 15 Nov 2026: the
        // first lab to change the size mid-session hung his editor right after; whatever the cause, nothing is forced now.)
    }

    static void Scale(CanvasScaler scaler)
    {
        float s = Mathf.Max(.5f, UiScale);
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f / s, 1080f / s);
        scaler.matchWidthOrHeight = .5f;
    }

    /// <summary>How many screen pixels one canvas unit of a HUD canvas is on a 16:9 screen 1080 high, at the size chosen now
    /// (the checks' measure: a text of size t is t x this many pixels to the em there).</summary>
    public static float PixelsPerUnitAt1080 => UiScale;

    /// <summary>The HUD's smallest words, canvas units: 22.4 px to the em at Medium on a 1080p screen (19.8 at Small, 26 at Large).</summary>
    public const float Label = 26f;

    /// <summary>A HUD text's size, canvas units: as written, or Label when written smaller (see the header above).</summary>
    public static float Hud(float written) => written < Label ? Label : written;

    /// <summary>The same for a text that sizes itself to fit (TextMesh Pro's auto size): its range, never under Label.</summary>
    public static void HudAuto(TMP_Text text, float min, float max)
    {
        if (text == null) return;
        text.enableAutoSizing = true;
        text.fontSizeMin = Hud(min);
        text.fontSizeMax = Mathf.Max(Hud(max), text.fontSizeMin);
    }

    // ------------------------------------------------------------------ every line whole (16 Nov 2026, round 1)
    //
    // The ledger's hole 2: "Dirty lens and …", "Hot Chocolate…", "Coffee…" (the café's very first ticket). The UI pass raised
    // the tickets' words from 24 to Label (26) and their boxes stayed as they were, so the fault's box (54 tall) no longer held
    // its two lines (57.4 at 26 in the UI font: Baloo 2's line box, UiFontSteps, is 1.117 em with 1.149 em between lines, less
    // the words' -6), and TextMesh Pro's ellipsis cut the first line short; the narrow docket's name box (28) was shorter than
    // one line (29.0), so its name drew nothing at all. The lead's rule since: a label never shows "…". Its words fit as they
    // are; else they wrap inside their own box; else they step down to LabelFit; and only then does their box grow (or, past
    // the most room a piece has, they are absent and its pictures carry it). FitWhole is the measure, TextMesh Pro's own.

    /// <summary>
    /// The least a HUD label steps down to so that its words stay whole (16 Nov 2026, round 1): 25 canvas units, 21.5 px at
    /// Medium on a 1080p screen, the HUD lab's own floor for every HUD word (HudLabCheck.FloorPx), one step under Label. Never
    /// under the smallest words the HUD already draws (the quest chip's longest steps, 21). Words still too long at it get more
    /// room instead (a ticket grows).
    /// </summary>
    public const float LabelFit = 25f;

    /// <summary>
    /// EVERY LINE WHOLE (16 Nov 2026, round 1): the largest size from <paramref name="most"/> down to <paramref name="least"/>,
    /// half a unit at a time, at which <paramref name="words"/> sit whole in a box <paramref name="width"/> x
    /// <paramref name="height"/> as <paramref name="text"/> lays them out (its font, style, spacing and wrapping, measured by
    /// TextMesh Pro itself: GetPreferredValues), with no word broken across two lines. True when they fit; false when they don't
    /// even at <paramref name="least"/>, and then <paramref name="need"/> is the box they want at that size (else the box
    /// itself). The text is left at the size found (<paramref name="least"/> when none fits) and holding <paramref name="words"/>.
    /// </summary>
    public static bool FitWhole(TMP_Text text, string words, float width, float height, float most, float least, out Vector2 need)
    {
        need = new Vector2(width, height);
        if (text == null) return true;
        words = words ?? "";
        if (text.text != words) text.text = words;
        least = Mathf.Min(least, most);
        if (text.enableAutoSizing) text.enableAutoSizing = false;
        if (words.Trim().Length == 0)
        {
            if (!Mathf.Approximately(text.fontSize, most)) text.fontSize = most;
            return true;
        }
        bool wraps = text.textWrappingMode != TextWrappingModes.NoWrap && text.textWrappingMode != TextWrappingModes.PreserveWhitespaceNoWrap;
        for (float size = most; ; size = Mathf.Max(least, size - .5f))
        {
            if (!Mathf.Approximately(text.fontSize, size)) text.fontSize = size;
            // The words themselves are measured last: TextMesh Pro keeps the last string it measured as the one it would draw
            // on a redraw that doesn't parse again (Barks measures its line last for the same reason).
            float widest = wraps ? LongestWord(text, words) : 0f;
            // .x is the widest line unwrapped, .y the height wrapped at the box's width (TextMesh Pro's preferred values).
            Vector2 wants = text.GetPreferredValues(words, wraps ? width : 0f, 0f);
            if (!wraps) widest = wants.x;
            if (wants.y <= height + .01f && widest <= width + .01f) return true;
            if (size <= least + .001f)
            {
                need = new Vector2(Mathf.Max(width, Mathf.Ceil(widest)), Mathf.Max(height, Mathf.Ceil(wants.y)));
                return false;
            }
        }
    }

    // The widest single word of words at the text's size now (a word wider than its line would be broken across two).
    static float LongestWord(TMP_Text text, string words)
    {
        float widest = 0f;
        foreach (string word in words.Split(new[] { ' ', '\n', '\t' }, System.StringSplitOptions.RemoveEmptyEntries))
            widest = Mathf.Max(widest, text.GetPreferredValues(word, 0f, 0f).x);
        return widest;
    }

    /// <summary>How tall <paramref name="lines"/> lines of <paramref name="text"/> are at <paramref name="size"/>, as TextMesh Pro
    /// lays them out with its own spacing (16 Nov 2026: the most room a ticket's words may grow to). Leaves the size as it was.</summary>
    public static float LinesTall(TMP_Text text, int lines, float size)
    {
        if (text == null || lines < 1) return 0f;
        float was = text.fontSize;
        text.fontSize = size;
        var b = new System.Text.StringBuilder("Ag");
        for (int i = 1; i < lines; i++) b.Append("\nAg");
        float tall = text.GetPreferredValues(b.ToString(), 0f, 0f).y;
        text.fontSize = was;
        text.GetPreferredValues(text.text ?? "", 0f, 0f);   // its own words measured last again (see FitWhole)
        return tall;
    }

    // ------------------------------------------------------------------ the font

    /// <summary>Where the chosen font goes: a TextMesh Pro font asset at Assets/.../Resources/UI/UI font.</summary>
    public const string FontResource = "UI/UI font";

    static TMP_FontAsset font;
    static bool fontFromResources;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        font = null;
        fontFromResources = false;
        hudScalers.Clear();
        shadowMaterial = null;
        shadowFor = null;
        rounded = null;
        soft = null;
        circle = null;
        reading = readingBold = null;
        readingLooked = false;
        readingShadow = null;
    }

    /// <summary>The game's lettering (see the header).</summary>
    public static TMP_FontAsset Font
    {
        get
        {
            if (font != null) return font;
            font = Resources.Load<TMP_FontAsset>(FontResource);
            fontFromResources = font != null;
            if (font == null)
            {
                ShopUI hud = Object.FindAnyObjectByType<ShopUI>();
                TMP_Text any = hud != null ? hud.GetComponentInChildren<TMP_Text>(true) : null;
                if (any == null) any = Object.FindAnyObjectByType<TextMeshProUGUI>();
                if (any != null && any.font != null) font = any.font;
            }
            if (font == null) font = TMP_Settings.defaultFontAsset;
            return font;
        }
    }

    /// <summary>True when the font came from the swap point (Resources/UI/UI font), not the HUD's own.</summary>
    public static bool FontChosen { get { _ = Font; return fontFromResources; } }

    /// <summary>
    /// "Semibold" for anything that instructs (19 Oct 2026, her: "your text needs to be bolder"). The chosen UI font's regular
    /// face is Baloo 2 SemiBold (UiFontSteps), so Normal is semibold there; on the fallback font (LiberationSans, a thin
    /// regular) it is TextMesh Pro's Bold, so nothing instructing is ever thin.
    /// </summary>
    public static FontStyles SemiBold => FontChosen ? FontStyles.Normal : FontStyles.Bold;

    /// <summary>Puts the skin's font on a text (scene texts too: the HUD's prompt, the conversation's lines).</summary>
    public static void UseFont(TMP_Text text)
    {
        if (text == null) return;
        TMP_FontAsset f = Font;
        if (f != null && text.font != f) text.font = f;
    }

    /// <summary>A text in the skin: its font, size, colour and style; no wrapping unless asked; never catching the pointer.</summary>
    public static TextMeshProUGUI Text(string name, Transform parent, float size, Color colour,
        TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft, FontStyles style = FontStyles.Normal, bool wrap = false)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        UseFont(text);
        text.fontSize = size;
        text.color = colour;
        text.alignment = align;
        text.fontStyle = style;
        text.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Overflow;
        text.raycastTarget = false;
        text.richText = true;
        return text;
    }

    // ------------------------------------------------------------------ the reading set (7 Nov 2026, Round 5: see the header)

    /// <summary>Where the reading set's two cuts are (Resources paths; the .ttf files and OFL.txt are in Assets/Data/Resources/UI/Reading).</summary>
    public const string ReadingBodyResource = "UI/Reading/OpenSans-SemiBold", ReadingBoldResource = "UI/Reading/OpenSans-Bold";
    /// <summary>The guide's spacing on Open Sans SemiBold, in TextMesh Pro's units (hundredths of an em; see the header).</summary>
    public const float ReadingLetters = 7f, ReadingWords = 7f, ReadingLines = 14f;
    /// <summary>The same on Open Sans Bold (its letters are wider, so their 35% is more).</summary>
    public const float ReadingLettersBold = 8.5f, ReadingWordsBold = 8f, ReadingLinesBold = 14f;
    // The dynamic font's making (UiFontSteps' numbers for Baloo 2): sampled at 90, padding 9, a 1024 atlas, more atlases as needed.
    const int ReadingSampling = 90, ReadingPadding = 9, ReadingAtlas = 1024;

    static TMP_FontAsset reading, readingBold;
    static bool readingLooked;
    static Material readingShadow;

    /// <summary>The reading set is on (GameSettings.DyslexiaText) and its font could be made.</summary>
    public static bool ReadingOn => GameSettings.DyslexiaText && ReadingFont != null;

    /// <summary>Open Sans SemiBold as a dynamic TextMesh Pro font (made once, the first time it's asked for), its bold weight Open
    /// Sans Bold and the skin's own font its fallback; null when the .ttf isn't in the project (then the dialogue keeps the skin's).</summary>
    public static TMP_FontAsset ReadingFont
    {
        get
        {
            if (readingLooked) return reading;
            readingLooked = true;
            reading = MakeReading(ReadingBodyResource, "Reading (Open Sans SemiBold, while playing)");
            readingBold = MakeReading(ReadingBoldResource, "Reading bold (Open Sans Bold, while playing)");
            if (reading == null) return null;
            // FontStyles.Bold is the Bold cut (the weight table's 700), not the semibold thickened by the shader.
            TMP_FontWeightPair[] table = reading.fontWeightTable;
            if (readingBold != null && table != null && table.Length > 7) table[7].regularTypeface = readingBold;
            TMP_FontAsset skin = Font;
            if (skin != null && skin != reading)
            {
                reading.fallbackFontAssetTable = new System.Collections.Generic.List<TMP_FontAsset> { skin };
                if (readingBold != null) readingBold.fallbackFontAssetTable = new System.Collections.Generic.List<TMP_FontAsset> { skin };
            }
            return reading;
        }
    }

    static TMP_FontAsset MakeReading(string resource, string name)
    {
        try
        {
            UnityEngine.Font ttf = Resources.Load<UnityEngine.Font>(resource);
            if (ttf == null) return null;
            TMP_FontAsset asset = TMP_FontAsset.CreateFontAsset(ttf, ReadingSampling, ReadingPadding, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA,
                ReadingAtlas, ReadingAtlas, AtlasPopulationMode.Dynamic, true);
            if (asset == null) return null;
            asset.name = name;
            asset.hideFlags = HideFlags.DontSave;
            return asset;
        }
        catch (System.Exception e)
        {
            // A note, not a warning: the labs fail on a warning, and without it the dialogue simply keeps the skin's lettering.
            Debug.Log($"[UI skin] The reading font {resource} couldn't be made ({e.Message}): the dialogue keeps the skin's lettering.");
            return null;
        }
    }

    /// <summary>
    /// A line of dialogue in the reading set while GameSettings.DyslexiaText is on (Open Sans, the guide's letter, word and line
    /// spacing), else in the skin's own font with none added. <paramref name="bold"/>: its bold cut and spacing. Cheap to call
    /// again: it changes only what differs (the panel and the plates call it as they lay a line out). True when the set is on.
    /// </summary>
    public static bool Reading(TMP_Text text, bool bold, bool shadowed = false)
    {
        if (text == null) return false;
        bool on = ReadingOn;
        TMP_FontAsset want = on ? ReadingFont : Font;
        bool changed = want != null && text.font != want;
        if (changed) text.font = want;
        float letters = on ? (bold ? ReadingLettersBold : ReadingLetters) : 0f;
        float words = on ? (bold ? ReadingWordsBold : ReadingWords) : 0f;
        float lines = on ? (bold ? ReadingLinesBold : ReadingLines) : 0f;
        if (!Mathf.Approximately(text.characterSpacing, letters)) text.characterSpacing = letters;
        if (!Mathf.Approximately(text.wordSpacing, words)) text.wordSpacing = words;
        if (!Mathf.Approximately(text.lineSpacing, lines)) text.lineSpacing = lines;
        FontStyles style = bold ? FontStyles.Bold : on ? FontStyles.Normal : SemiBold;
        if (text.fontStyle != style) text.fontStyle = style;
        if (changed && shadowed) Shadowed(text);
        return on;
    }

    // ------------------------------------------------------------------ the one shadow

    static Material shadowMaterial;
    static TMP_FontAsset shadowFor;

    /// <summary>
    /// The skin's soft dark underlay behind a text over the world, on one material shared by every such text in the skin's
    /// font. A text in another font (a scene text not moved onto the skin) gets its own copy.
    /// </summary>
    public static void Shadowed(TMP_Text text)
    {
        if (text == null) return;
        TMP_FontAsset f = text.font != null ? text.font : Font;
        if (f == null || f.material == null) return;
        Material material;
        if (f == Font)
        {
            if (shadowMaterial == null || shadowFor != f)
            {
                shadowMaterial = ShadowCopy(f.material, "UI skin shadow (while playing)");
                shadowFor = f;
            }
            material = shadowMaterial;
        }
        else if (f == reading && reading != null)
        {
            // 7 Nov 2026 (the reading set): one shared copy for every line of dialogue in Open Sans too, not one per text.
            if (readingShadow == null) readingShadow = ShadowCopy(f.material, "Reading shadow (while playing)");
            material = readingShadow;
        }
        else material = ShadowCopy(f.material, f.name + " (UI skin shadow, while playing)");
        if (material != null)
        {
            text.fontSharedMaterial = material;
            text.UpdateMeshPadding();
        }
    }

    static Material ShadowCopy(Material from, string name)
    {
        if (from == null || !from.HasProperty(ShaderUtilities.ID_UnderlayColor)) return null;
        var material = new Material(from) { name = name, hideFlags = HideFlags.DontSave };
        material.EnableKeyword(ShaderUtilities.Keyword_Underlay);
        material.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0f, 0f, 0f, .82f));
        material.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, .3f);
        material.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -.45f);
        material.SetFloat(ShaderUtilities.ID_UnderlayDilate, .35f);
        material.SetFloat(ShaderUtilities.ID_UnderlaySoftness, .45f);
        return material;
    }

    // ------------------------------------------------------------------ the corners

    // The rounded sprite: a 96 px square whose corner is a 40 px arc, sliced at 40 px. Drawn at a radius r by
    // pixelsPerUnitMultiplier = 40 / r (the canvas's reference pixels per unit is Unity's default, 100, as the sprite's).
    const int RoundPixels = 96;
    const float RoundRadius = 40f;
    static Sprite rounded, soft, circle;

    /// <summary>The skin's rounded box (9-sliced; see Round for a radius).</summary>
    public static Sprite Rounded => rounded != null ? rounded : rounded = MakeRounded();

    /// <summary>A soft-edged rounded box for drop shadows and glows (9-sliced).</summary>
    public static Sprite Soft => soft != null ? soft : soft = MakeSoft();

    /// <summary>A disc, its edge smoothed.</summary>
    public static Sprite Circle => circle != null ? circle : circle = MakeCircle(128);

    /// <summary>Makes an Image the skin's rounded box at <paramref name="radius"/> reference pixels.</summary>
    public static void Round(Image image, float radius = Radius)
    {
        if (image == null) return;
        image.sprite = Rounded;
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = RoundRadius / Mathf.Max(.5f, radius);
    }

    /// <summary>A rounded box in <paramref name="colour"/> on <paramref name="rect"/> (added, or the one there restyled).</summary>
    public static Image Paint(RectTransform rect, Color colour, float radius = Radius, bool hits = false)
    {
        if (rect == null) return null;
        Image image = rect.GetComponent<Image>();
        if (image == null) image = rect.gameObject.AddComponent<Image>();
        if (radius > 0f) Round(image, radius);
        else { image.sprite = null; image.type = Image.Type.Simple; }
        image.color = colour;
        image.raycastTarget = hits;
        return image;
    }

    /// <summary>
    /// The skin's one soft shadow under a card: a sibling drawn just before it, the card's size grown by
    /// <paramref name="spread"/> and dropped by <paramref name="drop"/> (reference pixels). It follows the card's anchors, so a
    /// card that moves or resizes takes it along (as long as they share a parent).
    /// </summary>
    public static Image DropShadow(RectTransform card, float spread = 10f, float drop = 4f, float strength = .32f)
    {
        if (card == null || card.parent == null) return null;
        var rect = new GameObject(card.name + " (shadow)", typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(card.parent, false);
        rect.SetSiblingIndex(card.GetSiblingIndex());
        Follow(rect, card, spread, drop);
        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = Soft;
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = 1f;
        image.color = new Color(0f, 0f, 0f, strength);
        image.raycastTarget = false;
        return image;
    }

    /// <summary>Lays <paramref name="shadow"/> under <paramref name="card"/> again (after the card moved or changed size).</summary>
    public static void Follow(RectTransform shadow, RectTransform card, float spread = 10f, float drop = 4f)
    {
        if (shadow == null || card == null) return;
        shadow.anchorMin = card.anchorMin;
        shadow.anchorMax = card.anchorMax;
        shadow.pivot = card.pivot;
        shadow.anchoredPosition = card.anchoredPosition + new Vector2(0f, -drop);
        shadow.sizeDelta = card.sizeDelta + new Vector2(spread * 2f, spread * 2f);
        shadow.localScale = card.localScale;
        shadow.localRotation = card.localRotation;
        // A pivot off the middle moves the grown box's middle off the card's: put it back.
        Vector2 off = new Vector2((card.pivot.x - .5f) * spread * 2f, (card.pivot.y - .5f) * spread * 2f);
        shadow.anchoredPosition += off;
    }

    /// <summary>A screen-space canvas for a code-built screen: 1920 x 1080 reference, half width half height.
    /// <paramref name="hud"/>: one of the HUD's (a piece over the game while it is played), drawn at the player's UI size
    /// (UiScale); a screen of its own (the start screen, a chapter card, the night) is not.</summary>
    public static Canvas ScreenCanvas(string name, Transform parent, int order, bool raycasts = false, bool hud = false)
    {
        var go = raycasts
            ? new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster))
            : new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        if (parent != null) go.transform.SetParent(parent, false);
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = order;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = .5f;
        if (hud) HudCanvas(canvas);
        return canvas;
    }

    // ------------------------------------------------------------------ drawing them

    static Texture2D NewTexture(string name, int size) => new Texture2D(size, size, TextureFormat.RGBA32, false)
    {
        name = "UI skin - " + name,
        wrapMode = TextureWrapMode.Clamp,
        filterMode = FilterMode.Bilinear,
        hideFlags = HideFlags.DontSave,
    };

    static Sprite Sliced(Texture2D texture, float border)
    {
        Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(.5f, .5f), 100f, 0,
            SpriteMeshType.FullRect, new Vector4(border, border, border, border));
        sprite.name = texture.name;
        sprite.hideFlags = HideFlags.DontSave;
        return sprite;
    }

    // A white square with round corners, edges smoothed (the phone's).
    static Sprite MakeRounded()
    {
        Texture2D texture = NewTexture("Rounded", RoundPixels);
        var pixels = new Color32[RoundPixels * RoundPixels];
        for (int y = 0; y < RoundPixels; y++)
            for (int x = 0; x < RoundPixels; x++)
            {
                float cx = x + .5f, cy = y + .5f;
                float dx = Mathf.Max(RoundRadius - cx, cx - (RoundPixels - RoundRadius), 0f);
                float dy = Mathf.Max(RoundRadius - cy, cy - (RoundPixels - RoundRadius), 0f);
                float outside = Mathf.Sqrt(dx * dx + dy * dy) - RoundRadius;
                pixels[y * RoundPixels + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(.5f - outside) * 255f));
            }
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return Sliced(texture, RoundRadius);
    }

    // A rounded box whose edge fades out over 16 px (a drop shadow, a glow), sliced past the fade.
    static Sprite MakeSoft()
    {
        const int size = 96, inset = 18;
        const float radius = 16f, fade = 16f;
        Texture2D texture = NewTexture("Soft", size);
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float cx = x + .5f, cy = y + .5f;
                float lo = inset + radius, hi = size - inset - radius;
                float dx = Mathf.Max(lo - cx, cx - hi, 0f), dy = Mathf.Max(lo - cy, cy - hi, 0f);
                float outside = Mathf.Sqrt(dx * dx + dy * dy) - radius;
                float a = Mathf.Clamp01(1f - (outside + fade * .5f) / fade);
                a = a * a * (3f - 2f * a);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
            }
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return Sliced(texture, inset + radius);
    }

    static Sprite MakeCircle(int size)
    {
        Texture2D texture = NewTexture("Circle", size);
        var pixels = new Color32[size * size];
        float centre = size / 2f, radius = size / 2f - .5f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(centre, centre));
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(radius - d + .5f) * 255f));
            }
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(.5f, .5f), 100f);
        sprite.name = texture.name;
        sprite.hideFlags = HideFlags.DontSave;
        return sprite;
    }
}
