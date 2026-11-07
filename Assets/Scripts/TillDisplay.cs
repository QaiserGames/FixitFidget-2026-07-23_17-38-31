using System.Collections.Generic;
using UnityEngine;

// ---------------------------------------------------------------------------
// THE TILL'S DISPLAY, LIVE (1 Nov 2026, his playtest)
//
// His note (N075, 18:10): "This doesn't need to just be locked on four fifty." The till's two green displays (Ace's on the
// tower's front, the customers' on its back) are one picture, CF_TillScreen.png, drawn on 24 Oct for art audit a34 ("a price
// on the screen": Tools/Blender/cafe_art_fix_textures.py, draw_till), so they read TOTAL $ 4.50 all day, every day. Nothing
// drove them. This does, with no change to the scene, the model or the picture's file:
//   * at load it finds the till by its screen's material (CF_TillScreen, on CashRegister.fbx's "Register v4" in the café) and
//     gives that one slot a copy of the material whose picture is a copy of the original, read back once, so "TOTAL" and the
//     "$" stay exactly as drawn;
//   * the digits are drawn again in code whenever the amount changes, in the original's own seven-segment style (the same
//     segments, slant, colours and decimal point as draw_till), right-aligned where the 4.50 was, smaller when there are more;
//   * the amount (1 Nov): the drink in Ace's hands (being made), else the oldest drink still owed (the order the machine serves
//     first), else today's last sale (the pay of the last payment, Juice.Paid, without its tip), else 0.00. (7 Nov: see below.)
// Prices are whole dollars in the data (a latte $6), so the till reads 6.00; a repair's pay reads 75.00.
// If the material isn't found (another scene, a renamed material) nothing happens. Safe to run again (the title's reload runs
// every scene hook again): a till that already has one is left alone.
// Checks: the HUD lab (Fixit Fidget › HUD › …) reads Reading and photographs the till.
//
// 7 NOV 2026 (Round 3, fix 3.7; his playtest of 6 Nov, M51: "I see that on the register. It goes from 0 to 6, which really feels
// weird."). Day 2, first person, Grace's camera just taken: the till read 0.00, then 6.00, her latte's $6, called from her seat
// while he carried the camera. It jumped to a drink owed with nothing saying what was rung, and never showed the camera at all.
// The amount above (a drink in hand, else the oldest drink owed) is gone. The till rings as a till does now:
//   * AN ORDER TAKEN: when the talk takes a customer's job (CustomerBrain.WasAccepted), it counts up from 0.00 to that customer's
//     whole order, a key's tick a step ("till.key"): the repair at its Perfect price (what the pay pop's "Perfect pays $75" says;
//     the grade decides the pay later) plus the drink they've ordered; a drink order alone is its drink. A drink they call for
//     later from their seat adds to their order: the till shows their order and counts on to the new total (75.00 → 81.00 for
//     Grace's latte), so the drink is rung as hers, on her camera.
//   * PAID: when the money comes (Juice.Paid: a repair handed back, a drink served), it rings that pay without the tip (the tip
//     goes in the jar), a quick count and the till's ring ("till.ring").
//   * BETWEEN CUSTOMERS: it holds the last thing rung, so after a payment the last sale, never a drink owed. An order shown whose
//     customer leaves without paying (a storm-out) goes back to the last sale, as a till voids it. Each day opens on 0.00.
// The first look after the till wakes rings nobody (anyone already taken on was rung before; a lab that starts mid-day).
// Sounds: two placeholder cues made in code (PlaceholderSounds), silent until the sound bank has files for them.
// Checks: the till lab (Fixit Fidget › Days › Lab - The till rings the order (Day 2): TillCheck) and the HUD lab.
// ---------------------------------------------------------------------------
[DisallowMultipleComponent]
public sealed class TillDisplay : MonoBehaviour
{
    public const string ScreenMaterial = "CF_TillScreen";

    /// <summary>The café's till display (the first found), for the checks; null without one.</summary>
    public static TillDisplay Main { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => Main = null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        foreach (MeshRenderer r in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (r == null || r.GetComponent<TillDisplay>() != null) continue;
            if (SlotOf(r) >= 0) r.gameObject.AddComponent<TillDisplay>();
        }
    }

