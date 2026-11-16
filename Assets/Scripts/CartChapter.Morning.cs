using System.Collections.Generic;
using UnityEngine;

// ---------------------------------------------------------------------------
// CHAPTER 0, THE CART: THE MORNING'S ORDER (14 Nov 2026; storyboard 1, frames 1 to 9; claude/cart-morning-spec-2026-11-14.md)
//
// One morning, played once, and nothing in it is a new mechanic: each beat is asked for by a person at the cart and done
// with what the café already does.
//
//   1  DAWN        The chapter's card. Then Ace is at the barrow's handles, east of its pitch, the parasol furled and the lantern
//                  lit. He walks; it rolls ahead of him on a rail (it cannot be steered wrong); at the pitch it is set down.
//   2  OPEN UP     One press at the barrow: the parasol opens, the lantern goes out, the morning's clock starts. The Officer
//                  comes round the shop's corner and over the zebra for the first coffee of the day.
//   3,4  NINA      "It just died. Can you look?" Her phone in the basket, onto the mat, back across the top.
//   6  THE RUSH    Four people, three at the barrow at most: coffee, coffee, a pocket watch, coffee. A grey coat comes over the
//                  zebra with them, stops past the end of the queue, and orders nothing.
//   7,8  THE SCOUT The queue gone, the grey coat steps up. A held scene (the bins' deal's own system, with its two replies):
//                  HQ's card on the worktop, the deposit's bar filled in one stroke, forty pages, his name on the last.
//   9  THE KEYS    A card: dusk. Under it the hour turns, the parasol is furled, the lantern lit. Then the board, the chain
//                  and the post go, the lamps come on, the paper drops pane by pane and ACE'S CAFÉ goes up (ShutShop.Open).
//                  The zebra is open; at the shop's door the café's first checkpoint is written and the scene reloads into
//                  Monday · Day 1.
//
// (Frame 5, the message on her phone, is step 4 of the storyboard's build: not here yet.)
//
// THE CLOCK runs only while the cart is trading (DayClock asks ClockRuns): it stands at 7 AM through the push, and stops when
// the scout steps up. It never closes a cart's morning; the work being done is what moves the morning on (TheWorkIsDone).
// NOTHING IS SAVED until the keys: a morning left half way starts again.
// ---------------------------------------------------------------------------
public sealed partial class CartChapter
{
    // ------------------------------------------------------------------ who comes

    /// <summary>The morning's people, the scout apart.</summary>
    public const int People = 6;
    /// <summary>How many people come on the cart's morning.</summary>
    public static int Quota(int day) => People;

    /// <summary>Whether the nth person of the morning (1 for the first) brings a device. SAID, never rolled: the second (the
    /// phone, with the cart to herself) and the fifth (the pocket watch, in the rush). CustomerSpawner.RollJob asks.</summary>
    public static bool BringsARepair(int day, int nth) => nth == 2 || nth == 5;

    /// <summary>The second person's name (storyboard frame 3; a stand-in, like every name in the new frames).</summary>
    public const string SecondName = "Nina";
    /// <summary>The nth person's name when the morning says it (null: the day's own roll).</summary>
    public static string NameOf(int nth) => nth == 2 ? SecondName : null;

    /// <summary>How many may be at the barrow at once, with this many already set off: the first two have it to themselves
    /// (the first coffee, the first repair); the rush is three, the queue's places.</summary>
    public static int Cap(int setOff) => setOff < 2 || Instance == null || !Instance.rushOpen ? 1 : 3;

    static readonly Dictionary<int, DayDefinition> days = new Dictionary<int, DayDefinition>();

    /// <summary>The cart's morning (made here, never saved): the Officer's coffee, the phone, then two repairs' worth of rush.
    /// Very patient people, nobody the game hasn't taught the player to serve.</summary>
    public static DayDefinition Day(int day)
    {
        day = Mathf.Max(1, day);
        if (days.TryGetValue(day, out DayDefinition made) && made != null) return made;
        var d = ScriptableObject.CreateInstance<DayDefinition>();
        d.hideFlags = HideFlags.HideAndDontSave;
        d.name = "The cart's morning";
        d.dayNumber = day;
        d.intent = "The first coffee, the first fix, a small rush: the till, the lever, the mat, the hand-back.";
        d.phases = new[] { new DayPhase { phaseName = "Morning", startsAt = 0f, spawnInterval = 9f } };
        // Three times the café's wait: a first coffee and a first repair take a newcomer minutes.
        d.patienceMultiplier = 3f;
        d.maxCustomers = 3;            // (the spawner asks Cap on the cart: who has it to themselves)
        d.drinkOnlyChance = .5f;       // (the record's; on the cart BringsARepair says who, never a roll)
        d.guidedOpening = false;
        d.suppressRepairDrinkWishes = true;
        d.allowedArchetypes = new[] { "Cheerful", "Chatty" };
        d.regularChance = 0f;
        d.featuredRegular = null;
        CustomerProfile officer = Officer();
        d.storyVisits = officer != null ? new[] { new StoryVisit { who = officer, arrivesAt = 0f } } : new StoryVisit[0];
        d.gossip = new string[0];
        d.previewLine = "";
        GameObject phone = Device("PhoneRepair"), watch = Device("PocketWatch");
        var repairs = new List<FeaturedRepairRequest>();
        // The café's own first walk-in repair (its Day 1's: the phone, fault 1, "Gunked Up, Won't Charge": the cloth and the
        // brush, $45), so the cart teaches nothing the café won't; and in the rush a second thing to clean, the pocket watch's
        // debris (fault 0, $75). Never the screws: those are the café's to teach.
        if (phone != null) repairs.Add(new FeaturedRepairRequest { devicePrefab = phone, faultIndex = 1 });
        if (watch != null) repairs.Add(new FeaturedRepairRequest { devicePrefab = watch, faultIndex = 0 });
        d.walkInRepairs = repairs.ToArray();
        d.devices = phone != null ? new[] { phone } : new GameObject[0];
        days[day] = d;
        return d;
    }

    static GameObject Device(string name)
    {
        CustomerSpawner spawner = Downtime.Spawner != null ? Downtime.Spawner : FindAnyObjectByType<CustomerSpawner>();
        if (spawner == null) return null;
        foreach (GameObject prefab in spawner.DevicePool)
            if (prefab != null && prefab.name == name) return prefab;
        return null;
    }

