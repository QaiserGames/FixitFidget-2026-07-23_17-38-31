using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// ---------------------------------------------------------------------------
// REVIEW 2 - EVERY LAB PHOTO CHECKS ITS OWN WORDS (his girlfriend's playtest, 19 Oct 2026)
//
// She played Days 1-3 on a PlayStation pad, dyslexic, and "felt overall lost most of the time". Part of that was the
// words themselves: "your text needs to be bolder"; the day and the time "way too small"; the bench's "flip it over"
// "so tiny"; buttons written out as words ("Instead of writing out square, just put the icon"); notes gone before a slow
// reader is done. He asked for "something that reviews EVERYTHING AND EVERYTHING, because these silly mistakes I want to
// get ahead of". The labs already photograph every moment they play; this makes every one of those photos measure the
// words on the screen at that instant, so a text that is too small, too faint or a button's name can never pass unseen
// again, in any lab, on any day.
//
// What it does, at photo time only (PlayLab.Photo and the other labs' Photo call Scan right after their capture, in the
// same end-of-frame moment, so the UI it reads is the UI in the photo):
//   * reads every TextMesh Pro text that is on and visible: UGUI (TextMeshProUGUI) and world-space (TextMeshPro);
//   * for each: its words (rich text stripped), its size as one em on a 1080p screen, its colour, the colour behind it
//     sampled from the photo itself (the glyph pixels dropped, the median of the rest), the WCAG contrast of the two, an
//     outline or shadow, its weight (bold, a heavy face, dilate) and any pad button written as a word; and who draws it
//     (the hierarchy path and the nearest script up the parents, so a reader knows which file to open);
//   * grades each: S1 under 18 px, or contrast under 3 with no outline; S2 under 26 px (Xbox Accessibility Guideline
//     101's minimum at 1080p), contrast under 4.5 with no outline, or a button word; S3 thin and under 32 px, or more
//     than 25 words in one block;
//   * writes <name>.text.json next to the photo (every text, every measure), appends one block to the folder's
//     text-check.txt, and saves <name>.text.jpg: the photo with a 2 px box round each flagged text (red S1, amber S2,
//     yellow S3).
//
// 1 NOV 2026 (his playtest, N081: Grace's order read `<sprite name="drink_latte"> A latte, please. No sugar. Life p…`). A text
// drawn with rich text off shows every tag in it as letters, and no lab looked: the bark check never sent an order, and the
// word checks read the words with the tags stripped. Now every photo, in every lab, flags a rich-text tag drawn as letters on
// any text (rawTag): S1, whatever its size.
//
// 16 NOV 2026 (round 1; the ledger's hole 2: "Dirty lens and …", "Coffee…", "+$12" in two pills, "Done · sells at closing · $55"
// twice). This check read the words a label was GIVEN, so every cut line passed it, in every lab. Now it reads what TextMesh Pro
// really DREW, for every label on the screen in the photo, and finds two more things (each one a FAILED check in a lab that holds
// its words whole: PlayLab.WordsHeldWhole; text-check.txt lists them for every lab):
//   * A CUT LINE: TextMesh Pro drew fewer of the label's letters than its words have (an overflow mode's ellipsis or truncation, a
//     line past maxVisibleLines, a box too short for even one line, when it draws nothing at all), or a letter it drew is clipped
//     by a mask, or by the label's own rect in Masking mode. Its words are read twice: as drawn (ForceMeshUpdate, parsed again
//     from the label's own words, then its textInfo) and whole (the same words parsed by a TextMesh Pro of the scan's own with no
//     box and no limits: the same font, style and rich text, so sprites, tags and case read alike). The finding names the label,
//     its path, what it was given and what shows. A typewriter still revealing a line isn't judged (it isn't done), nor a page or
//     a linked box (they show the rest elsewhere). A mask that is a window onto more than itself (a list that scrolls, the
//     Arrange strip, the jar's receipt as it prints) may cut what is past its edge on that side: it is meant to come into view.
//   * A FACT SAID TWICE: the same words (lower case, punctuation as spaces) in two labels drawn at once on a canvas (the world's
//     own lettering, street names, house numbers, the machine's names, is the world, not the UI). One-word labels, key glyphs
//     and labels of short numbers are ignored; a label is drawn at once when it is at least half there (its alpha) and some of
//     its ink is in the photo (a label under the phone is covered); two copies of one label over each other (a shadow, a card's
//     two faces) are one. The allow-list (Allowed) is short, each line with its reason.
//
// 16 NOV 2026 (round 1b: the first runs of the above in play, on his Mac; 19 "said twice" findings in the pause and recap labs, one of
// them real). Three things the photos taught:
//   * UNDER ANOTHER CANVAS IS GEOMETRY, NOT COLOUR. The HUD window's clock, under the pause phone, still "had ink": 1.7% to 5.9% of
//     its box was within GlyphDistance of its gold (the soft edges of the phone's own words, a button's cream), so the phone's
//     clock and the window's read as one time said twice, in ten photos. What is over a label is known exactly: an overlay canvas
//     with a higher sorting order draws after it, and a filled, solid graphic of that canvas that holds all of the label's box
//     hides it (Covers, Under; the label's `under` names the graphic). Such a label isn't drawn at once, and its contrast isn't
//     judged (the colour behind its box in the photo is the cover's, not its own).
//   * WHO DRAWS IT IS THE FILE, NOT A HELPER IN IT. The phone's labels sit under RecapPhone's own small scripts (its scroll's
//     WheelGlide, its RootWatch), and the owner was the nearest one, so every phone label read "WheelGlide" and the allow-list's
//     line for a verdict on the bars and on a review never matched. A script declared inside another is named by the outer one
//     (OwnerOf): the file a reader opens.
//   * A DECIMAL IS ONE NUMBER. "1.0x" on two sliders (Look sensitivity and Pad look speed) was two words, "1" and "0x", and so a
//     fact; a point or a comma between two digits stays in its number (Said), which makes it one word, ignored as "$30" and "50%" are.
// The real one: Settings' "Back to defaults" card had the same words as its title and on its button (the button now says "Put
// them back", as Quit's says "Quit" under "Quit the game").
//
// Fixit Fidget › Review › Screens 1 gathers every photo's JSON into one ranked report (ReviewScreenGather, editor);
// Screens 2 photographs the Game view now (SnapNow) for a sweep by hand. Off for a session with the PlayerPrefs key
// FixitFidget.ReviewScreen.Off = 1. It never throws (one warning tagged [Review screen] and an empty result), never
// yields, never changes a lab's timing, and never touches the photo it is given: the labs behave exactly as before, with
// three more files beside each photo.
// ---------------------------------------------------------------------------
public static class ReviewScreen
{
    public const string OffKey = "FixitFidget.ReviewScreen.Off";
    const string Tag = "[Review screen]";

    // The grades (see the header). 26 px is XAG 101's minimum at 1080p; 18 is where her "way too small" lives (the sign's
    // day and time are 16, HudCorners); 32 is where a thin face stops reading as thin; 4.5 and 3 are WCAG's AA for small and
    // large text; 25 words is the bench screen's own rule for one block (WordBudget.BenchFirstRepair).
    public const float TinyPx = 18f, SmallPx = 26f, ThinPx = 32f;
    public const float LowContrast = 3f, WeakContrast = 4.5f;
    public const int ManyWords = 25;
    const float FaintAlpha = .05f;       // under this a text isn't on the screen in any way that matters
    const float GlyphDistance = .3f;     // RGB distance (0-1 per channel) within which a photo pixel is the text's own ink
    const float KnownShare = .2f;        // fewer background pixels than this share of the rect and the background is unknown
    const int Margin = 3;                // px round each text's words, sampled and boxed
    const long SampleBudget = 120000;    // pixels sampled per text at most: a huge block is stepped (a median needs no more)