    static int SlotOf(Renderer r)
    {
        Material[] mats = r.sharedMaterials;
        for (int i = 0; i < mats.Length; i++)
            if (mats[i] != null && mats[i].name.StartsWith(ScreenMaterial, System.StringComparison.Ordinal)) return i;
        return -1;
    }

    // ------------------------------------------------------------------ the picture

    // draw_till's picture, in its own pixels (512 x 160, y down): the display's green, the lit and unlit segments; the digits'
    // band and the room they may take (right of TOTAL and the $, left of the rim).
    const float W0 = 512f, H0 = 160f;
    const float DigitW = 74f, DigitH = 104f, Stroke = 13f, Pitch = 104f, Top = 28f, RightEdge = 452f, LeftLimit = 140f;
    const float Slant = .12f;
    static readonly Color32 Lcd = new Color32(0xA9, 0xCF, 0x8E, 255), Lit = new Color32(0x1E, 0x3A, 0x24, 255), Off = new Color32(0x9A, 0xC3, 0x80, 255);
    static readonly Rect Cleared = Rect.MinMaxRect(146f, 14f, 505f, 146f);   // the digits' area, inside the 6 px rim, clear of TOTAL and the $
    static readonly Dictionary<char, string> Segments = new Dictionary<char, string>
    {
        { '0', "abcdef" }, { '1', "bc" }, { '2', "abged" }, { '3', "abgcd" }, { '4', "fgbc" }, { '5', "afgcd" }, { '6', "afgedc" },
        { '7', "abc" }, { '8', "abcdefg" }, { '9', "abcdfg" },
    };

    MeshRenderer target;
    int slot = -1;
    Material original, live;
    Texture2D picture;
    Color32[] basePixels, pixels;
    int width, height;
    float nextLook;

    // ---- 7 Nov 2026 (fix 3.7): ringing (see the header) ----
    /// <summary>How long a ring counts, seconds: an order (in the talk's moment) and a payment (quicker); the most key ticks in one.</summary>
    public const float OrderSeconds = .7f, PaidSeconds = .4f;
    public const int MostSteps = 12;

    // What the till has rung for one customer today: their order (cents) and the drink order last rung on it (its DrinkOrderedAt).
    sealed class Tab { public int cents; public float drinkAt = float.NaN; }
    readonly Dictionary<CustomerBrain, Tab> tabs = new Dictionary<CustomerBrain, Tab>();
    readonly List<CustomerBrain> gone = new List<CustomerBrain>();
    int shown = int.MinValue;            // what the face shows now, cents
    int ringFrom, ringTo, ringSteps, ringStep = -1;
    float ringStart, ringSeconds;
    bool ringing, ringIsPay, showingOrder, primed;
    CustomerBrain shownFor;              // whose order the face shows (null: a sale, or nothing rung yet today)
    int lastSale, day = int.MinValue;    // today's last pay without its tip, cents

    /// <summary>What the display reads now ("6.00"), or "" before it has drawn.</summary>
    public string Reading { get; private set; } = "";
    /// <summary>The display's face as drawn now (the checks save it beside their photos).</summary>
    public Texture2D Picture => picture;
    /// <summary>Where the face is going, cents: the ring's total while it counts, else what it shows.</summary>
    public int Target => ringing ? ringTo : Mathf.Max(0, shown);
    /// <summary>A ring is counting up now.</summary>
    public bool IsCounting => ringing;
    /// <summary>Whose order the face shows, or null (a sale, or nothing rung yet today).</summary>
    public CustomerBrain ShownFor => showingOrder ? shownFor : null;
    /// <summary>Today's last sale (the last pay, without its tip), cents; 0 before the day's first.</summary>
    public int LastSaleCents => lastSale;
    /// <summary>What the till has rung for this customer today (their whole order so far, cents), or -1 for nothing.</summary>
    public int RungFor(CustomerBrain c)
    {
        if (c == null) return -1;
        Tab tab;
        return tabs.TryGetValue(c, out tab) ? tab.cents : -1;
    }
    /// <summary>Key ticks, orders rung and payments rung since the till woke (the labs count them).</summary>
    public int Ticks { get; private set; }
    public int OrdersRung { get; private set; }
    public int PaymentsRung { get; private set; }