    // The Officer's own profile (Regular_Officer), found in the café's authored days: his is the morning's first coffee
    // ("His coffee in the café on Day 1 becomes his second").
    static CustomerProfile Officer()
    {
        CustomerSpawner spawner = Downtime.Spawner != null ? Downtime.Spawner : FindAnyObjectByType<CustomerSpawner>();
        if (spawner == null) return null;
        // The café's days as they were written, read straight off its schedule. Never AuthoredDay: on the cart that answers
        // with the cart's own morning, which is the thing being made here (the first run of the morning's lab went round
        // that circle until the stack ran out).
        IReadOnlyList<DayDefinition> written = spawner.Schedule;
        if (written == null) return null;
        foreach (DayDefinition authored in written)
        {
            if (authored == null) continue;
            if (authored.featuredRegular != null && authored.featuredRegular.PersistentId == OfficerStory.ProfileId) return authored.featuredRegular;
            if (authored.storyVisits == null) continue;
            foreach (StoryVisit visit in authored.storyVisits)
                if (visit != null && visit.who != null && visit.who.PersistentId == OfficerStory.ProfileId) return visit.who;
        }
        return null;
    }

    // ---- the cast's words (PLACEHOLDER COPY, all of it his sister's to rewrite) ----

    public const string OfficerIntake = "Coffee, black. First of the day, Ace.", OfficerTaken = "I'll drink it on the beat.";
    public const string NinaIntake = "It just died. Can you look?", NinaTaken = "Thank you. I'll wait right here.";

    /// <summary>The nth person of the morning has just been made (CustomerSpawner.Spawn): their own words, where the morning
    /// says them. The Officer's own order and thanks talk of a window and a room; Nina's first line is the storyboard's.
    /// What each says with the coffee or the phone in their hand is their own already, and right on a pavement: his
    /// "That's the first batch. You can tell." (his profile's), her "It works! Hold still, you've earned a portrait."
    /// (her card's, or its other line for a clumsy repair).</summary>
    public static void Dress(int nth, CustomerIdentity who)
    {
        if (who == null) return;
        // (The first two are remembered: the rush opens as the second of them leaves.)
        if (Instance != null && nth >= 1 && nth <= 2)
        {
            Instance.firstTwo[nth - 1] = who.GetComponent<CustomerBrain>();
            Instance.firstTwoKnown = Mathf.Max(Instance.firstTwoKnown, nth);
        }
        if (nth == 1 && who.IsRegular)
        {
            who.SayInstead(CustomerIdentity.Beat.Intake, OfficerIntake);
            who.SayInstead(CustomerIdentity.Beat.Accepted, OfficerTaken);
        }
        else if (nth == 2)
        {
            who.SayInstead(CustomerIdentity.Beat.Intake, NinaIntake);
            who.SayInstead(CustomerIdentity.Beat.Accepted, NinaTaken);
        }
    }

    // ------------------------------------------------------------------ the beats

    public enum Beat { Dawn, Push, SetDown, Trading, Scout, Signing, Dusk, Keys, Home }

    /// <summary>Where the morning has got to.</summary>
    public Beat Now { get; private set; } = Beat.Trading;
    /// <summary>The cart is trading: the parasol open, the clock running, people coming.</summary>
    public static bool Trading => Instance != null && Instance.Now == Beat.Trading;
    /// <summary>The morning's clock runs (DayClock asks; true wherever there is no cart).</summary>
    public static bool ClockRuns => Instance == null || Instance.Now == Beat.Trading;
    /// <summary>Ace's hands are on the barrow's grips (dawn, the push): nothing else is offered to them (PlayerInteractor).</summary>
    public static bool HandsOnTheGrips => Instance != null && (Instance.Now == Beat.Dawn || Instance.Now == Beat.Push);

    /// <summary>How far Ace pushes the barrow to its pitch, how far behind its middle he walks with his hands on its grips
    /// (a barrow is pushed from between its handles' ends, arms down: his shoulders a hand's breadth behind the grips, which
    /// leaves his elbows a little bent; measured on his body, 15 Nov), and the pace a loaded barrow lets him keep (m/s: a
    /// walk; his own is a run).</summary>
    public const float PushMetres = 6.6f, HandsBehind = AceCart.GripX + .1f, PushPace = 2f;
    /// <summary>How long his hands take to leave its grips once it is down, and how far from its middle he stands when it
    /// is: clear of the box along its shafts (their end, and his own body).</summary>
    public const float LetGoSeconds = .28f, ClearOfShafts = AceCart.ShaftsEnd + PlayerMovement.BodyRadius + .06f;
    /// <summary>The last of the push. He stops there (his hands between the shafts' ends, he could come no nearer once it is
    /// solid) and lets go: the barrow rolls its last step to the pitch by itself, slowing, its legs coming down. How far that
    /// is, how long it takes (its first speed is his pace's), and how near the letting-go place counts as there.</summary>
    public const float Glide = ClearOfShafts - HandsBehind, GlideSeconds = .3f, SetDownWithin = .04f;
    /// <summary>The hour the keys are his (dusk: late enough for the lamps to carry), and what the two cards say.</summary>
    public const float DuskHour = 19.4f;
    public const string OpeningTitle = "Ace's cart", KeysTitle = "The keys", KeysLine = "Dusk. The shop is yours.", HomeTitle = "Ace's", HomeLine = "Monday, it opens.";
    public static string OpeningLine => "Save $" + Spine.Deposit.ToString("N0", System.Globalization.CultureInfo.InvariantCulture) + ". Get the shop's keys.";
    /// <summary>What the quest's chip says under "Get the keys" once every step is in.</summary>
    public const string FinishWords = "Monday, it opens";
    /// <summary>The prompt at the barrow before it trades, and the scout's.</summary>
    public const string OpenWords = "Open up", ScoutWords = "Talk";

    /// <summary>The chapter's own Now lines (six words at most: the day's Now line's budget).</summary>
    public const string PushLine = "Push the cart to its pitch.", OpenLine = "Open the parasol.", ScoutLine = "Someone's waiting.",
                        CrossLine = "Cross to your shop.";

    /// <summary>The chapter's own line for the HUD's Now line ("" while the day's own line has it: the café's guide knows how
    /// to say a coffee and a repair).</summary>
    public static string NowLine
    {
        get
        {
            CartChapter c = Instance;
            if (c == null) return "";
            switch (c.Now)
            {
                case Beat.Push: return PushLine;
                case Beat.SetDown: return c.opener != null && c.opener.Focused ? "" : OpenLine;
                case Beat.Trading: return c.OnTheWayLine();
                case Beat.Scout: return c.scoutTalk != null && c.scoutTalk.Focused ? "" : c.scoutAtTheTill ? ScoutLine : "";
                case Beat.Keys: return CrossLine;
                default: return "";
            }
        }
    }

    // Trading, with nobody at the barrow who needs Ace and someone crossing over to it: who. (The café's own guide speaks only
    // of whoever is inside; on a pavement the walk over is in plain view, and it is the morning's first twenty seconds.)
    CustomerBrain onTheWay;
    string onTheWayWords = "";