    /// <summary>One photo's counts. rawTags (1 Nov 2026, N081): texts drawing a rich-text tag as letters (each is an S1 too).
    /// 16 Nov 2026 (round 1): cuts and doubles, one sentence each naming the labels (null when the words weren't read at all).</summary>
    public struct Result { public int texts, s1, s2, s3, rawTags; public List<string> cuts, doubles; }

    /// <summary>One text as it was on the screen in one photo. Written by JsonUtility, read back by the gather.</summary>
    [Serializable]
    public sealed class TextMeasure
    {
        public string text = "";          // the words, rich text stripped, one space between words
        public int words;
        public float px1080;              // one em on a 1080p screen
        public float fontSize;            // TMP's own number (the fitted size when it auto-sizes)
        public string font = "";
        public bool bold, thin, outlined, underlay;
        public float dilate, outlineWidth;
        public string colour = "";        // "#rrggbb": the text's colour times the material's face colour, sRGB
        public float alpha;               // effective: the colour's, the face's, every CanvasGroup's
        public string background = "";    // "#rrggbb" sampled from the photo behind the words, or "" when unknown
        public bool backgroundKnown;
        public float contrast;            // WCAG ratio of the words as seen against that background; -1 when unknown
        public float glyphShare;          // the share of the rect's pixels that were the text's own ink (0: covered?)
        public string buttonWords = "";   // "R2, Square": pad buttons written as words
        public bool buttonLowConfidence;  // only Menu / View matched, and those may be ordinary words
        public string rawTag = "";        // 1 Nov 2026: a rich-text tag drawn as letters (rich text off): `<sprite name="drink_latte">`
        public int severity;              // 0 fine, 1-3 as the header says
        public string reasons = "";
        public string owner = "";         // the nearest script up the parents that isn't TMP's or Unity's UI
        public string root = "";          // the root object's name, for a text whose script isn't above it (HudCorners builds its canvas at the root)
        public string path = "";          // the hierarchy, Canvas/.../Label
        public string kind = "";          // "ugui" or "world"
        public float x, y, w, h;          // the words' rect on the screen, px from the bottom left, in Screen units
        public string under = "";         // 16 Nov 2026 (round 1b): the solid graphic of a canvas drawn after it that holds all of its box ("" when none)
        // 16 Nov 2026 (round 1): what TextMesh Pro drew, its whole words, and whether a line is cut (and why).
        public string drawn = "";         // as drawn: its characters within its lines, sprites left out, one space between words
        public string given = "";         // whole: the same words as TextMesh Pro parses them with no box and no limits
        public bool cut;
        public string cutWhy = "";
    }

    /// <summary>One photo's check: &lt;name&gt;.text.json.</summary>
    [Serializable]
    public sealed class PhotoCheck
    {
        public string name = "", folder = "", time = "";
        public int screenWidth, screenHeight, shotWidth, shotHeight;
        public int texts, s1, s2, s3, skipped;
        public List<TextMeasure> items = new List<TextMeasure>();
        // 16 Nov 2026 (round 1): the photo's cut lines and its facts said twice, one sentence each; and the doubles let pass, why.
        public List<string> cuts = new List<string>(), doubles = new List<string>(), allowed = new List<string>();
    }

    // ------------------------------------------------------------------ on / off

    static bool? enabled;

    /// <summary>On unless PlayerPrefs FixitFidget.ReviewScreen.Off is 1 (read once a session; set this to change it mid-session).</summary>
    public static bool Enabled
    {
        get
        {
            if (enabled == null)
            {
                try { enabled = PlayerPrefs.GetInt(OffKey, 0) != 1; }
                catch (Exception) { enabled = true; }
            }
            return enabled.Value;
        }
        set => enabled = value;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        enabled = null;
        Runner.instance = null;
        whole = null;   // 16 Nov 2026: the scan's own TextMesh Pro went with the last Play session
    }

    // ------------------------------------------------------------------ the scan