    /// <summary>A job's Perfect price, whole dollars (what the pay pop's "Perfect pays $75" says); 0 for none.</summary>
    public static int PerfectPrice(JobBase job) =>
        job != null && job.Payout > 0 ? Mathf.RoundToInt(job.Payout * JobBase.PayMultiplier(JobGrade.Perfect)) : 0;

    /// <summary>A customer's whole order as it stands now, cents: their job at its Perfect price, plus the drink they've ordered.</summary>
    public static int OrderCents(CustomerBrain c)
    {
        if (c == null) return 0;
        int dollars = PerfectPrice(c.ActiveJob);
        if (c.HasDrinkOrder && c.WantedDrink != null) dollars += Mathf.Max(0, c.WantedDrink.price);
        return dollars * 100;
    }

    void Awake()
    {
        target = GetComponent<MeshRenderer>();
        slot = target != null ? SlotOf(target) : -1;
        if (slot < 0) { enabled = false; return; }
        original = target.sharedMaterials[slot];
        Texture source = original.HasProperty("_BaseMap") ? original.GetTexture("_BaseMap") : original.mainTexture;
        picture = ReadableCopy(source);
        width = picture.width;
        height = picture.height;
        basePixels = picture.GetPixels32();
        pixels = new Color32[basePixels.Length];
        live = new Material(original) { name = original.name + " (live)" };
        if (live.HasProperty("_BaseMap")) live.SetTexture("_BaseMap", picture);
        else live.mainTexture = picture;
        if (live.HasProperty("_EmissionMap") && original.GetTexture("_EmissionMap") != null) live.SetTexture("_EmissionMap", picture);
        Material[] mats = target.sharedMaterials;
        mats[slot] = live;
        target.sharedMaterials = mats;
        if (Main == null) Main = this;
    }

    void OnEnable() => Juice.Paid += OnPaid;
    void OnDisable() => Juice.Paid -= OnPaid;

    void OnDestroy()
    {
        if (target != null && original != null && slot >= 0 && slot < target.sharedMaterials.Length)
        {
            Material[] mats = target.sharedMaterials;
            if (mats[slot] == live) { mats[slot] = original; target.sharedMaterials = mats; }
        }
        if (live != null) Destroy(live);
        if (picture != null) Destroy(picture);
        if (Main == this) Main = null;
    }

    // Paid (a repair handed back, a drink served): the pay without its tip is today's last sale, rung when its pop shows.
    void OnPaid(Transform who, int amount, int tip, float delay)
    {
        lastSale = Mathf.Max(0, amount) * 100;
        Ring(null, 0, lastSale, true, delay);
    }

    void Update()
    {
        if (picture == null) return;
        int today = DayClock.Instance != null ? DayClock.Instance.Day : 0;
        if (today != day) Morning(today);
        if (Time.unscaledTime >= nextLook)
        {
            nextLook = Time.unscaledTime + .2f;
            Look();
        }
        if (ringing) Step();
    }

    // A new day: nothing rung yet, the face at 0.00 (a till's float, not yesterday's last sale).
    void Morning(int today)
    {
        day = today;
        tabs.Clear();
        lastSale = 0;
        shownFor = null;
        showingOrder = false;
        ringing = false;
        primed = false;
        Show(0);
    }

    // Who has been taken on since the last look (an order to ring), or has called for a drink since (their order grows); an order
    // on the face whose customer has gone without paying goes back to the last sale. Five looks a second: a ring a fifth of a
    // second after the press is the talk's own moment.
    void Look()
    {
        foreach (CustomerBrain c in FindObjectsByType<CustomerBrain>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (c == null || !c.WasAccepted) continue;
            if (!tabs.TryGetValue(c, out Tab tab))
            {
                tab = new Tab { cents = OrderCents(c), drinkAt = c.HasDrinkOrder ? c.DrinkOrderedAt : float.NaN };
                tabs[c] = tab;
                if (primed && tab.cents > 0) Ring(c, 0, tab.cents, false);
                continue;
            }
            if (c.HasDrinkOrder && c.WantedDrink != null && !SameOrder(c.DrinkOrderedAt, tab.drinkAt))
            {
                int before = tab.cents;
                tab.cents += Mathf.Max(0, c.WantedDrink.price) * 100;
                tab.drinkAt = c.DrinkOrderedAt;
                if (primed && tab.cents > before) Ring(c, before, tab.cents, false);
            }
        }
        primed = true;

        if (showingOrder && (shownFor == null || shownFor.IsLeaving))
        {
            // Voided: nobody will pay for what's on the face. Quietly back to the last sale.
            showingOrder = false;
            shownFor = null;
            ringing = false;
            Show(lastSale);
        }
        gone.Clear();
        foreach (KeyValuePair<CustomerBrain, Tab> kv in tabs) if (kv.Key == null) gone.Add(kv.Key);
        foreach (CustomerBrain c in gone) tabs.Remove(c);
    }