    string OnTheWayLine()
    {
        CustomerBrain coming = Downtime.NobodyNeedsAce ? Downtime.NextToArrive : null;
        if (coming != null && coming.enabled) coming = null;   // (at the barrow already: the day's own line has them)
        if (coming != onTheWay)
        {
            onTheWay = coming;
            onTheWayWords = coming != null ? DayOneGuideUI.OnTheWayWords(DayOneGuideUI.Called(coming)) : "";
        }
        return onTheWayWords;
    }

    bool rushOpen, scoutAtTheTill, workDone;
    float nextLook;
    PlayerMovement ace;
    CafeViewMode view;
    AceBody body;
    CustomerSpawner people;
    float cartX, pushedFrom, setDownAt = -1f, beatAt;
    Transform lane;
    readonly List<(Transform group, Vector3 at, Quaternion turn)> seated = new List<(Transform, Vector3, Quaternion)>();
    CartOpener opener;
    ScoutTalk scoutTalk;
    GameObject scout, card, agreement;
    TMPro.TextMeshPro signature;

    /// <summary>The scout's body (null until the rush opens).</summary>
    public GameObject Scout => scout;
    /// <summary>HQ's card and the agreement on the worktop (null until the scene lays them down).</summary>
    public GameObject Card => card;
    public GameObject Agreement => agreement;
    /// <summary>The rush is open (the first two have gone): three at the barrow at most, and the scout has set off.</summary>
    public bool RushOpen => rushOpen;
    /// <summary>How far the barrow has rolled toward its pitch (0 at the start of the push, 1 set down).</summary>
    public float Pushed => PushMetres <= 0f ? 1f : Mathf.Clamp01((pushedFrom - cartX) / PushMetres);

    // The last of Awake: where the morning starts.
    void BeginTheMorning()
    {
        ace = FindAnyObjectByType<PlayerMovement>();
        view = ace != null ? ace.GetComponent<CafeViewMode>() : null;
        body = ace != null ? ace.GetComponent<AceBody>() : null;
        people = FindAnyObjectByType<CustomerSpawner>();
        // 16 Nov 2026 (the people lane): Nina's body (the cast list's) is kept for the whole morning: she is its second person, so no
        // walker on the street is dealt it, and nobody changes clothes in sight when she comes. (The scene's walkers are dealt after
        // this, in their Start; her own visit keeps it too. The chapter itself holds the scout's look, so this one is held by its
        // transform: one look to each holder.)
        CastList.Member nina = CastList.ByName(SecondName);
        if (nina != null) CustomerProfile.ReserveStandInLook(transform, nina.body);
        if (Cart == null) { Now = Beat.Trading; return; }   // no set: the stations are where they were left; nothing to push
        if (cafe != null)
            foreach (string name in new[] { IntakeGroup, BenchGroup, DrinksGroup })
            {
                Transform group = cafe.Find(name);
                if (group == null) continue;
                Quaternion back = Quaternion.Inverse(Cart.transform.rotation);
                seated.Add((group, back * (group.position - Cart.transform.position), back * group.rotation));
            }
        Cart.SetParasol(false);
        Cart.SetLantern(true);
        Cart.SetLamp(false);
        // The scout's look, kept for her alone (the café's own "kept look" rule: nobody is dealt it). Since 16 Nov it is kept for
        // good as well (CustomerProfile.keptForStory), so this only matters to a lab that swaps the look.
        CustomerProfile.ReserveStandInLook(this, ScoutLook);
        DayClock clock = DayClock.Instance;
        bool fresh = clock == null || clock.Day <= 1 && SaveManager.Instance != null && !SaveManager.Instance.HasSave && !Quests.Done(Quests.StepPitch);
        if (!fresh)
        {
            // (A cart save from the first cut, or a lab that starts part way: the barrow is on its pitch, shut; the step is done
            // on record, with no checkpoint: the quests have not looked yet.)
            cartX = pushedFrom = Pitch.x;
            SetDown(false);
            Quests.Latch(Quests.StepPitch);
            return;
        }
        // DAWN: the barrow east of its pitch, Ace at its grips, facing the way he will walk.
        Now = Beat.Dawn;
        pushedFrom = cartX = Pitch.x + PushMetres;
        Cart.SetSolid(false);
        RollTo(cartX, 1f);
        if (ace != null) ace.PaceLimit = PushPace;
        PutAce(ace, new Vector3(cartX + HandsBehind, 0f, Pitch.z), 270f);
        if (view != null) view.LookTo(270f, 6f);
        MakeTheLane();
        FollowWithTheView(true);
    }

    bool cardAsked;

    void Update()
    {
        DayClock clock = DayClock.Instance;
        if (clock != null && clock.Day != morningSeen)
        {
            morningSeen = clock.Day;
            // A full sleeve and a full bag: a barrow carries its morning.
            if (ShopInventory.Instance != null) ShopInventory.Instance.SetStock(20, 20);
            Debug.Log($"[Cart] The morning on the cart (Day {clock.Day}): {Quota(clock.Day)} people to come, then the scout. {Day(clock.Day).intent}");
        }
        switch (Now)
        {
            case Beat.Dawn:
                // The chapter's card first (the game waits under it), then the push.
                if (!cardAsked)
                {
                    if (clock == null || !clock.IsOpen) break;
                    cardAsked = true;
                    OpeningCard();
                }
                else if (!SpineCard.Showing) { Now = Beat.Push; beatAt = Time.time; }
                break;
            case Beat.Push: Push(); break;
            case Beat.Trading: Trade(); break;
            case Beat.Scout: BringTheScoutUp(); break;
            case Beat.Signing: TheAgreement(); break;
            case Beat.Dusk: Dusk(); break;
            case Beat.Keys: TowardTheDoor(); break;
        }
    }

    void LateUpdate()
    {
        // His hands on the grips from dawn until it is set down (AceBody.HoldWith: asked every frame, it lapses when not).
        // Only while he stands at them: walk away from the barrow and they come off it. Set down, they let go.
        if (Cart == null || ace == null || body == null) return;
        float hold;
        if (HandsOnTheGrips) hold = 1f;
        else if (Now == Beat.SetDown && setDownAt >= 0f) hold = 1f - Mathf.Clamp01((Time.time - setDownAt) / LetGoSeconds);
        else return;
        float away = Mathf.Abs(ace.transform.position.x - cartX - HandsBehind);
        hold *= 1f - Mathf.InverseLerp(.12f, .4f, away);
        if (hold <= 0f) return;
        body.HoldWith(Cart.Grip(true), Cart.Grip(false), Mathf.SmoothStep(0f, 1f, hold));
    }

    // ------------------------------------------------------------------ 1: the push