    /// <summary>
    /// Measures every word on the screen against <paramref name="shot"/> (the photo just taken, this same end of frame)
    /// and writes <paramref name="name"/>.text.json, .text.jpg and a block of text-check.txt into <paramref name="folder"/>.
    /// Never throws and never yields: a failure is one warning and an empty result. The photo itself is only read.
    /// </summary>
    public static Result Scan(Texture2D shot, string folder, string name)
    {
        var result = new Result();
        try
        {
            if (!Enabled || shot == null || string.IsNullOrEmpty(folder) || string.IsNullOrEmpty(name)) return result;
            int sw = shot.width, sh = shot.height;
            if (sw < 2 || sh < 2 || Screen.width < 2 || Screen.height < 2) return result;
            Color32[] pixels = shot.GetPixels32();   // the one read of the photo; every text samples this array
            // The photo and the screen are usually the same size; when they aren't (a scaled Game view) the screen's
            // rects are mapped onto the photo, as AceTurnCheck maps its close-ups.
            float kx = sw / (float)Screen.width, ky = sh / (float)Screen.height;

            var photo = new PhotoCheck
            {
                name = name, folder = folder, time = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
                screenWidth = Screen.width, screenHeight = Screen.height, shotWidth = sw, shotHeight = sh,
            };
            Camera main = Camera.main;
            List<Cover> covers = null;   // 16 Nov 2026 (round 1b): what can hide a label, read once a photo
            try { covers = Covers(); }
            catch (Exception) { covers = null; }
            foreach (TMP_Text text in UnityEngine.Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Exclude))
            {
                TextMeasure m = null;
                try { m = Measure(text, main, pixels, sw, sh, kx, ky); }
                catch (Exception) { }   // one odd text (destroyed under us, a font with no material) mustn't lose the photo
                if (m == null) { photo.skipped++; continue; }
                try { m.under = Under(text, m, covers); }
                catch (Exception) { m.under = ""; }
                // 16 Nov 2026 (round 1): what TextMesh Pro really drew, and whether that is all of its words (a cut line).
                try { Whole(text, m, main); }
                catch (Exception e) { m.cutWhy = "what it drew couldn't be read (" + e.GetType().Name + ")"; }
                if (m.cut) photo.cuts.Add(CutLine(m));
                Grade(m);
                photo.items.Add(m);
                photo.texts++;
                if (m.severity == 1) photo.s1++;
                else if (m.severity == 2) photo.s2++;
                else if (m.severity == 3) photo.s3++;
                if (!string.IsNullOrEmpty(m.rawTag)) result.rawTags++;   // 1 Nov 2026 (N081): a lab can fail on these by the count
            }
            SaidTwice(photo);   // 16 Nov 2026 (round 1): a fact said twice on one screen

            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, name + ".text.json"), JsonUtility.ToJson(photo, true));
            File.AppendAllText(Path.Combine(folder, "text-check.txt"), Block(photo));
            SaveMarked(pixels, sw, sh, kx, ky, photo, Path.Combine(folder, name + ".text.jpg"));
            result.texts = photo.texts;
            result.s1 = photo.s1;
            result.s2 = photo.s2;
            result.s3 = photo.s3;
            result.cuts = photo.cuts;
            result.doubles = photo.doubles;
        }
        catch (Exception e)
        {
            Debug.LogWarning($"{Tag} {name}: the words weren't checked ({e.GetType().Name}: {e.Message}).");
        }
        return result;
    }

    // ------------------------------------------------------------------ one text

    // Null when the text isn't on the screen in the photo: empty, faint, off its canvas, off the screen, behind the camera.
    static TextMeasure Measure(TMP_Text text, Camera main, Color32[] pixels, int sw, int sh, float kx, float ky)
    {
        if (text == null || !text.isActiveAndEnabled) return null;
        string rich = text.text;
        if (string.IsNullOrEmpty(rich)) return null;
        string plain = text.richText ? Strip(rich) : Squash(rich);
        if (plain.Length == 0) return null;

        // Which camera puts it on the screen: none for an overlay canvas (its world units are screen pixels), the
        // canvas's own for a camera canvas (none set: Unity draws it as an overlay), the main one for anything in the world.
        bool ugui = text is TextMeshProUGUI;
        Camera cam;
        if (ugui)
        {
            Canvas canvas = text.canvas;
            if (canvas == null || !canvas.isActiveAndEnabled) return null;
            Canvas root = canvas.rootCanvas != null ? canvas.rootCanvas : canvas;
            if (!root.isActiveAndEnabled) return null;
            if (root.renderMode == RenderMode.ScreenSpaceOverlay) cam = null;
            else if (root.renderMode == RenderMode.ScreenSpaceCamera) cam = root.worldCamera;
            else cam = root.worldCamera != null ? root.worldCamera : main;
            if (root.renderMode == RenderMode.WorldSpace && cam == null) return null;
            // Scrolled out of a list's window (a RectMask2D culls it: the phone's rows below "Back to work"): not on the
            // screen, whatever its rect says (20 Oct: the first gather boxed the phone's hidden rows under the phone).
            if (text.canvasRenderer != null && text.canvasRenderer.cull) return null;
        }
        else
        {
            var renderer = text.GetComponent<Renderer>();
            if (renderer != null && !renderer.enabled) return null;
            cam = main;
            if (cam == null) return null;
        }
        if (cam != null && cam.targetTexture != null) return null;   // drawn into a texture (a screen in the world), not the photo

        // The material: the face colour, the dilate, the outline, the underlay. The shared one (fontMaterial would copy it).
        Material material = text.fontSharedMaterial;
        if (material == null && text.font != null) material = text.font.material;
        Color face = Color.white;
        float dilate = 0f, outline = 0f;
        bool underlay = false;
        if (material != null)
        {
            if (material.HasProperty(ShaderUtilities.ID_FaceColor)) face = material.GetColor(ShaderUtilities.ID_FaceColor);
            if (material.HasProperty(ShaderUtilities.ID_FaceDilate)) dilate = material.GetFloat(ShaderUtilities.ID_FaceDilate);
            if (material.HasProperty(ShaderUtilities.ID_OutlineWidth)) outline = material.GetFloat(ShaderUtilities.ID_OutlineWidth);
            underlay = material.IsKeywordEnabled(ShaderUtilities.Keyword_Underlay);
        }

        // The colour the eye gets: the text's own (or the one <color> tag wrapped round all of it), times the face.
        Color colour = text.color;
        if (text.richText && WholeColourTag(rich, out Color tagged)) colour = new Color(tagged.r, tagged.g, tagged.b, colour.a * tagged.a);
        float alpha = colour.a * face.a * GroupAlpha(text.transform);
        if (ugui && text.canvasRenderer != null) alpha *= text.canvasRenderer.GetAlpha();
        if (alpha < FaintAlpha) return null;
        var ink = new Color(Mathf.Clamp01(colour.r * face.r), Mathf.Clamp01(colour.g * face.g), Mathf.Clamp01(colour.b * face.b), 1f);

        // Where the words are: the rendered text's own bounds (the box when nothing is laid out yet), four corners
        // through the text's transform to the world and on to the screen, then clamped to the screen.
        RectTransform rt = text.rectTransform;
        Bounds b = text.textBounds;
        var corners = new Vector3[4];
        if (b.size.x > 1e-5f && b.size.y > 1e-5f)
        {
            corners[0] = rt.TransformPoint(new Vector3(b.min.x, b.min.y, b.center.z));
            corners[1] = rt.TransformPoint(new Vector3(b.max.x, b.min.y, b.center.z));
            corners[2] = rt.TransformPoint(new Vector3(b.max.x, b.max.y, b.center.z));
            corners[3] = rt.TransformPoint(new Vector3(b.min.x, b.max.y, b.center.z));
        }
        else rt.GetWorldCorners(corners);
        float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
        for (int i = 0; i < 4; i++)
        {
            if (Behind(cam, corners[i])) return null;
            Vector2 p = RectTransformUtility.WorldToScreenPoint(cam, corners[i]);
            x0 = Mathf.Min(x0, p.x); y0 = Mathf.Min(y0, p.y); x1 = Mathf.Max(x1, p.x); y1 = Mathf.Max(y1, p.y);
        }
        if (float.IsNaN(x0) || float.IsNaN(y0) || float.IsNaN(x1) || float.IsNaN(y1)) return null;
        if (x1 <= 0f || y1 <= 0f || x0 >= Screen.width || y0 >= Screen.height) return null;   // off the screen
        x0 = Mathf.Max(0f, x0); y0 = Mathf.Max(0f, y0); x1 = Mathf.Min(Screen.width, x1); y1 = Mathf.Min(Screen.height, y1);
        if (x1 - x0 < .5f || y1 - y0 < .5f) return null;

        // One em on the screen: the text's own size, as TMP holds it (the fitted size when it auto-sizes: TMP writes it
        // back into fontSize), projected from the text's local space and scaled to a 1080p screen. A world-space
        // TextMeshPro draws a point at a tenth of a unit (TMP's own factor); the UGUI text at one unit per point.
        float em = text.fontSize * (ugui ? 1f : .1f);
        Vector2 e0 = RectTransformUtility.WorldToScreenPoint(cam, rt.TransformPoint(Vector3.zero));
        Vector2 e1 = RectTransformUtility.WorldToScreenPoint(cam, rt.TransformPoint(new Vector3(0f, em, 0f)));
        float px1080 = Vector2.Distance(e0, e1) * 1080f / Screen.height;
        if (float.IsNaN(px1080) || float.IsInfinity(px1080)) px1080 = 0f;

        var m = new TextMeasure
        {
            text = plain, words = WordBudget.Words(plain),
            px1080 = Round(px1080, 10f), fontSize = Round(text.fontSize, 10f),
            font = text.font != null ? text.font.name : "",
            dilate = Round(dilate, 100f), outlineWidth = Round(outline, 100f), underlay = underlay,
            outlined = outline > .05f || underlay,
            colour = "#" + ColorUtility.ToHtmlStringRGB(ink), alpha = Round(alpha, 100f),
            owner = OwnerOf(text.transform), root = text.transform.root != null ? text.transform.root.name : "",
            path = PathOf(text.transform), kind = ugui ? "ugui" : "world",
            x = Round(x0, 10f), y = Round(y0, 10f), w = Round(x1 - x0, 10f), h = Round(y1 - y0, 10f),
        };
        // Her "needs to be bolder": thin is a regular style on a regular face with no dilate. A <b> round the whole text
        // counts; a <b> round one word in it ("<b>Grace:</b> ...") doesn't make the sentence bold.
        m.bold = (text.fontStyle & FontStyles.Bold) != 0 || (text.richText && WholeBoldTag(rich));
        m.thin = !m.bold && dilate <= .05f && !HeavyName.IsMatch(m.font);

        // Pad buttons written as words ("Instead of writing out square, just put the icon"). Menu and View may be
        // ordinary words: low confidence when nothing surer matched beside them.
        var found = new List<string>();
        bool sure = false;
        foreach (Match match in Buttons.Matches(plain))
        {
            string word = match.Value;
            if (!found.Contains(word)) found.Add(word);
            if (word != "Menu" && word != "View") sure = true;
        }
        m.buttonWords = string.Join(", ", found);
        m.buttonLowConfidence = found.Count > 0 && !sure;
        // 1 Nov 2026 (N081): with rich text off, a tag in the text is drawn as its letters.
        if (!text.richText) m.rawTag = RawTag(rich);

        // The colour behind the words, from the photo: the rect grown by 3 px, the text's own ink dropped, the median of
        // the rest per channel. The words as the eye gets them are the ink blended by its alpha over that background.
        Background(pixels, sw, sh, kx, ky, x0, y0, x1, y1, ink, out Color background, out bool known, out float glyphShare);
        m.glyphShare = Round(glyphShare, 1000f);
        m.backgroundKnown = known;
        if (known)
        {
            m.background = "#" + ColorUtility.ToHtmlStringRGB(background);
            Color seen = Color.Lerp(background, ink, Mathf.Clamp01(alpha));
            m.contrast = Round(Contrast(seen, background), 100f);
        }
        else m.contrast = -1f;
        return m;
    }

    /// <summary>The grade and its reasons, from the measures (the gather re-grades a text's worst measures with this).</summary>
    public static void Grade(TextMeasure m)
    {
        var why = new List<string>();
        int severity = 0;
        void Flag(int level, string reason)
        {
            if (severity == 0 || level < severity) severity = level;
            why.Add(reason);
        }
        if (!string.IsNullOrEmpty(m.rawTag)) Flag(1, "a rich-text tag drawn as letters: " + m.rawTag);   // 1 Nov 2026 (N081)
        if (m.px1080 < TinyPx) Flag(1, Inv($"{m.px1080:0} px at 1080p (under {TinyPx:0})"));
        else if (m.px1080 < SmallPx) Flag(2, Inv($"{m.px1080:0} px at 1080p (under XAG 101's {SmallPx:0})"));
        // 16 Nov 2026 (round 1b): under another canvas's solid graphic the colour behind the box is the cover's: not judged.
        if (m.backgroundKnown && m.contrast > 0f && !m.outlined && string.IsNullOrEmpty(m.under))
        {
            if (m.contrast < LowContrast) Flag(1, Inv($"contrast {m.contrast:0.0} with no outline (under {LowContrast:0})"));
            else if (m.contrast < WeakContrast) Flag(2, Inv($"contrast {m.contrast:0.0} with no outline (under {WeakContrast:0.0})"));
        }
        if (!string.IsNullOrEmpty(m.buttonWords))
            Flag(2, "a button written as a word: " + m.buttonWords + (m.buttonLowConfidence ? " (low confidence: may be an ordinary word)" : ""));
        if (m.thin && m.px1080 < ThinPx) Flag(3, Inv($"thin at {m.px1080:0} px (under {ThinPx:0})"));
        if (m.words > ManyWords) Flag(3, Inv($"{m.words} words in one block (over {ManyWords})"));
        if (m.cut) Flag(1, "a cut line: \"" + Short(m.given, 60) + "\" shows \"" + Short(m.drawn, 60) + "\" (" + m.cutWhy + ")");   // 16 Nov 2026
        m.severity = severity;
        m.reasons = string.Join("; ", why);
    }

    // ------------------------------------------------------------------ the words

    static readonly Regex Tags = new Regex("<[^<>]*>", RegexOptions.Compiled);
    static readonly Regex WholeColour = new Regex(@"^\s*<color=([^>]+)>(.*)</color>\s*$", RegexOptions.Compiled | RegexOptions.Singleline);
    static readonly Regex WholeBold = new Regex(@"^\s*<b>(.*)</b>\s*$", RegexOptions.Compiled | RegexOptions.Singleline);
    static readonly Regex HeavyName = new Regex("Bold|Black|Heavy|SemiBold|Semibold|Medium|ExtraBold", RegexOptions.Compiled);
    static readonly Regex Buttons = new Regex(@"\b(Square|Triangle|Cross|Circle|R1|R2|R3|L1|L2|L3|Options|Share|Touchpad|LB|RB|LT|RT|Menu|View)\b", RegexOptions.Compiled);

    // 1 Nov 2026 (N081): a rich-text tag as TextMesh Pro writes one (<sprite name="...">, <b>, </color>, <#ff0000>, <size=80%>):
    // drawn as letters by a text with rich text off. A "<" before a space or a digit ("< 3 left") is a word, not a tag.
    static readonly Regex TagLike = new Regex(@"<\/?[A-Za-z#][^<>]{0,80}>", RegexOptions.Compiled);

    /// <summary>The first rich-text tag in <paramref name="text"/> ("" for none): drawn as letters where rich text is off.</summary>
    public static string RawTag(string text)
    {
        if (string.IsNullOrEmpty(text) || text.IndexOf('<') < 0) return "";
        Match m = TagLike.Match(text);
        return m.Success ? m.Value : "";
    }

    // Rich text stripped: a tag is nothing on the screen, except a line break, which is a space between words.
    static string Strip(string rich) =>
        Squash(Tags.Replace(rich, match => match.Value.StartsWith("<br", StringComparison.OrdinalIgnoreCase) ? " " : ""));

    // One space between words, none at the ends, no invisible characters.
    static string Squash(string s)
    {
        var b = new StringBuilder(s.Length);
        bool space = true;
        foreach (char c in s)
        {
            if (c == '\u200B' || c == '\uFEFF') continue;   // a zero-width space, a byte-order mark: nothing on the screen
            if (char.IsWhiteSpace(c)) { if (!space) { b.Append(' '); space = true; } }
            else { b.Append(c); space = false; }
        }
        return b.ToString().TrimEnd();
    }

    // "<color=#7fd3a8>Fixed!</color>": the whole text in one colour tag, so that is its colour.
    static bool WholeColourTag(string rich, out Color colour)
    {
        colour = Color.white;
        Match m = WholeColour.Match(rich);
        if (!m.Success || m.Groups[2].Value.IndexOf("</color>", StringComparison.Ordinal) >= 0) return false;
        return ColorUtility.TryParseHtmlString(m.Groups[1].Value.Trim().Trim('"'), out colour);
    }

    static bool WholeBoldTag(string rich)
    {
        Match m = WholeBold.Match(rich);
        return m.Success && m.Groups[1].Value.IndexOf("</b>", StringComparison.Ordinal) < 0;
    }

    // ------------------------------------------------------------------ where and how faint

    // Behind the camera: the point lies on the camera's side of its near plane (nothing for an overlay canvas).
    static bool Behind(Camera cam, Vector3 world)
    {
        if (cam == null) return false;
        Transform t = cam.transform;
        return Vector3.Dot(world - t.position, t.forward) <= cam.nearClipPlane;
    }

    // Every CanvasGroup up the parents fades the text (a group that ignores its parents stops the walk, as Unity does).
    static float GroupAlpha(Transform t)
    {
        float alpha = 1f;
        for (Transform p = t; p != null; p = p.parent)
        {
            CanvasGroup g = p.GetComponent<CanvasGroup>();
            if (g == null || !g.enabled) continue;
            alpha *= g.alpha;
            if (g.ignoreParentGroups) break;
        }
        return alpha;
    }

    // ------------------------------------------------------------------ who draws it

    // The nearest script up the parents that isn't TextMesh Pro's or Unity's own: the file a reader opens to change the
    // words. "" when the script that built the canvas isn't above it (HudCorners builds its canvas at the root).
    static string OwnerOf(Transform t)
    {
        for (Transform p = t; p != null; p = p.parent)
            foreach (MonoBehaviour behaviour in p.GetComponents<MonoBehaviour>())
            {
                if (behaviour == null) continue;   // a missing script
                Type type = behaviour.GetType();
                string ns = type.Namespace ?? "";
                if (ns.StartsWith("TMPro", StringComparison.Ordinal) || ns.StartsWith("UnityEngine", StringComparison.Ordinal)
                    || ns.StartsWith("Unity.", StringComparison.Ordinal)) continue;
                // 16 Nov 2026 (round 1b): a script declared inside another (RecapPhone's WheelGlide on its scroll, its RootWatch) is
                // that file's helper: the owner is the outer one, the file a reader opens.
                while (type.DeclaringType != null) type = type.DeclaringType;
                return type.Name;
            }
        return "";
    }

    // Canvas/.../Label; a long path keeps its root and its last three names (the leaf and what holds it are what a reader looks for).
    static string PathOf(Transform t)
    {
        var names = new List<string>();
        for (Transform p = t; p != null; p = p.parent) names.Add(p.name);
        names.Reverse();
        string path = string.Join("/", names);
        if (path.Length <= 120 || names.Count < 5) return path;
        return names[0] + "/.../" + names[names.Count - 3] + "/" + names[names.Count - 2] + "/" + names[names.Count - 1];
    }

    // ------------------------------------------------------------------ the colour behind the words

    static readonly int[] HistR = new int[256], HistG = new int[256], HistB = new int[256];

    static void Background(Color32[] pixels, int sw, int sh, float kx, float ky, float x0, float y0, float x1, float y1, Color ink,
        out Color background, out bool known, out float glyphShare)
    {
        background = Color.black;
        known = false;
        glyphShare = 0f;
        int px0 = Mathf.Clamp(Mathf.FloorToInt((x0 - Margin) * kx), 0, sw - 1), px1 = Mathf.Clamp(Mathf.CeilToInt((x1 + Margin) * kx), 0, sw - 1);
        int py0 = Mathf.Clamp(Mathf.FloorToInt((y0 - Margin) * ky), 0, sh - 1), py1 = Mathf.Clamp(Mathf.CeilToInt((y1 + Margin) * ky), 0, sh - 1);
        if (px1 < px0 || py1 < py0) return;
        long area = (long)(px1 - px0 + 1) * (py1 - py0 + 1);
        int step = area > SampleBudget ? Mathf.CeilToInt(Mathf.Sqrt(area / (float)SampleBudget)) : 1;
        Array.Clear(HistR, 0, 256);
        Array.Clear(HistG, 0, 256);
        Array.Clear(HistB, 0, 256);
        float ir = ink.r, ig = ink.g, ib = ink.b, limit = GlyphDistance * GlyphDistance;
        int total = 0, glyphs = 0;
        for (int y = py0; y <= py1; y += step)
        {
            int row = y * sw;
            for (int x = px0; x <= px1; x += step)
            {
                Color32 c = pixels[row + x];
                total++;
                float dr = c.r / 255f - ir, dg = c.g / 255f - ig, db = c.b / 255f - ib;
                if (dr * dr + dg * dg + db * db < limit) { glyphs++; continue; }
                HistR[c.r]++;
                HistG[c.g]++;
                HistB[c.b]++;
            }
        }
        if (total == 0) return;
        glyphShare = glyphs / (float)total;
        int rest = total - glyphs;
        if (rest == 0 || rest < KnownShare * total) return;   // the words fill their box: nothing behind them to read
        background = new Color(Median(HistR, rest) / 255f, Median(HistG, rest) / 255f, Median(HistB, rest) / 255f, 1f);
        known = true;
    }

    static int Median(int[] histogram, int count)
    {
        int half = (count + 1) / 2, seen = 0;
        for (int v = 0; v < 256; v++)
        {
            seen += histogram[v];
            if (seen >= half) return v;
        }
        return 255;
    }

    // WCAG 2: relative luminance from sRGB, the ratio (lighter + .05) / (darker + .05).
    static float Contrast(Color a, Color b)
    {
        float la = Luminance(a), lb = Luminance(b);
        return (Mathf.Max(la, lb) + .05f) / (Mathf.Min(la, lb) + .05f);
    }

    static float Luminance(Color c) => .2126f * Linear(c.r) + .7152f * Linear(c.g) + .0722f * Linear(c.b);
    static float Linear(float srgb) => srgb <= .03928f ? srgb / 12.92f : Mathf.Pow((srgb + .055f) / 1.055f, 2.4f);

    // ------------------------------------------------------------------ 16 Nov 2026 (round 1): a cut line (the header)

    static TextMeshPro whole;   // the scan's own TextMesh Pro: a label's words parsed with no box and no limits, never drawn

    /// <summary>
    /// What <paramref name="text"/> really drew, and whether that is all of its words: sets m.drawn, m.given, and m.cut with
    /// m.cutWhy. Parsed again from its own words first (ForceMeshUpdate, forced to parse: something may have measured another
    /// string on it since its last draw).
    /// </summary>
    static void Whole(TMP_Text text, TextMeasure m, Camera main)
    {
        if (text.overflowMode == TextOverflowModes.Page || text.overflowMode == TextOverflowModes.Linked) return;   // the rest is shown elsewhere
        text.ForceMeshUpdate(false, true);
        TMP_TextInfo info = text.textInfo;
        if (info == null) return;
        int count = Mathf.Min(info.characterCount, info.characterInfo != null ? info.characterInfo.Length : 0);
        if (text.maxVisibleCharacters < count || text.firstVisibleCharacter > 0) { m.cutWhy = "still revealing"; return; }   // a typewriter isn't done
        Ink(info, count, text.maxVisibleLines, out string shows, out string drawnInk, out int drawnSprites);
        m.drawn = shows;

        TextMeshPro full = WholeReader();
        if (full == null) return;
        full.font = text.font;
        full.fontStyle = text.fontStyle;
        full.fontSize = text.fontSize > 0f ? text.fontSize : 36f;
        full.richText = text.richText;
        full.parseCtrlCharacters = text.parseCtrlCharacters;
        full.spriteAsset = text.spriteAsset;
        full.isRightToLeftText = text.isRightToLeftText;
        full.text = text.text;
        full.ForceMeshUpdate(true, true);
        TMP_TextInfo all = full.textInfo;
        int allCount = all != null ? Mathf.Min(all.characterCount, all.characterInfo != null ? all.characterInfo.Length : 0) : 0;
        Ink(all, allCount, int.MaxValue, out string given, out string givenInk, out int givenSprites);
        m.given = given;

        if (drawnInk != givenInk || drawnSprites < givenSprites)
        {
            m.cut = true;
            m.cutWhy = drawnInk.Length == 0 && drawnSprites == 0 ? "TextMesh Pro drew none of it: its box is too small for one line"
                : drawnInk.EndsWith("…", StringComparison.Ordinal) && !givenInk.EndsWith("…", StringComparison.Ordinal) ? "the ellipsis TextMesh Pro added"
                : info.lineCount > text.maxVisibleLines ? Inv($"its lines past the {text.maxVisibleLines} it may show")
                : Inv($"{drawnInk.Length} of its {givenInk.Length} letters drawn");
            return;
        }
        if (!(text is TextMeshProUGUI)) return;

        // Clipped: by its own rect in Masking mode, or by a mask over it (RectMask2D, Mask) that isn't a window onto more.
        Canvas canvas = text.canvas;
        Canvas root = canvas != null ? canvas.rootCanvas : null;
        Camera cam = root == null || root.renderMode == RenderMode.ScreenSpaceOverlay ? null : root.worldCamera != null ? root.worldCamera : main;
        float tolerance = Mathf.Max(2f, .15f * m.px1080 * Screen.height / 1080f);   // a glyph's quad has its padding round its ink
        if (text.overflowMode == TextOverflowModes.Masking)
        {
            RectTransform own = text.rectTransform;
            Vector4 margin = text.margin;
            Rect r = own.rect;
            Rect clip = ScreenRectOf(own, cam, new Rect(r.xMin + margin.x, r.yMin + margin.w, r.width - margin.x - margin.z, r.height - margin.y - margin.w));
            if (InkPast(text, info, count, cam, clip, tolerance, out string side)) { Clipped(m, $"clipped at its own box's {side} edge (Masking)"); return; }
        }
        for (Transform p = text.transform.parent; p != null; p = p.parent)
        {
            Behaviour mask = p.GetComponent<RectMask2D>();
            if (mask == null || !mask.isActiveAndEnabled) mask = p.GetComponent<Mask>();
            if (mask != null && mask.isActiveAndEnabled && p is RectTransform window)
            {
                Rect clip = ScreenRectOf(window, cam, window.rect);
                if (InkPast(text, info, count, cam, clip, tolerance, out string side) && !OntoMore(window, text.transform, cam, clip, side))
                {
                    Clipped(m, $"clipped at the {side} edge of \"{p.name}\"");
                    return;
                }
            }
            if (root != null && p == root.transform) break;
        }
    }

    static void Clipped(TextMeasure m, string why) { m.cut = true; m.cutWhy = why; }

    // A label's characters as TextMesh Pro holds them: shows (readable: within its first lines, whitespace as single spaces,
    // sprites left out), its ink (its visible letters in order, the comparison) and how many sprites it draws.
    static void Ink(TMP_TextInfo info, int count, int lines, out string shows, out string ink, out int sprites)
    {
        var said = new StringBuilder();
        var letters = new StringBuilder();
        sprites = 0;
        for (int i = 0; i < count; i++)
        {
            TMP_CharacterInfo ch = info.characterInfo[i];
            if (ch.lineNumber >= lines) break;
            if (ch.elementType == TMP_TextElementType.Sprite) { if (ch.isVisible) sprites++; continue; }
            char c = ch.character;
            said.Append(char.IsWhiteSpace(c) ? ' ' : c);
            if (ch.isVisible && !char.IsWhiteSpace(c)) letters.Append(c);
        }
        shows = Squash(said.ToString());
        ink = letters.ToString();
    }

    // The scan's own TextMesh Pro (made once a session, never drawn: its renderer off, far below the world, hidden).
    static TextMeshPro WholeReader()
    {
        if (whole != null) return whole;
        var go = new GameObject("Review screen - whole words (never drawn)") { hideFlags = HideFlags.HideInHierarchy };
        go.transform.position = new Vector3(0f, -100000f, 0f);
        whole = go.AddComponent<TextMeshPro>();
        MeshRenderer drawn = go.GetComponent<MeshRenderer>();
        if (drawn != null) drawn.enabled = false;
        whole.rectTransform.sizeDelta = new Vector2(100000f, 100000f);
        whole.textWrappingMode = TextWrappingModes.NoWrap;
        whole.overflowMode = TextOverflowModes.Overflow;
        whole.enableAutoSizing = false;
        whole.maxVisibleLines = 99999;
        whole.maxVisibleCharacters = 99999;
        return whole;
    }

    // A rect of r (in its own units) on the screen, px from the bottom left (an unturned UI rect).
    static Rect ScreenRectOf(RectTransform r, Camera cam, Rect local)
    {
        Vector2 a = RectTransformUtility.WorldToScreenPoint(cam, r.TransformPoint(new Vector3(local.xMin, local.yMin, 0f)));
        Vector2 b = RectTransformUtility.WorldToScreenPoint(cam, r.TransformPoint(new Vector3(local.xMax, local.yMax, 0f)));
        return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
    }

    // Whether a drawn letter of text reaches past clip by more than tolerance (screen px), and on which side first.
    static bool InkPast(TMP_Text text, TMP_TextInfo info, int count, Camera cam, Rect clip, float tolerance, out string side)
    {
        side = "";
        Transform t = text.transform;
        for (int i = 0; i < count; i++)
        {
            TMP_CharacterInfo ch = info.characterInfo[i];
            if (!ch.isVisible || ch.lineNumber >= text.maxVisibleLines || char.IsWhiteSpace(ch.character)) continue;
            Vector2 a = RectTransformUtility.WorldToScreenPoint(cam, t.TransformPoint(ch.bottomLeft));
            Vector2 b = RectTransformUtility.WorldToScreenPoint(cam, t.TransformPoint(ch.topRight));
            float x0 = Mathf.Min(a.x, b.x), x1 = Mathf.Max(a.x, b.x), y0 = Mathf.Min(a.y, b.y), y1 = Mathf.Max(a.y, b.y);
            if (y0 < clip.yMin - tolerance) side = "bottom";
            else if (y1 > clip.yMax + tolerance) side = "top";
            else if (x0 < clip.xMin - tolerance) side = "left";
            else if (x1 > clip.xMax + tolerance) side = "right";
            if (side.Length > 0) return true;
        }
        return false;
    }

    // A mask that is a window onto more than itself on that side (its child holding the label runs past it there: a list that
    // scrolls, the Arrange strip, the jar's receipt as it prints): what is past its edge is meant to come into view.
    static bool OntoMore(RectTransform window, Transform label, Camera cam, Rect clip, string side)
    {
        Transform held = label;
        while (held != null && held.parent != window) held = held.parent;
        if (!(held is RectTransform inside)) return false;
        Rect more = ScreenRectOf(inside, cam, inside.rect);
        switch (side)
        {
            case "bottom": return more.yMin < clip.yMin - 1f;
            case "top": return more.yMax > clip.yMax + 1f;
            case "left": return more.xMin < clip.xMin - 1f;
            default: return more.xMax > clip.xMax + 1f;
        }
    }

    // One cut line as a lab's check says it.
    static string CutLine(TextMeasure m) =>
        $"a cut line: \"{Short(m.given, 70)}\" shows as \"{Short(m.drawn, 70)}\" ({m.cutWhy}; {Who(m)})";

    static string Who(TextMeasure m) => (m.owner.Length > 0 ? m.owner : "no script above it, under \"" + m.root + "\"") + ": " + m.path;

    // ------------------------------------------------------------------ 16 Nov 2026 (round 1): a fact said twice (the header)

    const float DrawnAtOnce = .5f;    // a label at least half there (its alpha) is drawn
    const float InkShown = .015f;     // ...and some of its ink is in the photo (a label under the phone has none)

    // Every pair of labels drawn at once on a canvas with the same words: a finding, unless the two are one (copies over each
    // other) or the allow-list lets them be.
    static void SaidTwice(PhotoCheck photo)
    {
        var said = new List<(string words, TextMeasure m)>();
        foreach (TextMeasure m in photo.items)
        {
            if (m == null || m.kind != "ugui" || m.alpha < DrawnAtOnce || m.glyphShare < InkShown) continue;
            if (!string.IsNullOrEmpty(m.under)) continue;   // round 1b: a solid graphic of a canvas drawn after it holds all of its box
            string words = Said(m.drawn.Length > 0 ? m.drawn : m.text);
            if (words.Length > 0) said.Add((words, m));
        }
        for (int i = 0; i < said.Count; i++)
            for (int j = i + 1; j < said.Count; j++)
            {
                if (said[i].words != said[j].words) continue;
                TextMeasure a = said[i].m, b = said[j].m;
                if (OneOverTheOther(a, b)) continue;
                string pair = $"\"{Short(a.drawn.Length > 0 ? a.drawn : a.text, 60)}\" ({Who(a)}) and ({Who(b)})";
                if (Allowed(said[i].words, a, b, out string reason)) photo.allowed.Add(pair + ": " + reason);
                else photo.doubles.Add("said twice on one screen: " + pair);
            }
    }

    /// <summary>A label's words as they are compared (16 Nov 2026): lower case, punctuation as spaces ($, +, % and a word's
    /// apostrophe kept; round 1b: a point or a comma between two digits too, so "1.0x" and "$1,250" are one number each), one
    /// space between; "" for a label of one word or of short numbers only (ignored).</summary>
    public static string Said(string words)
    {
        if (string.IsNullOrEmpty(words)) return "";
        var b = new StringBuilder(words.Length);
        string lower = words.ToLowerInvariant();
        for (int i = 0; i < lower.Length; i++)
        {
            char c = lower[i] == '’' ? '\'' : lower[i];
            bool inANumber = (c == '.' || c == ',') && i > 0 && i + 1 < lower.Length && char.IsDigit(lower[i - 1]) && char.IsDigit(lower[i + 1]);
            b.Append(char.IsLetterOrDigit(c) || c == '$' || c == '+' || c == '%' || c == '\'' || inANumber ? c : ' ');
        }
        string[] parts = b.ToString().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        var kept = new List<string>();
        bool anyWord = false;
        foreach (string part in parts)
        {
            string w = part.Trim('\'');
            if (w.Length == 0) continue;
            kept.Add(w);
            bool shortNumber = w.Length < 3 && w.TrimStart('+', '$').All(char.IsDigit);
            if (!shortNumber) anyWord = true;
        }
        return kept.Count < 2 || !anyWord ? "" : string.Join(" ", kept);
    }

    // Two copies of one label over each other (a shadow under its words, a card's two faces): over half of the smaller's box shared.
    static bool OneOverTheOther(TextMeasure a, TextMeasure b)
    {
        float w = Mathf.Min(a.x + a.w, b.x + b.w) - Mathf.Max(a.x, b.x), h = Mathf.Min(a.y + a.h, b.y + b.h) - Mathf.Max(a.y, b.y);
        if (w <= 0f || h <= 0f) return false;
        return w * h > .5f * Mathf.Min(a.w * a.h, b.w * b.h);
    }

    // THE ALLOW-LIST: the same words in two labels that are right as they are. Short; each line says why.
    static bool Allowed(string words, TextMeasure a, TextMeasure b, out string reason)
    {
        // Two tickets on the rail: each is its own order, so two coffees are two jobs ("Coffee to make" on both).
        if (a.owner == "JobTicket" && b.owner == "JobTicket") { reason = "two tickets, two orders"; return true; }
        // A verdict's name on the day's bars and on a review that has it (a legend and its item), or on two reviews (Reviews).
        if (a.owner == "RecapPhone" && b.owner == "RecapPhone" && Verdicts.Contains(words)) { reason = "a verdict on the bars and on a review"; return true; }
        reason = "";
        return false;
    }

    static readonly HashSet<string> Verdicts = new HashSet<string>(RecapPhone.VerdictOrder.Select(v => Said(RecapPhone.VerdictWord(v))).Where(s => s.Length > 0));

    // ------------------------------------------------------------------ 16 Nov 2026 (round 1b): what is over a label (the header)

    const float OpaqueFrom = .98f;    // a graphic at least this solid (its colour, its groups) hides what is under it
    const float CoverSlack = 1f;      // px: a label's box may reach this far past its cover's edge and still be under it

    // A filled, solid graphic of an overlay canvas: its canvas's place in the drawing order and its box on the screen (px from the
    // bottom left, in Screen units, cut to the masks above it).
    sealed class Cover
    {
        public int order;
        public float x0, y0, x1, y1;
        public string path = "";
    }

    static readonly Vector3[] CoverCorners = new Vector3[4];

    // Every graphic that can hide a label on a canvas under its own, read once a photo.
    static List<Cover> Covers()
    {
        var covers = new List<Cover>();
        foreach (Graphic g in UnityEngine.Object.FindObjectsByType<Graphic>(FindObjectsInactive.Exclude))
        {
            if (g == null || !g.isActiveAndEnabled || g is TMP_Text || !Filled(g)) continue;
            Canvas canvas = g.canvas;
            if (canvas == null || !canvas.isActiveAndEnabled) continue;
            Canvas root = canvas.rootCanvas != null ? canvas.rootCanvas : canvas;
            if (!root.isActiveAndEnabled || !DrawnAsOverlay(root)) continue;
            if (g.canvasRenderer == null || g.canvasRenderer.cull) continue;
            if (g.color.a * GroupAlpha(g.transform) * g.canvasRenderer.GetAlpha() < OpaqueFrom) continue;
            if (!ScreenBox(g.rectTransform, out float x0, out float y0, out float x1, out float y1)) continue;
            // A mask above it draws only what is inside the mask's own box (the phone's cards, scrolled past its screen's edge).
            bool any = true;
            for (Transform p = g.transform.parent; p != null && any; p = p.parent)
            {
                bool masks = (p.TryGetComponent(out RectMask2D window) && window.isActiveAndEnabled)
                             || (p.TryGetComponent(out Mask mask) && mask.isActiveAndEnabled);
                if (!masks || !(p is RectTransform frame)) continue;
                if (!ScreenBox(frame, out float mx0, out float my0, out float mx1, out float my1)) { any = false; break; }
                x0 = Mathf.Max(x0, mx0); y0 = Mathf.Max(y0, my0); x1 = Mathf.Min(x1, mx1); y1 = Mathf.Min(y1, my1);
                any = x1 > x0 && y1 > y0;
            }
            if (!any) continue;
            covers.Add(new Cover { order = Order(canvas), x0 = x0, y0 = y0, x1 = x1, y1 = y1, path = PathOf(g.transform) });
        }
        return covers;
    }

    // The solid graphic of a canvas drawn after this label's that holds all of its box ("" when none). The world's lettering and
    // a camera's canvas are drawn before every overlay canvas; two graphics of one canvas, or of two canvases with one order,
    // aren't judged (the order inside a canvas is its hierarchy's, and a label over its own card is the usual case).
    static string Under(TMP_Text text, TextMeasure m, List<Cover> covers)
    {
        if (covers == null || covers.Count == 0 || m == null) return "";
        int order = int.MinValue;
        if (text is TextMeshProUGUI && text.canvas != null)
        {
            Canvas root = text.canvas.rootCanvas != null ? text.canvas.rootCanvas : text.canvas;
            if (DrawnAsOverlay(root)) order = Order(text.canvas);
        }
        foreach (Cover c in covers)
            if (c.order > order && c.x0 <= m.x + CoverSlack && c.y0 <= m.y + CoverSlack
                && c.x1 >= m.x + m.w - CoverSlack && c.y1 >= m.y + m.h - CoverSlack) return c.path;
        return "";
    }

    // An overlay canvas, or a camera's canvas with no camera (Unity draws that one as an overlay): its units are screen pixels.
    static bool DrawnAsOverlay(Canvas root) =>
        root.renderMode == RenderMode.ScreenSpaceOverlay || (root.renderMode == RenderMode.ScreenSpaceCamera && root.worldCamera == null);

    // The sorting order a canvas draws in: its own when it is a root or overrides the sorting, else the one above it that does.
    static int Order(Canvas canvas)
    {
        for (Canvas c = canvas; c != null;)
        {
            if (c.isRootCanvas || c.overrideSorting) return c.sortingOrder;
            Transform up = c.transform.parent;
            c = up != null ? up.GetComponentInParent<Canvas>() : null;
        }
        return 0;
    }

    // A graphic that paints all of its box: a plain image (no sprite), or a sliced or tiled one with its centre filled (a card, a
    // panel, the phone's screen). An icon, a ring, a radial fill and a picture may have holes: they hide nothing here. Nor does a
    // mask's own shape when the mask doesn't show it.
    static bool Filled(Graphic g)
    {
        if (g.TryGetComponent(out Mask mask) && mask.enabled && !mask.showMaskGraphic) return false;
        if (g is Image image)
            return image.sprite == null || ((image.type == Image.Type.Sliced || image.type == Image.Type.Tiled) && image.fillCenter);
        return g is RawImage raw && raw.texture == null;
    }

    // A rect's box on the screen for an overlay canvas (its world units are screen pixels); false for one of no size.
    static bool ScreenBox(RectTransform rect, out float x0, out float y0, out float x1, out float y1)
    {
        rect.GetWorldCorners(CoverCorners);
        x0 = y0 = float.MaxValue;
        x1 = y1 = float.MinValue;
        for (int i = 0; i < 4; i++)
        {
            Vector3 p = CoverCorners[i];
            x0 = Mathf.Min(x0, p.x); y0 = Mathf.Min(y0, p.y); x1 = Mathf.Max(x1, p.x); y1 = Mathf.Max(y1, p.y);
        }
        return !float.IsNaN(x0) && !float.IsNaN(y0) && !float.IsNaN(x1) && !float.IsNaN(y1) && x1 - x0 >= 1f && y1 - y0 >= 1f;
    }

    // ------------------------------------------------------------------ the files

    // One block of the folder's text-check.txt: the photo's line, then one line per flagged text.
    static string Block(PhotoCheck photo)
    {
        var b = new StringBuilder();
        b.AppendLine(Inv($"{photo.name}: {photo.texts} texts, S1 {photo.s1}, S2 {photo.s2}, S3 {photo.s3}, cut {photo.cuts.Count}, said twice {photo.doubles.Count}"));
        foreach (TextMeasure m in photo.items)
            if (m.severity > 0) b.AppendLine("  " + Line(m));
        foreach (string cut in photo.cuts) b.AppendLine("  [CUT] " + cut);          // 16 Nov 2026 (round 1)
        foreach (string twice in photo.doubles) b.AppendLine("  [TWICE] " + twice);
        foreach (string let in photo.allowed) b.AppendLine("  [twice, allowed] " + let);
        return b.ToString();
    }

    /// <summary>One flagged text as text-check.txt prints it: [S2] 21 px, contrast 3.4, thin, "Hold R2 to wipe" (HudCorners: Canvas/.../Label).</summary>
    public static string Line(TextMeasure m)
    {
        var b = new StringBuilder();
        b.Append(Inv($"[S{m.severity}] {m.px1080:0} px, contrast "));
        b.Append(m.contrast > 0f ? m.contrast.ToString("0.0", CultureInfo.InvariantCulture) : "?");
        b.Append(", ");
        if (m.thin) b.Append("thin, ");
        if (m.outlined) b.Append("outlined, ");
        if (!string.IsNullOrEmpty(m.buttonWords)) b.Append("button word " + m.buttonWords + (m.buttonLowConfidence ? " (low confidence)" : "") + ", ");
        if (m.words > ManyWords) b.Append(Inv($"{m.words} words, "));
        b.Append("\"" + Short(m.text, 80) + "\" (");
        b.Append(!string.IsNullOrEmpty(m.owner) ? m.owner : "no script above it, under \"" + m.root + "\"");
        b.Append(": " + m.path + ")");
        if (!string.IsNullOrEmpty(m.under)) b.Append(" [hidden under " + m.under + "]");   // 16 Nov 2026 (round 1b)
        return b.ToString();
    }

    // The photo with a 2 px box round each flagged text, on the copy of the pixels already read (the photo stays as it was).
    static void SaveMarked(Color32[] pixels, int sw, int sh, float kx, float ky, PhotoCheck photo, string file)
    {
        foreach (TextMeasure m in photo.items)
        {
            if (m.severity == 0) continue;
            Color32 colour = m.severity == 1 ? new Color32(235, 45, 45, 255) : m.severity == 2 ? new Color32(255, 160, 0, 255) : new Color32(255, 230, 0, 255);
            Box(pixels, sw, sh, Mathf.RoundToInt((m.x - Margin) * kx), Mathf.RoundToInt((m.y - Margin) * ky),
                Mathf.RoundToInt((m.x + m.w + Margin) * kx), Mathf.RoundToInt((m.y + m.h + Margin) * ky), colour);
        }
        Texture2D marked = null;
        try
        {
            marked = new Texture2D(sw, sh, TextureFormat.RGB24, false);
            marked.SetPixels32(pixels);
            marked.Apply(false, false);
            File.WriteAllBytes(file, marked.EncodeToJPG(85));
        }
        finally
        {
            if (marked != null)
            {
                if (Application.isPlaying) UnityEngine.Object.Destroy(marked);
                else UnityEngine.Object.DestroyImmediate(marked);
            }
        }
    }

    // A 2 px box, kept inside the photo's edges.
    static void Box(Color32[] pixels, int sw, int sh, int x0, int y0, int x1, int y1, Color32 colour)
    {
        x0 = Mathf.Clamp(x0, 0, sw - 1); x1 = Mathf.Clamp(x1, 0, sw - 1);
        y0 = Mathf.Clamp(y0, 0, sh - 1); y1 = Mathf.Clamp(y1, 0, sh - 1);
        if (x1 <= x0 || y1 <= y0) return;
        for (int t = 0; t < 2; t++)
        {
            int ya = Mathf.Min(y0 + t, sh - 1), yb = Mathf.Max(y1 - t, 0);
            for (int x = x0; x <= x1; x++) { pixels[ya * sw + x] = colour; pixels[yb * sw + x] = colour; }
            int xa = Mathf.Min(x0 + t, sw - 1), xb = Mathf.Max(x1 - t, 0);
            for (int y = y0; y <= y1; y++) { pixels[y * sw + xa] = colour; pixels[y * sw + xb] = colour; }
        }
    }

    // ------------------------------------------------------------------ a photo by hand (Play mode)

    /// <summary>
    /// Photographs the Game view at the end of this frame, saves it as Logs/Review/screens-&lt;date&gt;/&lt;time&gt;-&lt;name&gt;.jpg
    /// and checks its words: for a sweep by hand (Fixit Fidget › Review › Screens 2). Play mode only.
    /// </summary>
    public static void SnapNow(string name)
    {
        try
        {
            if (!Application.isPlaying)
            {
                Debug.LogWarning($"{Tag} SnapNow needs Play mode: nothing is drawn to photograph otherwise.");
                return;
            }
            Runner.Get().StartCoroutine(Runner.Snap(string.IsNullOrEmpty(name) ? "manual" : name));
        }
        catch (Exception e) { Debug.LogWarning($"{Tag} The photo wasn't taken ({e.Message})."); }
    }

    // A hidden object that outlives scene loads, so a sweep by hand can photograph across them; made on the first call.
    sealed class Runner : MonoBehaviour
    {
        internal static Runner instance;

        internal static Runner Get()
        {
            if (instance != null) return instance;
            var go = new GameObject("Review screen (runtime, hidden)") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(go);
            instance = go.AddComponent<Runner>();
            return instance;
        }

        internal static IEnumerator Snap(string name)
        {
            yield return new WaitForEndOfFrame();
            Texture2D shot = null;
            try
            {
                shot = ScreenCapture.CaptureScreenshotAsTexture();
                string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "Review",
                    "screens-" + DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)));
                Directory.CreateDirectory(folder);
                string file = DateTime.Now.ToString("HHmmss", CultureInfo.InvariantCulture) + "-" + SafeName(name);
                File.WriteAllBytes(Path.Combine(folder, file + ".jpg"), shot.EncodeToJPG(90));
                Result r = Scan(shot, folder, file);
                Debug.Log($"{Tag} {file}.jpg: {r.texts} texts, S1 {r.s1}, S2 {r.s2}, S3 {r.s3}. {folder}");
            }
            catch (Exception e) { Debug.LogWarning($"{Tag} The photo wasn't taken ({e.Message})."); }
            finally { if (shot != null) Destroy(shot); }
        }
    }

    // ------------------------------------------------------------------ helpers

    static string SafeName(string name)
    {
        var b = new StringBuilder(name.Length);
        foreach (char c in name) b.Append(Array.IndexOf(Path.GetInvalidFileNameChars(), c) >= 0 || c == ' ' ? '-' : c);
        return b.Length > 0 ? b.ToString() : "manual";
    }

    static float Round(float value, float scale) => float.IsNaN(value) || float.IsInfinity(value) ? 0f : Mathf.Round(value * scale) / scale;

    static string Short(string s, int max) => s.Length <= max ? s : s.Substring(0, max - 3) + "...";

    // Numbers in files are written the same on every machine (a comma for a decimal point would break the gather's reading).
    static string Inv(FormattableString s) => s.ToString(CultureInfo.InvariantCulture);
}