    static bool SameOrder(float orderedAt, float rungAt) => !float.IsNaN(rungAt) && Mathf.Abs(orderedAt - rungAt) < 1e-4f;

    // A ring: from where it starts (0.00; a customer's order before their drink) up to its total, after the delay (a payment rings
    // when its pop shows).
    void Ring(CustomerBrain who, int from, int to, bool pay, float delay = 0f)
    {
        shownFor = who;
        showingOrder = !pay && who != null;
        ringFrom = Mathf.Max(0, from);
        ringTo = Mathf.Max(0, to);
        ringIsPay = pay;
        ringSeconds = pay ? PaidSeconds : OrderSeconds;
        ringStart = Time.time + Mathf.Max(0f, delay);
        ringSteps = Mathf.Clamp(Mathf.Abs(ringTo - ringFrom) / 100, 1, MostSteps);
        ringStep = -1;
        ringing = true;
        if (!pay) Show(ringFrom);   // the order's own start at once: a drink added shows her order first, then counts on
    }

    // One frame of a ring: whole dollars on the way, a key's tick a step, eased (quick, then settling on the total), the till's
    // ring at the end of a payment. Game time, so a pause holds it.
    void Step()
    {
        float t = (Time.time - ringStart) / Mathf.Max(.01f, ringSeconds);
        if (t < 0f) return;
        float eased = 1f - Mathf.Pow(1f - Mathf.Clamp01(t), 3f);
        int step = t >= 1f ? ringSteps : Mathf.Min(ringSteps - 1, Mathf.FloorToInt(eased * ringSteps));
        if (step != ringStep)
        {
            ringStep = step;
            int value = step >= ringSteps ? ringTo : (ringFrom + (ringTo - ringFrom) * step / ringSteps) / 100 * 100;
            Show(value);
            if (step > 0)
            {
                Sfx.Play("till.key", Where, .8f);
                Ticks++;
            }
        }
        if (t < 1f) return;
        ringing = false;
        Show(ringTo);
        if (ringIsPay)
        {
            Sfx.Play("till.ring", Where);
            PaymentsRung++;
        }
        else OrdersRung++;
    }

    Vector3 Where => target != null ? target.bounds.center : transform.position;

    // The face redrawn only when the amount changes.
    void Show(int cents)
    {
        cents = Mathf.Max(0, cents);
        if (cents == shown) return;
        shown = cents;
        Draw(cents);
    }

    /// <summary>"6.00" for 600 cents (whole dollars and cents; never negative).</summary>
    public static string Words(int cents)
    {
        cents = Mathf.Max(0, cents);
        return (cents / 100) + "." + (cents % 100).ToString("00");
    }

    // The digits' area back to the display's green, then each digit's seven segments (lit or not) and the point.
    void Draw(int amount)
    {
        Reading = Words(amount);
        System.Array.Copy(basePixels, pixels, basePixels.Length);
        float sx = width / W0, sy = height / H0;
        FillRect(Cleared, sx, sy, Lcd);
        string digits = Reading.Replace(".", "");
        int n = digits.Length;
        float k = Mathf.Min(1f, (RightEdge - LeftLimit) / ((n - 1) * Pitch + DigitW));
        float w = DigitW * k, h = DigitH * k, t = Stroke * k, pitch = Pitch * k;
        float top = Top + (DigitH - h) * .5f;
        for (int i = 0; i < n; i++)
        {
            float x = RightEdge - w - (n - 1 - i) * pitch;
            Digit(x, top, w, h, t, digits[i], sx, sy);
            if (i == n - 3)   // the point after the dollars, at the digits' foot between this digit and the next
            {
                float px = x + w + 10f * k, size = 15f * k;
                Ellipse(Rect.MinMaxRect(px, top + h - size, px + size, top + h), sx, sy, Lit);
            }
        }
        picture.SetPixels32(pixels);
        picture.Apply(false, false);
    }