    // The barrow rides a rail along the pavement: it is wherever Ace has got to, his hands' length ahead of him, and never
    // goes back (walk away east and it waits). The stations ride on it.
    void Push()
    {
        if (ace == null || Cart == null) { SetDown(true); return; }
        if (letGoAt < 0f)
        {
            float want = Mathf.Clamp(ace.transform.position.x - HandsBehind, Pitch.x + Glide, pushedFrom);
            if (want < cartX) cartX = want;   // his hands are on it: it is where they are, at his pace (PushPace)
            // At the letting-go place within a hand's breadth: someone who stops walking a step early has still arrived (the
            // first run of the lab stopped two centimetres short of a two-millimetre mark, and the barrow hung there).
            if (cartX <= Pitch.x + Glide + SetDownWithin) { letGoAt = Time.time; letGoFrom = cartX; }
        }
        else
        {
            float t = Mathf.Clamp01((Time.time - letGoAt) / GlideSeconds);
            cartX = Mathf.Lerp(letGoFrom, Pitch.x, 1f - (1f - t) * (1f - t));
            if (t >= 1f) { SetDown(true); return; }
        }
        // Lifted while it moves; its legs come down over its last third of a metre.
        float last = Mathf.InverseLerp(Pitch.x, Pitch.x + .35f, cartX);
        RollTo(cartX, Mathf.SmoothStep(0f, 1f, last));
        FollowWithTheView(false);
    }

    float letGoAt = -1f, letGoFrom;
    /// <summary>He has let go and the barrow is rolling its last step by itself (labs).</summary>
    public bool LetGo => Now == Beat.Push && letGoAt >= 0f;

    void RollTo(float x, float lift)
    {
        Cart.Roll(new Vector3(x, Pitch.y, Pitch.z), lift, pushedFrom - x);
        Vector3 at = Cart.transform.position;
        Quaternion turn = Cart.transform.rotation;
        foreach ((Transform group, Vector3 offset, Quaternion own) in seated)
            if (group != null) group.SetPositionAndRotation(at + turn * offset, turn * own);
    }

    // What keeps him behind the grips while he pushes: a lane as wide as he is, from where he starts to the pitch.
    void MakeTheLane()
    {
        if (ground == null) return;
        lane = new GameObject("The push's lane").transform;
        lane.SetParent(ground, false);
        Transform was = ground;
        ground = lane;
        float east = pushedFrom + HandsBehind + 1.1f;
        Wall("Lane, north", Pitch.x, east, Pitch.z + .56f, Pitch.z + .66f);
        Wall("Lane, south", Pitch.x, east, Pitch.z - .66f, Pitch.z - .56f);
        Wall("Lane, east end", east, east + .1f, Pitch.z - .66f, Pitch.z + .66f);
        // Its west end: where he lets go (he stands clear of the shafts' box there; set down, the barrow is solid).
        float west = Pitch.x + ClearOfShafts - PlayerMovement.BodyRadius - .005f;
        Wall("Lane, west end", west - .1f, west, Pitch.z - .66f, Pitch.z + .66f);
        ground = was;
        // The yard's own east fence would stand across it.
        foreach (Collider fence in was.GetComponentsInChildren<Collider>())
            if (fence.name == "Fence, east" || fence.name == "Lamp post") fence.enabled = false;
        Physics.SyncTransforms();
    }

    // The barrow on its pitch, shut: the lane goes, the yard is his, "Open up" is the barrow's prompt.
    void SetDown(bool arrived)
    {
        cartX = Pitch.x;
        if (Cart != null) { RollTo(cartX, 0f); Cart.SetSolid(true); }
        if (ace != null) ace.PaceLimit = 0f;
        if (lane != null) Destroy(lane.gameObject);
        if (ground != null)
            foreach (Collider fence in ground.GetComponentsInChildren<Collider>(true))
                if (fence.name == "Fence, east" || fence.name == "Lamp post") fence.enabled = true;
        Physics.SyncTransforms();
        FollowWithTheView(true, true);
        Now = Beat.SetDown;
        setDownAt = Time.time;
        if (arrived)
        {
            Quests.Latch(Quests.StepPitch);
            Sfx.Play2D("ui.confirm");
        }
        if (Cart != null && opener == null)
        {
            var go = new GameObject("Open up (the barrow's prompt)");
            go.transform.SetParent(Cart.transform, false);
            // The barrow itself and a little over it: what a crosshair on the cart lands on (never round Ace: a ray that starts
            // inside a thing does not find it).
            go.transform.localPosition = new Vector3(0f, .72f, 0f);
            BoxCollider reach = go.AddComponent<BoxCollider>();
            reach.isTrigger = true;
            reach.size = new Vector3(AceCart.KitLength + .12f, 1.44f, AceCart.KitDepth + .12f);   // (the set's own measure: it is the set's child)
            opener = go.AddComponent<CartOpener>();
        }
    }

    // The overhead view looks where the barrow is while it rolls, and at its pitch once it stands (cut: at the start, under the card).
    void FollowWithTheView(bool cut, bool home = false)
    {
        if (view == null) return;
        Vector3 focus = ViewFocus;
        if (!home) focus.x += Mathf.Max(0f, cartX - Pitch.x) * .82f;
        if (cut) view.FrameOverhead(focus, ViewNear, ViewFar, ViewYaw, ViewPitch, ViewDistance, ViewArc, ViewLowestPitch);
        else view.MoveOverheadFocus(focus);
    }

    // ------------------------------------------------------------------ 2: open up

    /// <summary>One press at the barrow (CartOpener): the parasol opens, the lantern goes out, the morning begins.</summary>
    public void OpenUp()
    {
        if (Now != Beat.SetDown) return;
        if (opener != null) Destroy(opener.gameObject);
        opener = null;
        if (Cart != null)
        {
            Cart.SetParasol(true, true);
            Cart.SetLantern(false);
        }
        Sfx.Play2D("day.open");
        Now = Beat.Trading;
        beatAt = Time.time;
        if (people != null) people.BringTheNextNow();
        Debug.Log("[Cart] Open: the parasol is up, the morning's clock runs, the first of the morning sets off.");
    }

    // ------------------------------------------------------------------ 3 to 6: trading

    void Trade()
    {
        if (rushOpen && scout == null && scoutDueAt >= 0f && Time.time >= scoutDueAt) BringTheScout();
        if (people == null || rushOpen) return;
        // The first two have had the barrow to themselves and the second is leaving: the rush may come, three at the barrow at
        // most, and the grey coat with it. Looked at every frame, by the two themselves: the spawner sends the next along the
        // moment nobody needs Ace, and a look four times a second for an empty street lost that race one run in three (the
        // third person then came alone, and the rush was three).
        if (people.SpawnedToday >= 2 && FirstTwoGone())
        {
            rushOpen = true;
            people.BringTheNextNow();
            scoutDueAt = Time.time + ScoutSetsOffAfter;   // a few steps behind the rush's first, never on the same spot
            Debug.Log("[Cart] The rush: three at the barrow at most from here; the scout sets off behind its first.");
        }
    }