    void Digit(float x, float y, float w, float h, float t, char ch, float sx, float sy)
    {
        float g = t * .35f;   // the hairline gap between segments
        string lit = Segments.TryGetValue(ch, out string s) ? s : "";
        Segment('a', H(x + g, x + w - g, y + t / 2f, t), lit, y, h, sx, sy);
        Segment('g', H(x + g, x + w - g, y + h / 2f, t), lit, y, h, sx, sy);
        Segment('d', H(x + g, x + w - g, y + h - t / 2f, t), lit, y, h, sx, sy);
        Segment('f', V(x + t / 2f, y + t / 2f + g, y + h / 2f - g, t), lit, y, h, sx, sy);
        Segment('b', V(x + w - t / 2f, y + t / 2f + g, y + h / 2f - g, t), lit, y, h, sx, sy);
        Segment('e', V(x + t / 2f, y + h / 2f + g, y + h - t / 2f - g, t), lit, y, h, sx, sy);
        Segment('c', V(x + w - t / 2f, y + h / 2f + g, y + h - t / 2f - g, t), lit, y, h, sx, sy);
    }

    // A horizontal segment: a long hexagon with pointed ends (draw_till's hseg); a vertical one (vseg).
    static Vector2[] H(float x0, float x1, float yc, float t) => new[]
    {
        new Vector2(x0, yc), new Vector2(x0 + t / 2f, yc - t / 2f), new Vector2(x1 - t / 2f, yc - t / 2f),
        new Vector2(x1, yc), new Vector2(x1 - t / 2f, yc + t / 2f), new Vector2(x0 + t / 2f, yc + t / 2f),
    };

    static Vector2[] V(float xc, float y0, float y1, float t) => new[]
    {
        new Vector2(xc, y0), new Vector2(xc + t / 2f, y0 + t / 2f), new Vector2(xc + t / 2f, y1 - t / 2f),
        new Vector2(xc, y1), new Vector2(xc - t / 2f, y1 - t / 2f), new Vector2(xc - t / 2f, y0 + t / 2f),
    };

    // One segment, slanted as draw_till slants it (each point moves right by 0.12 of its height above the digit's foot).
    void Segment(char name, Vector2[] poly, string lit, float y, float h, float sx, float sy)
    {
        for (int i = 0; i < poly.Length; i++) poly[i].x += (y + h - poly[i].y) * Slant;
        Polygon(poly, sx, sy, lit.IndexOf(name) >= 0 ? Lit : Off);
    }

    // ------------------------------------------------------------------ painting (draw_till's pixels, y down)

    void FillRect(Rect r, float sx, float sy, Color32 colour)
    {
        int x0 = Mathf.Clamp(Mathf.FloorToInt(r.xMin * sx), 0, width), x1 = Mathf.Clamp(Mathf.CeilToInt(r.xMax * sx), 0, width);
        int y0 = Mathf.Clamp(Mathf.FloorToInt(r.yMin * sy), 0, height), y1 = Mathf.Clamp(Mathf.CeilToInt(r.yMax * sy), 0, height);
        for (int y = y0; y < y1; y++)
            for (int x = x0; x < x1; x++) pixels[(height - 1 - y) * width + x] = colour;
    }

    // A convex polygon (the picture's units) filled with four samples a pixel, its edges blended over what is there.
    void Polygon(Vector2[] poly, float sx, float sy, Color32 colour)
    {
        for (int i = 0; i < poly.Length; i++) poly[i] = new Vector2(poly[i].x * sx, poly[i].y * sy);
        float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
        foreach (Vector2 p in poly) { minX = Mathf.Min(minX, p.x); minY = Mathf.Min(minY, p.y); maxX = Mathf.Max(maxX, p.x); maxY = Mathf.Max(maxY, p.y); }
        int x0 = Mathf.Clamp(Mathf.FloorToInt(minX), 0, width - 1), x1 = Mathf.Clamp(Mathf.CeilToInt(maxX), 0, width - 1);
        int y0 = Mathf.Clamp(Mathf.FloorToInt(minY), 0, height - 1), y1 = Mathf.Clamp(Mathf.CeilToInt(maxY), 0, height - 1);
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                int inside = 0;
                for (int s = 0; s < 4; s++)
                    if (Inside(poly, new Vector2(x + .25f + .5f * (s & 1), y + .25f + .5f * (s >> 1)))) inside++;
                if (inside == 0) continue;
                int at = (height - 1 - y) * width + x;
                pixels[at] = Color32.Lerp(pixels[at], colour, inside / 4f);
            }
    }

    void Ellipse(Rect r, float sx, float sy, Color32 colour)
    {
        var box = Rect.MinMaxRect(r.xMin * sx, r.yMin * sy, r.xMax * sx, r.yMax * sy);
        Vector2 c = box.center;
        float rx = Mathf.Max(.5f, box.width * .5f), ry = Mathf.Max(.5f, box.height * .5f);
        int x0 = Mathf.Clamp(Mathf.FloorToInt(box.xMin), 0, width - 1), x1 = Mathf.Clamp(Mathf.CeilToInt(box.xMax), 0, width - 1);
        int y0 = Mathf.Clamp(Mathf.FloorToInt(box.yMin), 0, height - 1), y1 = Mathf.Clamp(Mathf.CeilToInt(box.yMax), 0, height - 1);
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                int inside = 0;
                for (int s = 0; s < 4; s++)
                {
                    float dx = (x + .25f + .5f * (s & 1) - c.x) / rx, dy = (y + .25f + .5f * (s >> 1) - c.y) / ry;
                    if (dx * dx + dy * dy <= 1f) inside++;
                }
                if (inside == 0) continue;
                int at = (height - 1 - y) * width + x;
                pixels[at] = Color32.Lerp(pixels[at], colour, inside / 4f);
            }
    }

    // Inside a convex polygon whatever its winding: every edge has the point on the same side.
    static bool Inside(Vector2[] poly, Vector2 p)
    {
        int sign = 0;
        for (int i = 0; i < poly.Length; i++)
        {
            Vector2 a = poly[i], b = poly[(i + 1) % poly.Length];
            float cross = (b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x);
            if (Mathf.Abs(cross) < 1e-6f) continue;
            int s = cross > 0f ? 1 : -1;
            if (sign == 0) sign = s;
            else if (s != sign) return false;
        }
        return true;
    }

    // The original picture as a texture this script can draw on: drawn through a render texture once (the PNG is imported
    // unreadable, as it should be), so its pixels are exactly what the till showed. Without one (a material with no picture,
    // or no GPU to draw with), a plain display of the same size: the green and its rim.
    static Texture2D ReadableCopy(Texture source)
    {
        int w = source != null ? source.width : (int)W0, h = source != null ? source.height : (int)H0;
        var copy = new Texture2D(w, h, TextureFormat.RGBA32, false, false)
        {
            name = "Till screen (live)", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave,
        };
        bool read = false;
        if (source != null && SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
        {
            RenderTexture was = RenderTexture.active;
            RenderTexture rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            try
            {
                Graphics.Blit(source, rt);
                RenderTexture.active = rt;
                copy.ReadPixels(new Rect(0, 0, w, h), 0, 0, false);
                copy.Apply(false, false);
                read = true;
            }
            catch (System.Exception e) { Debug.LogWarning("[Till] The display's picture couldn't be read back: " + e.Message); }
            finally
            {
                RenderTexture.active = was;
                RenderTexture.ReleaseTemporary(rt);
            }
        }
        if (!read)
        {
            var plain = new Color32[w * h];
            var rim = new Color32(0xB9, 0xDB, 0xA1, 255);
            int edge = Mathf.Max(1, Mathf.RoundToInt(6f * w / W0));
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    plain[y * w + x] = x < edge || y < edge || x >= w - edge || y >= h - edge ? rim : Lcd;
            copy.SetPixels32(plain);
            copy.Apply(false, false);
        }
        return copy;
    }
}