    readonly CustomerBrain[] firstTwo = new CustomerBrain[2];
    int firstTwoKnown;

    bool FirstTwoGone()
    {
        // (Not told who they were: the street empty of customers, four times a second, as it was.)
        if (firstTwoKnown < 2)
        {
            if (Time.time < nextLook) return false;
            nextLook = Time.time + .25f;
            return FindObjectsByType<CustomerBrain>(FindObjectsInactive.Exclude).Length == 0;
        }
        return Gone(firstTwo[0]) && Gone(firstTwo[1]);
    }

    static bool Gone(CustomerBrain who) => who == null || who.IsLeaving;

    /// <summary>How long after the rush's first person the scout sets off (seconds).</summary>
    public const float ScoutSetsOffAfter = 3f;
    float scoutDueAt = -1f;

    /// <summary>The morning's people are served and gone (DayClock, by Downtime.WorkDone): the scout steps up.</summary>
    public static void TheWorkIsDone()
    {
        CartChapter c = Instance;
        if (c == null || c.Now != Beat.Trading || c.workDone) return;
        c.workDone = true;
        c.rushOpen = true;
        if (c.scout == null) c.BringTheScout();   // (a morning cut short, or its last gone inside three seconds: the scout still comes)
        c.Now = Beat.Scout;
        c.beatAt = Time.time;
        Debug.Log($"[Cart] The morning's work is done ({(DayClock.Instance != null ? DayClock.Instance.Served : 0)} served): the scout steps up.");
    }

    // ------------------------------------------------------------------ 6 to 8: the scout

    CustomerProfile scoutProfile;
    NpcJourney scoutWalk;
    bool scoutWatching;

    // A grey coat comes over the zebra with the rush and stops past the end of the queue.
    void BringTheScout()
    {
        if (scout != null || people == null) return;
        scoutProfile = ScriptableObject.CreateInstance<CustomerProfile>();
        scoutProfile.hideFlags = HideFlags.HideAndDontSave;
        scoutProfile.name = "The scout (the cart's)";
        scoutProfile.characterName = ScoutName;
        scoutProfile.themeColor = new Color32(0x9A, 0xA3, 0xAD, 0xFF);
        JsonUtility.FromJsonOverwrite("{\"persistentId\":\"scout\",\"standInLook\":\"" + ScoutLook + "\"}", scoutProfile);
        // The way everyone comes, a step east of the zebra's middle, from wherever nobody is looking; then along the kerb to
        // the place past the end of the queue.
        var path = new List<Vector3>(WayOverUnseen(1f, .5f));
        path.Add(ScoutWatches);
        scout = people.MakeBystander(scoutProfile, path[0]);
        if (scout == null) { Debug.LogWarning("[Cart] The scout could not be made (no customer prefab): the scene plays without a body."); return; }
        scout.name = "The scout (HQ's)";
        scoutWalk = scout.GetComponent<NpcJourney>();
        if (scoutWalk == null) scoutWalk = scout.AddComponent<NpcJourney>();
        scoutWalk.Begin(path.ToArray(), null, 1.3f, false, CafeArrivals.Kind.Patron, () =>
        {
            scoutWatching = true;
            Face(scout.transform, Cart != null ? Cart.transform.position : Pitch);
        });
    }

    // 15 Nov 2026: the business suit is Grace's stand-in look (Regular_Grace), so the scout wore Grace's body and the woman who
    // hands Ace the keys walked into the café on Monday as Grace (the people report, 16 Nov). Until the cast list is done (Grace
    // to an older body from a pack he will buy later; then the suit can come back to the scout), the scout wears the Generic
    // pack's businesswoman, which no named person wears.
    public const string ScoutName = "The scout", ScoutLook = "SM_Gen_Chr_Business_Female_01";
    /// <summary>The scout has come over and stands watching (labs).</summary>
    public bool ScoutWatching => scoutWatching;
    /// <summary>The scout stands at the till, waiting to be spoken to (labs).</summary>
    public bool ScoutAtTheTill => scoutAtTheTill;
    /// <summary>What is written on the agreement's last page ("" until Ace has signed; rich text).</summary>
    public string SignatureWords => signature != null ? signature.text ?? "" : "";

    static void Face(Transform who, Vector3 toward)
    {
        Vector3 d = toward - who.position;
        d.y = 0f;
        if (d.sqrMagnitude > 1e-4f) who.rotation = Quaternion.LookRotation(d.normalized, Vector3.up);
    }

    // The queue gone: from where the scout stood (or is still walking), to the first place at the barrow.
    bool scoutSentUp;

    void BringTheScoutUp()
    {
        if (scoutSentUp) return;
        if (scout != null && !scoutWatching)
        {
            // Still coming over (a morning that ended fast, or a walk from behind the shop): the walk is let end. Past any walk's
            // length something has gone wrong with it, and the scout is stood where it would have ended.
            if (Time.time - beatAt < 90f) return;
            if (scoutWalk != null) scoutWalk.enabled = false;
            scout.transform.position = ScoutWatches;
            scoutWatching = true;
            Debug.LogWarning("[Cart] The scout's walk over never ended: stood at the end of it.");
        }
        scoutSentUp = true;
        Vector3 place = Cart != null && Cart.StandGuests.Length > 0 && Cart.StandGuests[0] != null ? Cart.StandGuests[0].position : Pitch + new Vector3(.2f, 0f, 1f);
        place = new Vector3(place.x - .05f, PavementY, place.z - .12f);
        if (scout == null || scoutWalk == null) { ScoutIsAtTheTill(place); return; }
        scoutWalk.Begin(new[] { scout.transform.position, place }, null, 1.2f, false, CafeArrivals.Kind.Patron, () => ScoutIsAtTheTill(place));
    }

    void ScoutIsAtTheTill(Vector3 place)
    {
        scoutAtTheTill = true;
        Vector3 aceStands = Cart != null && Cart.StandAce != null ? Cart.StandAce.position : Pitch + new Vector3(0f, 0f, -.92f);
        var go = new GameObject("Talk (the scout's prompt)");
        if (scout != null)
        {
            Face(scout.transform, aceStands);
            go.transform.SetParent(scout.transform, false);
            go.transform.localPosition = new Vector3(0f, 1.1f, 0f);
        }
        else go.transform.position = place + Vector3.up * 1.1f;
        CapsuleCollider reach = go.AddComponent<CapsuleCollider>();
        reach.isTrigger = true;
        reach.radius = .42f;
        reach.height = 1.9f;
        scoutTalk = go.AddComponent<ScoutTalk>();
        Sfx.Play2D("ui.notify");
    }

    // ---- the two scenes (PLACEHOLDER COPY; the lines live in the Night lines asset once Barks 1 has run: BarkSteps reads these) ----
    // Two, because a scene is five lines at most (the bark rules): the scout (frame 7), then the agreement (frame 8).

    public const string ScoutScene = "cart.scout", AgreementScene = "cart.agreement", ScoutSpeaker = "scout", ChoiceAfter = "scout.cart.06";
    /// <summary>Id, speaker, words: in order. Ten words a line at most (the bark rules).</summary>
    public static readonly (string id, string speaker, string text)[] ScoutLines =
    {
        ("scout.cart.01", ScoutSpeaker, "I watched you fix that phone."),
        ("scout.cart.02", ScoutSpeaker, "We back people like you."),
        ("ace.cart.03", "ace", "Who's 'we'?"),
        ("scout.cart.04", ScoutSpeaker, "HQ."),
        ("scout.cart.05", ScoutSpeaker, "The shop across the street. Call it yours."),
    };
    public static readonly (string id, string speaker, string text)[] AgreementLines =
    {
        ("scout.cart.06", ScoutSpeaker, "Forty pages. You sign the last one."),
        ("scout.cart.07", ScoutSpeaker, "Your name. There."),
        ("ace.cart.08", "ace", "...Ace."),
        ("scout.cart.09", ScoutSpeaker, "Monday. Nine sharp."),
    };
    /// <summary>The two replies after "Forty pages" (32 characters at most), and what is said back. Neither changes what
    /// happens: storyboard frame 8, "Both replies end with his name on it".</summary>
    public static readonly (string id, string text, string backId, string back)[] AgreementReplies =
    {
        ("ace.cart.sign", "Sign.", "scout.cart.06a", "Good. Nobody reads it."),
        ("ace.cart.read", "Read it first.", "scout.cart.06b", "Take all night. The keys won't wait."),
    };
    /// <summary>The reply Ace gave at the agreement (0 Sign, 1 Read it first; -1 none yet, or it played without its choice).</summary>
    public int Replied { get; private set; } = -1;

    // ---- frame 5: it lights up (16 Nov 2026; storyboard 1, step 4) ----
    // The morning's first repair mended on the mat (Nina's phone), Ace stands up from the close-up with it in his hands and its
    // screen wakes: "1 new message". Two replies, a peek or not his business (the storyboard's "Read it" and "Hand it back", said
    // as Ace mutters them: a reply is said aloud), and neither changes what happens: Ace's itch in the player's hand (the story
    // page: "He opens what isn't his"). Nobody is at the barrow but Nina, yet the scout, who says "I watched you fix that phone"
    // when she steps up, opens with "I saw you read her messages." if he did (ScoutReadLine): HQ watches from where he can't see,
    // and backs him for the itch. PLACEHOLDER COPY; the lines live in the Night lines asset (BarkSteps adds them where they are
    // missing). A scene is a phone's line and Ace's reply: the bark rules hold.

    public const string MessageScene = "cart.message", PhoneSpeaker = "phone", MessageChoiceAfter = "phone.cart.01";
    public static readonly (string id, string speaker, string text)[] MessageLines =
    {
        ("phone.cart.01", PhoneSpeaker, "1 new message."),
    };
    /// <summary>The two replies to the message (32 characters at most) and what the phone shows back ("" for nothing).</summary>
    public static readonly (string id, string text, string backId, string back)[] MessageReplies =
    {
        ("ace.cart.readit", "Just a peek.", "phone.cart.02", "Mum: Eaten yet? Call your sister. x"),
        ("ace.cart.handback", "Not my business.", "", ""),
    };
    /// <summary>The scout's first line when she saw him read it, in the place of "I watched you fix that phone."</summary>
    public static readonly (string id, string speaker, string text) ScoutReadLine = ("scout.cart.01r", ScoutSpeaker, "I saw you read her messages.");

    /// <summary>Her phone's moment has come this morning (labs).</summary>
    public bool MessageAsked { get; private set; }
    /// <summary>Ace's reply to the message: 0 a peek (he read it), 1 not his business; -1 not asked yet, or it played without its choice.</summary>
    public int MessageReply { get; private set; } = -1;
    /// <summary>Ace read Nina's message, and the scout saw.</summary>
    public bool ReadTheMessage => MessageReply == 0;
    /// <summary>The words the scout opened with this morning (labs).</summary>
    public string ScoutOpened { get; private set; } = "";

    JobBase messagePhone;

    void OnEnable() => ItemInspector.CloseUpClosed += PhoneLightsUp;

    // The close-up has closed on a mended device: the morning's first repair (none handed back yet), on the cart, while it trades.
    void PhoneLightsUp(JobBase job)
    {
        if (MessageAsked || Now != Beat.Trading || job == null || !job.IsFinished || Quests.Counter(Quests.CountCartRepairs) > 0) return;
        MessageAsked = true;
        messagePhone = job;
        StartCoroutine(LightsUp());
    }

    System.Collections.IEnumerator LightsUp()
    {
        // A beat after the close-up's camera hands back, and not over another scene (up to 3 s).
        float from = Time.time;
        while (Time.time < from + 3f && (Time.time < from + .6f || Barks.ScenePlaying)) yield return null;
        // Handed back already (her phone is across the worktop from the mat: one quick press): the moment has gone, and the
        // scout opens as she always did.
        if (messagePhone == null || Quests.Counter(Quests.CountCartRepairs) > 0 || Now != Beat.Trading)
        {
            Debug.Log("[Cart] Her phone was handed back before it lit up: no message this morning.");
            yield break;
        }
        Sfx.Play2D("ui.notify");
        if (!Barks.Play(MessageScene, s => s == PhoneSpeaker && messagePhone != null ? messagePhone.transform : WhoSpeaks(s),
                        onReply: (choice, reply) => MessageReply = reply))
            Debug.Log("[Cart] Her phone's message wasn't shown: its scene isn't in the Night lines asset, or another scene was playing.");
    }

    // A line's words as the asset has them (his sister's, once she writes them), else as written here.
    static string Written(string id, string words)
    {
        NightLines.Line line = NightLines.Current != null ? NightLines.Current.FindLine(id) : null;
        return line != null && !string.IsNullOrWhiteSpace(line.text) ? line.text : words;
    }
    /// <summary>Which of the two scenes has begun (0 none, 1 the scout, 2 the agreement): labs.</summary>
    public int ScenesBegun { get; private set; }

    bool agreementDue;

    /// <summary>E on the scout (ScoutTalk): the scout's scene, then the agreement's.</summary>
    public void TalkToTheScout()
    {
        if (Now != Beat.Scout || !scoutAtTheTill) return;
        if (scoutTalk != null) Destroy(scoutTalk.gameObject);
        scoutTalk = null;
        Now = Beat.Signing;
        beatAt = Time.time;
        ScenesBegun = 1;
        // "I watched you fix that phone." is said to someone who fixed one. A morning in which both devices were turned away or
        // walked off unmended begins at the scene's second line (from here: the asset's scene is the whole of it).
        bool fixedOne = Quests.Counter(Quests.CountCartRepairs) > 0;
        var lines = new List<(string id, string speaker, string text)>(ScoutLines);
        if (!fixedOne && lines.Count > 1) lines.RemoveAt(0);
        // 16 Nov 2026 (frame 5): she watched him read Nina's message, so that is what she opens with (the rest is the same scene).
        bool read = fixedOne && ReadTheMessage;
        if (read) lines[0] = ScoutReadLine;
        ScoutOpened = lines.Count > 0 ? Written(lines[0].id, lines[0].text) : "";
        if (!Say(ScoutScene, lines.ToArray(), () => agreementDue = true, fixedOne && !read)) agreementDue = true;
    }

    // The agreement's scene, once the scout's has cleared the screen (Update, while signing).
    void TheAgreement()
    {
        if (!agreementDue || Barks.ScenePlaying) return;
        agreementDue = false;
        ScenesBegun = 2;
        if (!Say(AgreementScene, AgreementLines, Signed)) Signed();   // nothing could be said: the keys are his all the same
    }

    // A scene from the asset (with its replies), or, where Barks 1 has not put it there yet (or the lines given are not the
    // whole scene), the lines from here, their words the asset's own where it has them.
    bool Say(string scene, (string id, string speaker, string text)[] lines, System.Action then, bool whole = true)
    {
        if (whole && Barks.Play(scene, WhoSpeaks, onDone: then, onLineId: OnKeysLine, onReply: (choice, reply) => Replied = reply)) return true;
        var speakers = new List<string>();
        var texts = new List<string>();
        NightLines written = NightLines.Current;
        foreach ((string id, string speaker, string text) in lines)
        {
            NightLines.Line line = written != null ? written.FindLine(id) : null;
            speakers.Add(speaker);
            texts.Add(line != null && !string.IsNullOrWhiteSpace(line.text) ? line.text : text);
        }
        int said = 0;
        return Barks.PlayLines(speakers, texts, true, WhoSpeaks, onLine: (index, words) => OnKeysLine(lines[Mathf.Clamp(said++, 0, lines.Length - 1)].id), onDone: then);
    }

    Transform WhoSpeaks(string speaker) => speaker == ScoutSpeaker && scout != null ? scout.transform : null;

    void OnKeysLine(string id)
    {
        switch (id)
        {
            case "scout.cart.04": LayDown(ref card, "HQ's card", new Vector3(.086f, .0012f, .054f), CardLies, "<b>HQ</b>", .3f, new Vector2(.08f, .05f)); break;
            case "scout.cart.05":
                Quests.Latch(Quests.StepDeposit);   // "The deposit bar fills in one stroke."
                break;
            case "scout.cart.06": LayDown(ref agreement, "The agreement", new Vector3(.21f, .011f, .297f), AgreementLies, "HQ · AGREEMENT", .15f, new Vector2(.19f, .04f)); break;
            case "ace.cart.08":
                if (signature != null) signature.text = "<i>Ace</i>";
                Sfx.Play2D("ui.confirm");
                break;
        }
    }

    /// <summary>Where the two papers lie on the top, in the set's own measure (from its middle; x toward the machine, z toward
    /// the customers): the one clear stretch of it, between the saucer and the machine, in front of the scout's left hand. The
    /// first whole run had them in the top's middle: the card under the basket, the agreement across the mat's corner and the
    /// basket's, and both behind Ace's own back from over the car park.</summary>
    public static readonly Vector3 AgreementLies = new Vector3(.4f, 0f, .2f), CardLies = new Vector3(.585f, 0f, .15f);

    // A flat thing of paper on the worktop, its words facing Ace. size and from: the set's own measure (it is the set's child:
    // the people's paper, a tenth bigger than life like the people).
    void LayDown(ref GameObject thing, string name, Vector3 size, Vector3 from, string words, float fontSize, Vector2 box)
    {
        if (thing != null || Cart == null) return;
        float s = AceCart.Scale;
        Vector3 at = Cart.transform.TransformPoint(new Vector3(from.x, AceCart.KitTop, from.z)) + Vector3.up * (size.y * s * .5f + .001f);
        size *= s; fontSize *= s; box *= s;   // (from here on, as it lies in the street)
        thing = GameObject.CreatePrimitive(PrimitiveType.Cube);
        thing.name = name;
        Destroy(thing.GetComponent<Collider>());
        thing.transform.SetParent(Cart.transform, true);
        thing.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, name.StartsWith("HQ") ? -8f : 6f, 0f));
        thing.transform.localScale = size / s;
        var paper = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Paper (the cart's)", hideFlags = HideFlags.DontSave };
        paper.SetColor("_BaseColor", new Color32(0xF2, 0xEC, 0xDE, 0xFF));
        paper.SetFloat("_Smoothness", .08f);
        thing.GetComponent<Renderer>().sharedMaterial = paper;
        TMPro.TextMeshPro print = Print(thing.transform, at + new Vector3(0f, size.y * .5f + .0008f, name.StartsWith("HQ") ? 0f : size.z * .3f), words, fontSize, box);
        if (!name.StartsWith("HQ"))
            signature = Print(thing.transform, at + new Vector3(size.x * .18f, size.y * .5f + .0008f, -size.z * .32f), "", .24f * s, new Vector2(.12f, .05f) * s);
        if (print != null) Sfx.Play2D("ui.notify");
    }

    // Words lying on a thing, read from Ace's side (he stands south of it, looking north and down).
    static TMPro.TextMeshPro Print(Transform on, Vector3 at, string text, float size, Vector2 box)
    {
        var go = new GameObject("Print");
        go.transform.SetPositionAndRotation(at, Quaternion.Euler(90f, on.eulerAngles.y, 0f));
        go.transform.SetParent(on, true);
        var words = go.AddComponent<TMPro.TextMeshPro>();
        UiSkin.UseFont(words);
        words.rectTransform.sizeDelta = box;
        words.fontSize = size;
        words.enableAutoSizing = true;   // the box is the paper: words never run past it
        words.fontSizeMax = size;
        words.fontSizeMin = size * .3f;
        words.alignment = TMPro.TextAlignmentOptions.Center;
        words.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
        words.color = new Color32(0x2A, 0x25, 0x20, 0xFF);
        words.text = text;
        words.raycastTarget = false;
        return words;
    }

    // ------------------------------------------------------------------ 9: the keys

    float duskAt = -1f;
    bool opened;

    // The scene has ended: his name is on the last page.
    void Signed()
    {
        if (Now == Beat.Dusk || Now == Beat.Keys || Now == Beat.Home) return;
        if (!Quests.Done(Quests.StepDeposit)) Quests.Latch(Quests.StepDeposit);
        Now = Beat.Dusk;
        beatAt = Time.time;
        duskAt = -1f;
        SpineCard.Show(NoteIcons.CafeAce, KeysTitle, KeysLine, 5f, null);
    }

    void Dusk()
    {
        // Under the card (it is whole a quarter of a second in): the hour turns, and the street is the evening's.
        if (duskAt < 0f && Time.time - beatAt > .45f)
        {
            duskAt = Time.time;
            TurnToDusk();
        }
        if (duskAt < 0f || SpineCard.Showing) return;
        // The card has lifted: a breath, then the shop opens before his eyes.
        if (!opened && Time.time - duskAt > 1.1f)
        {
            opened = true;
            if (Shop != null) Shop.Open();
            OpenTheCrossing();
            Now = Beat.Keys;
            beatAt = Time.time;
            Debug.Log("[Cart] The keys: the shop opens (the paper comes off, the lamps come on, his name goes up); the zebra is open.");
        }
    }

    void TurnToDusk()
    {
        if (scout != null) Destroy(scout);
        if (card != null) card.SetActive(false);
        if (agreement != null) agreement.SetActive(false);
        foreach (CustomerBrain left in FindObjectsByType<CustomerBrain>(FindObjectsInactive.Exclude)) if (left != null) left.ForceRemove();
        CafeDaylight daylight = FindAnyObjectByType<CafeDaylight>();
        if (daylight != null) daylight.SetNight(DuskHour, .25f, 0f);   // the lamps come on with the shop's opening (ShutShop.Open)
        // The window's clock says the hour too: the same share of an hour that ends at dusk's (the clock stands still from here).
        DayClock clock = DayClock.Instance;
        if (clock != null)
        {
            float share = Mathf.Clamp01(clock.NormalizedDay);
            clock.SetHours(DuskHour - share, DuskHour - share + 1f, clock.DayLengthSeconds);
        }
        if (Cart != null)
        {
            Cart.SetParasol(false);
            Cart.SetLantern(true);
        }
        // Ace at his barrow, looking at the shop; the overhead view pulled back to hold the street and the shop's front.
        Vector3 stands = Cart != null && Cart.StandAce != null ? Cart.StandAce.position : Pitch + new Vector3(0f, 0f, -.92f);
        PutAce(ace, new Vector3(stands.x, 0f, stands.z), 0f);
        if (view != null)
        {
            view.LookTo(4f, 2f);
            view.FrameOverhead(DuskFocus(ace != null ? ace.transform.position : stands), ViewNear, ViewFar + 4f, ViewYaw, ViewPitch, ViewDistance + 3.5f, ViewArc, ViewLowestPitch);
        }
    }

    // What the overhead view looks at on the way over: between Ace and the shop's door.
    static Vector3 DuskFocus(Vector3 aceAt) => new Vector3(Mathf.Lerp(aceAt.x, ZebraX, .6f), 1f, Mathf.Clamp(Mathf.Lerp(aceAt.z, -1.5f, .45f), -9.5f, -3.2f));

    /// <summary>How near the shop's door counts as there (metres, flat, from the middle of its step).</summary>
    public const float DoorReach = 1.55f;
    public static readonly Vector3 DoorStep = new Vector3(0f, 0f, -.95f);

    void TowardTheDoor()
    {
        if (ace == null) return;
        if (view != null) view.MoveOverheadFocus(DuskFocus(ace.transform.position));
        Vector3 d = ace.transform.position - DoorStep;
        d.y = 0f;
        if (d.magnitude > DoorReach) return;
        // At his door: the quest's last step, the café's first checkpoint, the reload into Monday.
        Now = Beat.Home;
        beatAt = Time.time;
        // The chapter ends here whatever the morning was: a step nobody did (every coffee turned away, both devices) closes with
        // it, so the keys are never held back by a count. (No fail state: the cart is played once.)
        Quest keys = Quests.Find(Quests.CartKeys);
        if (keys != null)
            foreach (QuestStep step in keys.steps)
                if (step != null && step.id != Quests.StepHome && !Quests.Done(step)) Quests.Latch(step.id);
        Quests.Latch(Quests.StepHome);
        Quests.Tick();
        if (!Spine.TakeTheKeys())
            Debug.LogWarning("[Cart] At the door, but the keys could not be taken (" + (SaveManager.Instance != null ? SaveManager.Instance.LastSaveError : "no save manager") + ").");
    }

    // ------------------------------------------------------------------ the chapter's cards

    /// <summary>The cart's morning opens on its card, the game waiting under it until a press (or 12 s).</summary>
    public static void OpeningCard() => SpineCard.Show(NoteIcons.CafeAce, OpeningTitle, OpeningLine, 12f, null, true);

    /// <summary>At the shop's door, the café's first checkpoint written (Spine.TakeTheKeys): the card, then the scene reloads into the café.</summary>
    public static void KeysCard() => SpineCard.Show(NoteIcons.CafeAce, HomeTitle, HomeLine, 4.5f, Spine.ReloadIntoTheChapter);

    void OnDisable()
    {
        ItemInspector.CloseUpClosed -= PhoneLightsUp;
        CustomerProfile.ReleaseStandInLook(this);
        CustomerProfile.ReleaseStandInLook(transform);   // 16 Nov 2026: Nina's body, kept for the morning
    }
}

/// <summary>The barrow's one prompt before it trades (storyboard 1, frame 2: "One press opens the parasol").</summary>
public sealed class CartOpener : Interactable
{
    /// <summary>The prompt is on it now (the Now line steps aside: said once).</summary>
    public bool Focused { get; private set; }
    void Awake() => SetPriority(6);
    public override bool IsAvailable => isActiveAndEnabled && CartChapter.Instance != null && CartChapter.Instance.Now == CartChapter.Beat.SetDown;
    public override string Prompt => CartChapter.OpenWords;
    public override void Interact(PlayerInteractor player) { if (CartChapter.Instance != null) CartChapter.Instance.OpenUp(); }
    public override void SetFocused(bool focused) => Focused = focused;
}

/// <summary>The scout at the till, the queue gone (storyboard 1, frame 7).</summary>
public sealed class ScoutTalk : Interactable
{
    public bool Focused { get; private set; }
    void Awake() => SetPriority(6);
    public override bool IsAvailable => isActiveAndEnabled && CartChapter.Instance != null && CartChapter.Instance.Now == CartChapter.Beat.Scout;
    public override string Prompt => CartChapter.ScoutWords;
    public override void Interact(PlayerInteractor player) { if (CartChapter.Instance != null) CartChapter.Instance.TalkToTheScout(); }
    public override void SetFocused(bool focused) => Focused = focused;
}
