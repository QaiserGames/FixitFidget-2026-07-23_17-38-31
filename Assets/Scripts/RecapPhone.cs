using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// ---------------------------------------------------------------------------
// THE RECAP AS ACE'S PHONE (claude/playtest-2-plan.md §4.3 and §9: the second playtest's note 5)
//
// At closing Ace checks the phone, instead of reading three columns of text. It opens on one screen (playtest 3,
// 6 Oct 2026, claude/playtest-3-notes-and-plan.md §5.3: "WAYYY too many words"), with four apps behind a tap. (Since
// 2 Nov 2026 that screen is a home screen with the apps on it, and no "More": THE HOME SCREEN, at the end of this header.)
//
//   Tonight    the closing screen, no scrolling, no tab bar: the day and its takings (counting up), the café's stars
//              (and a new one, or how much is still needed for the first), how many reviews and what they did; the
//              three review lines worth reading (the best, the worst, a regular's: ReputationLedger.PickCards), each
//              with its verdict; one line of notebook (today's newest fact, his pages first, under whose it is, as a
//              review line is under its name); a low-stock line only when true; Close up for the night; and under it
//              "More", which opens the apps (and says how many notes are new; the low stock is already on the screen).
//              At most WordBudget.ClosingScreen words before the review lines (the check counts).
//   Reviews    today's takings on a dark card (what your own work earned and what the café's guests paid, the day's
//              full numbers behind Details, and a failed save in red), a summary with a bar for each verdict, and
//              every review of the day as a card, newest first: an avatar, the name, its verdict, "today" and the
//              line. No average anywhere, so "stars" only ever means the café's (Franchise).
//
// PLAYTEST 4 (10 Oct 2026). A review says its verdict in the game's own words, each in its own colour ("Loved it",
// "Liked it", "Fine", "Let down", "Never again": the reputation spec §3 and §10.2, decided 25 Sept: "Reviews are verdicts
// shown as faces, not stars, so 'stars' only ever means the café"); playtest 3's phone had drifted to 1-5 stars a review.
// Under the café's stars, "3 to your first star" instead of "no stars yet" (the first hour, Day 5: nothing said what earns
// one). The takings say what your work earned apart from the café's guests, who pay without a pop now.
//
// 12-13 OCT 2026 (his answers to the findings doc). Tonight says it too (§10.7, his pick: "$X from your work · $Y from café
// guests"; the first hour's Day 1 read "$65 earned today" with nobody served, all of it the guests'): one quiet line under
// "earned today", only on an evening the guests paid, landing as the count-up lands (the day's total first, then what it
// was made of). Its 8 words count against the closing screen's budget like every other word there; RecapPhoneCheck's
// limit rises by exactly those 8, only on such an evening. Settings gains "Swap the sticks at the bench" (CONTROLS) and a
// MORNINGS section above PICTURE: "The morning", Full / Short / Off (GameSettings.SwapBenchSticks, GameSettings.DayIntro;
// §1b and §6).
//   Franchise  the café's stars, its level, the bar to the next star, HQ's requests, and what changed
//              today (with one line about the day's worst kind of review).
//   Shop       what the café has (cups and beans, low under 10), the restock and the upgrades. Buying
//              works as it always did: only at closing, and saved at once (UpgradeShopUI.TryBuy).
//   Notes      the notebook as a list of people, one line each (today's newest fact, else the latest known) and how
//              much is new; tap a person for all their facts, where they live first, today's marked NEW; tap again
//              to close. His pages first.
//
// "Close up for the night" sits above the tab bar in every app. It IS the recap's button: RecapUI takes
// it over with its own wiring (the night first, then tomorrow) and its own label ("Open Tomorrow" once
// the night has been walked). Badges keep the important things from hiding behind a tab: Franchise
// gets a dot on the day a star is earned, Shop a "!" while cups or beans are low, Notes the number of
// facts learned today.
//
// Everything on it comes from data the game already keeps (DayClock, SaveManager's reputation and
// notebook, ShopInventory, ShopEconomy, UpgradeManager): no row is made up to fill a gap. It is built
// in code while playing, like the night's screens, so the scene doesn't change: RecapUI makes it (its
// Use Phone switch, on), and the three-column recap stays in the scene as the fallback.
//
// Controls. The mouse clicks, and the wheel (or a drag) scrolls. Q/E or the left and right arrows
// switch apps, 1-4 jump to one, W/S or the up and down arrows scroll. On a pad, LB/RB switch apps, the
// right stick scrolls, the D-pad moves between the buttons (a gold ring shows which) and A presses.
// The hint for the device in use sits under the phone.
//
// Placeholder copy (the apps' names, HQ's requests, the day's lines) is Mansoor's to rewrite.
//
// 24 OCT 2026 (Days; Designer P's spec §2.2, §6.3 and §6.7, his answers p1 and p2). The side project's thrift find sells by
// itself at closing (ThriftShelf): Tonight's takings count it in, its split adds "· $55 from your finds", and two lines come
// under the split: "Sold your thrift watch: +$55" and the next day's "Tomorrow: Grace again, and a customer's pocket watch."
// (DayDefinition.previewLine). RecapPhoneCheck's budget rises by exactly their words, on evenings with them. The Shop offers
// tomorrow's find, one at a time ("Thrift find for tomorrow"), once the shelf is empty.
//
// 19 OCT 2026 (playtest 7; her: "your text needs to be bolder"; the reviewers: "the phone's secondary lines ... are 12-14 px
// tall at 1080p in mid-grey on cream"). Nothing a player reads on the phone is under 18 px now (the small all-caps kickers,
// the tab labels and the badges' digits 16), and no grey on a light card is lighter than InkSoft (5.8:1 on white; the old
// InkFaint was 2.7:1); the pad's gold focus ring has a dark edge either side, so it reads on an orange button too; the
// app the tab calls Shop is headed "Shop" (it said "Supplies"), and Notes says "Press a name for everything" (nothing is
// tapped on a PC or a pad). The hint under the phone is 22 px with the buttons as icons.
//
// 26 OCT 2026 (Readability; her ask again: "your text needs to be bolder"; the day's word gather found 168 of the phone's texts
// under the floor, most at 16-18 px). One type table (TypeBody and the rest, by the sizes) in place of a size at every line:
// every line a player reads 24 px, the kickers, chips and verdicts 22, the tab names and badges' digits 20 (secondary labels),
// Close up 26, an app's title 32. So the words wrap where they did, the phone is drawn wider (620, was 470) and a little taller
// (990, was 960; it rests 28 up, so the hint under it keeps clear); Tonight is still one screen. The open tab's name is in the
// accent's ink, the badges on the price's deeper orange, a greyed price in OffInk (each 4.5:1 or more), and the hint under the
// phone 24 px with the skin's shadow (it sits over the café).
//
// THE PHONE BY DAY (playtest 3, session 3, 7 Oct 2026; claude/playtest-3-sessions-2-6-plan.md §3.4). A second phone, made
// by PausePhone, is the pause: Esc (or Start) when nothing else is open brings it up and holds the game still. It is
// this phone in another mode, so it looks, scrolls and steers the same, with fewer apps:
//
//   Today      (by day; the Reviews tab, renamed) today so far on the dark card: the till big and "today +$X" under it
//              (since 2 Nov 2026 the HUD's jar's words: one money object, one meaning; until then the takings big and the
//              till in a row), the café's stars (and what's still needed for the first, today's reviews counted in) and the
//              time; then the reviews as they come in (the reputation's live cards), newest first.
//   Notes      the notebook, as at closing.
//   Settings   sound, controls (the bench's sticks among them), the morning (the day intro: Full, Short or Off) and the
//              picture (GameSettings), and Quit, which says plainly that the day so far isn't kept.
//
// At night it opens on Notes, with Settings. Its bottom button is "Back to work" ("Back to the night"), and Esc, Start
// or B put it away too (PausePhone). It draws over everything but the pad's cursor (95).
//
// THE PHONE MOVES (23 Oct 2026; his note of 22 Oct: "I also would like more juice to happen on the settings or on the phone, like
// when transitioning on, when moving to different like buttons or moving down to a different category on the phone. Like, I want
// there to be like juice, I want there to be a feeling, I want there to feel good, you know."). Every motion is quick (none over
// 0.2 s), runs on the phone's own unscaled clock (the phone pauses the game) through UiTween, and never stands in the way: a press
// during a motion finishes it at once and then acts.
//   * Out and away: the phone rises from the bottom with a slight overshoot as it comes out, its dim fading in (a game resumed
//     at closing shows it at once: it never came out of a pocket); the pause phone drops away as it is put away, while the game
//     already has its input back (PausePhone gives it back that frame). The closing recap still goes at once when Close up is
//     pressed: RecapUI switches it off itself, and the night's fade follows.
//   * Another app: it slides in from the side it was asked for (Q/LB from the left, E/RB from the right, a tab or a key by its
//     order), a third of the screen's width, as its rows (a card and its shadow, a heading) rise 12 units into place and fade in
//     a beat apart. Only the rows in the window move, and the last starts by 0.1 s: everything has settled in a quarter second.
//   * The tab bar: a soft pill behind the open tab's icon slides to the new tab, the two tabs' colours cross over, and the new
//     icon pops (1 to 1.15 and back).
//   * The pad: the gold ring glides from button to button, resizing on the way (hugging the part of a button inside the window
//     while it scrolls in, and keeping its place until some of it shows), and the app scrolls after it in a glide; LB/RB and A
//     give a short, light rumble (Settings' Vibration).
//   * A press: the button squishes to 0.94 and springs back past 1.03, with the tap. A price out of reach shakes a little when
//     clicked, and makes no sound (the bank has nothing that says "no" softly yet; Audio's to name).
//   * Scrolling: the wheel glides to where it used to jump; the keys and the stick ease in and out of their speed.
//   * Settings: a slider's knob follows its value in a glide (dragged by the mouse, it stays under the pointer); a switch's knob
//     slides across as its colour turns, with the tap.
// Settled says that nothing on the phone moves (the takings' count-up and the split's landing keep their own flags): the labs wait
// for it before they read a position, a size or a colour, or take a photo. MotionScale slows it all down for a lab's photo.
//
// ONE PERSON, ONE PICTURE (1 Nov 2026, his playtest, N104, 25:13: "Why does Grace have an icon and then on top Grace doesn't
// have an icon?"). Day 2's Tonight showed Grace's review under a red lettered disc and her notebook line, just below it, under
// her picture: two rules for one person on one screen (reviews drew Avatar; the notebook NotePhotos). One rule now (Face): a
// person who has a picture of their own (NoteSubjects' people: Grace, the Officer, the man at the bins) wears it on every line
// of the phone, reviews included; the lettered disc is for everyone else (the walk-ins, a regular with no picture yet). His
// friend's portraits (N051) will come in through the same pictures (NotePhotos: a PNG named after the person's key). Tonight's
// notebook line too (the recap lab, 1 Nov): beside "Grace" it wore the newest fact's subject (Barnaby's picture on a day the
// fact was his), so it now wears the person's picture, as their review line and their row in Notes do (NotebookLine).
//
// THE HOME SCREEN (2 Nov 2026, Round 2; his decisions D6 and D11 after the 1 Nov playtest, which reverse the 6 Oct one-screen
// rule). His words: "It needs to show everything right when you open the phone. It needs to say one, two, three, how many
// stars? It needs to bounce with juice" (N047); "Me as a player, I'm just gonna spam X to just get through things, and I'm not
// gonna know that I could be able to franchise" (N048); "So we'll press More, which I don't like" (N049); and "I want the player
// to know what to do, but I don't want to hold their hand entirely" (N153). Show everything as pictures, not sentences:
//   Tonight    the day's money on the dark card (counting up, as before, and landing the moment it reaches the day's figure),
//              what it was made of and tomorrow's line; then the STAR BAR, the café's five stars along one bar with the
//              second café at its end (his D11: the goal as a picture), "31 / 80 reputation" under it and "New star!" on the
//              day one lands (the bar fills with today's reputation as the money counts; a new star pops as it lands; the card
//              opens Franchise); then the three review cards; then the DOCK, five app tiles with badges: Reviews, Franchise
//              (a star the day a star lands), Shop ("!" while cups or beans are low), Notes (how many facts are new), and the
//              Café, which opens Arrange the café (N048: "that I could be able to upgrade or increase whatever I want with
//              furniture"; its "!" says Day 1's first table waits, which was the Shop's until now); Close up below them. No
//              notebook line, no low-stock line and no More: the badges say those. On the first evening Franchise and Shop
//              hop once as the money lands (N047's "bounce"; once, so the hand isn't held). The dock is the phone's own, like
//              the tab bar: it never scrolls away, whatever the evening holds. The tab bar keeps Tonight, Reviews, Franchise,
//              Shop and Notes, so the keys and the pad's shoulders do what they did (1-5, Q/E, LB/RB); the Café is a tile,
//              not a tab, and is last on the dock so 2-5 still match the first four tiles. The Reviews tab is a speech bubble
//              now: stars only ever mean the café's (playtest 4's rule), and the star bar is the café's.
//   Franchise  a picture (D11): Ace's café, the second Ace's greyed beside it, the five stars between them, and one line, "Five
//              stars, and HQ backs a second Ace's across town."; the bar's numbers under it. HQ's requests, the stars'
//              names and "With a fee to save for" are gone ("I'm clueless what that part means", N053; "22 to go" read as
//              days, N053a; the mortgage stays story, no bill). The day's lesson moved to Reviews, under its bars.
//   Shop       the thrift card says why (his N106, "I don't understand why we're doing this"): "Junk Ace fixes and sells. Junk
//              pays the mortgage."; the restock is two packs (N056, ShopInventory's header): "A sleeve of 20 cups" for $12 and
//              "A 1 kg bag of beans" for $18, each its own button.
//   Notes      opened on a person (N155: "this is just word vomit... I'm not reading all this as a player"): what has lapsed is
//              left out and a fact said twice shows once (NotebookEntries' tables), the rest by kind, where they live first,
//              then when, what they own, what they said, who they are to someone, Ace's secrets, newest first in each, each
//              with its kind's chip (the night page's marks). Three are shown and the rest fold behind "4 more"; today's are
//              never folded (the row said "1 new").
// The words on the home (everything but the review cards, the dock's names too) still count against the closing screen's
// budget (WordBudget.ClosingScreen, with the split's and the thrift lines' own room), and RecapPhoneCheck reads the star bar's
// numbers from ReputationRules.StarThresholds, never copies them.
//
// ONE BAR ON EVERY PAGE (7 Nov 2026, Round 3; his 6 Nov playtest and his pick N3 a, "All three: the dock everywhere, the Shop as
// tiles, Details as pictures"). His words: "whenever we go to franchise and other tabs on the phone, the apps go away, which I
// would prefer to kind of look like a phone in itself"; "i like how the logos or apps look now on the phone but still see it
// change whenever we move to a different page on the phone"; "Shop... I would prefer it to look like an actual shopping screen
// with apps, with icons. The whole premise of phone, it should be less words and more pictures"; "Details... It looks very,
// very ugly. Just a bunch of words." So, reversing Round 2's call 2 (the apps kept a tab bar):
//   * THE BAR. The home's dock is every page's bottom: the same five picture tiles (Reviews, Franchise, Shop, Notes, the Café),
//     their names and badges, in the same place on Tonight, Reviews, Franchise, the Shop and Notes, with Close up under it at the
//     foot of the screen. The grey tab bar is gone. Where you are is the bar's own highlight: the open app's tile stands on a
//     white plate with its name in the accent (nothing is lit on the home, which has no tile), and as the app changes the plate
//     slides to the new tile, the names' colours cross over and the new tile pops (the tab bar's motion, moved onto the tiles).
//     The way home is "‹ Tonight" where a phone keeps its back link (the status bar's left, on the apps; the time stays on the
//     home), and on a pad ○ (his view of N3: "○ goes home"); the keys are as they were (1, Q/E and the arrows; LB/RB).
//   * THE PAUSE PHONE gets the same bar (the brief: "or he will meet the old one by day"): Today, Notes and Settings by day,
//     Notes and Settings at night, each a picture tile, the open one lit, "Back to work" under them.
//   * THE SHOP AS TILES, three to a row: For Tomorrow (the thrift find, the sleeve of cups, the bag of beans) and Upgrades (the
//     six), each a picture, a name of one to three words, one quiet line (what it sells for, what's left, its levels as dots) and
//     its price, which is the button. The till is a chip by the title. Gone with the rows: YOUR CAFÉ (the Café tile is on every
//     page), the find's sentence and its line of why ("sells $110" over its price says why in numbers), "Paper cups", "Coffee
//     beans", "Packs go on the back shelf.", the low-stock box (the low pack wears the Shop's "!"), the upgrades' sentences and
//     "Lv.", and the pointer line. About 150 words became about 40 (ShopWords, which the lab holds).
//   * DETAILS AS PICTURES. Reviews' dark card is the day's figure big, then four tiles, each a picture, a number and a word: your
//     work, the café's guests, the reviews and the reputation (on an evening a find sold, the finds in the reviews' place: the
//     summary under the card says the reviews). The Details button and its twelve label-and-number rows are gone. And one number
//     (3.13; his Day 1: the card said $300 and Details "Earned today $245"): the tiles' money adds up to the card's figure, the
//     find's sale counted in, as Tonight's split does.
//   * START IS THE TASK (his N5: "I'm gonna press start to see on the objective what my current task is"): the pause phone's first
//     card is the Now line's task, big, with its icon, by day before the money and at night at the top of Notes (PausePhone
//     reads the line the moment Start is pressed; the line itself hides while the phone is up).
//   * TITLE CASE on the phone's labels (his 19 Oct review standard: every word read at a glance, and capitals lose the word shape
//     a slow reader uses): "Wednesday · Day 3", the sections ("For Tomorrow", "Sound"), "Max", "New".
//
// THE PHONE SAYS IT (29 Nov 2026, "the café is the baby"; his words that night: "I want more attention to detail to be honest, not
// with the assets but with the mechanics of the overall game. It still lacks in feeling like a game or something that you can hold
// and see that you are progressing towards"). The reviewer's finding: the game counts his progress correctly and does not show
// it. Four things the phone already knew and never said; no rule of the game changes, and each is by its own code:
//   * WHAT AN UPGRADE DOES (the Shop): the header's one line is the line of the tile the pad's ring is on or the pointer is over
//     ("Screws come out faster."), empty with nothing pointed at, the same after a buy. A pad can stand on a price out of reach
//     now (it shakes on A as on a click), so every tile can be asked. (WHAT IT DOES, by BuildShop.)
//   * THE CAFÉ CAN GROW (the bar): the Café tile wears its "!" on any evening after the first on which a dust sheet still lies
//     and the till holds the cheapest piece with seats on sale; Day 1's "!" stays the free first table's. (CafeCanGrow.)
//   * GUESTS AND SEATS (Tonight, Reviews): "7 guests · 10 seats" beside the guests' money, once a screen: on Tonight over the
//     split's "$10 from café guests", on Reviews under the money card's guests' tile. (GuestsLine.)
//   * A REVIEW'S POINTS (Tonight, Reviews, the pause phone's Today): the verdict's pill says them, "Loved it +2", "Never again
//     -2", "Fine" alone, so the rows add up to the day's "+2 reputation". (Verdict.)
// And the same night, the rule the stars got ("money grows the room, which is his; stars grow the shop front, which is HQ's":
// StarPrizes; each star's things arrive the morning after it is counted):
//   * WHAT EACH STAR BRINGS (Quests): every rung of HQ's ladder carries HQ's small mark and StarPrizes.Words under its name,
//     softer once it is done: the ladder is the record of what HQ has sent. (PrizeLine, by QuestRow.)
//   * THE EVENING'S PROMISE (Tonight's stars card): one soft line with HQ's mark, "By morning: tables on the pavement" on the
//     evening a star lands, "Next star: the East Street sign" on any other, nothing at five stars. (StarPromise.)
//   * THE CAFÉ THEN AND NOW (Tonight, between the stars and the reviews): the album's first morning beside this morning, each
//     with its day, both cut to the café and its pavement (AlbumCrop); no card until there are two pictures of two days, so
//     the first evening stays one screen. From then Tonight scrolls for it: the reviews follow the pictures. (AlbumCard.)
// ---------------------------------------------------------------------------
[DisallowMultipleComponent]
public sealed class RecapPhone : MonoBehaviour
{
    // 2 Nov 2026 (THE HOME SCREEN): the Café is the home's fifth tile, Arrange the café; it is not a tab (it opens Arrange, which
    // puts the phone away), so it comes last and nothing that walks the tab bar ever lands on it.
    public enum App { Tonight, Reviews, Franchise, Shop, Notes, Settings, Cafe }
    // 10 Nov 2026 (the spine): the third app is the Quests (the Franchise picture is its café card: BuildFranchise). The enum keeps its
    // name (the labs' and the dock's keys); only what the player reads changed.
    public static readonly string[] AppNames = { "Tonight", "Reviews", QuestsTitle, "Shop", "Notes", "Settings", "Café" };
    /// <summary>10 Nov 2026 (the spine): the third app's name as the player reads it.</summary>
    public const string QuestsTitle = "Quests";
    public const int Apps = 7;

    /// <summary>What this phone is for: the closing recap, or the pause by day or at night (PausePhone).</summary>
    public enum Mode { Recap, Pause, NightPause }
    public Mode Kind { get; private set; } = Mode.Recap;

    // The apps each mode shows, in tab order.
    static readonly App[] RecapApps = { App.Tonight, App.Reviews, App.Franchise, App.Shop, App.Notes };
    // 10 Nov 2026 (the spine): the Quests are on the pause phone by day too ("what am I doing?" is one press away); and a cart
    // has no reviews, no shop and no room to arrange, so its evening is Tonight, the Quests and Notes.
    static readonly App[] DayPauseApps = { App.Reviews, App.Franchise, App.Notes, App.Settings };
    static readonly App[] CartRecapApps = { App.Tonight, App.Franchise, App.Notes };
    static readonly App[] CartHomeApps = { App.Franchise, App.Notes };
    static readonly App[] NightPauseApps = { App.Notes, App.Settings };
    static readonly App[] SettingsAlone = { App.Settings };
    App[] Visible => Kind == Mode.Recap ? Spine.OnCart ? CartRecapApps : RecapApps
        : SettingsOnly ? SettingsAlone : Kind == Mode.Pause ? DayPauseApps : NightPauseApps;

    /// <summary>
    /// 7 Nov 2026 (Round 5; his N005 on 1 Nov at the title: "So, like, why can I quit from the settings? You know?"; D7 A: "Quit only
    /// on the title and on the pause phone's last row"). The pause phone opened from the start screen for its Settings (TitleScreen
    /// sets it once the phone is up; any other opening clears it): Settings alone, without the day's tiles on the bar (no Today, no
    /// Notes: there is no day yet) and without its Leaving card (the title has its own Quit, one row under Credits). By day and at
    /// night the pause phone keeps Quit as its last row, as he used it to leave on 1 Nov (N177).
    /// </summary>
    public bool SettingsOnly { get; set; }
    /// <summary>The apps on the tab bar now, in order.</summary>
    public IReadOnlyList<App> VisibleApps => Visible;
    // The home's dock (2 Nov 2026), in order: the apps after Tonight, then the Café (in a scene with a café to arrange). Since
    // 7 Nov 2026 it is every page's bar (ONE BAR ON EVERY PAGE, the header).
    static readonly App[] HomeApps = { App.Reviews, App.Franchise, App.Shop, App.Notes, App.Cafe };
    /// <summary>The tiles on the bar now, in order: the recap's five (the Café only where there is a café layout to arrange) on
    /// every page; the pause phone's own apps (7 Nov 2026: Today, Notes, Settings by day; Notes, Settings at night).</summary>
    public IReadOnlyList<App> DockApps
    {
        get
        {
            if (Kind != Mode.Recap) return SettingsOnly ? Array.Empty<App>() : Visible;   // 7 Nov 2026: no bar over the title's Settings
            var shown = new List<App>(HomeApps.Length);
            foreach (App app in Spine.OnCart ? CartHomeApps : HomeApps) if (app != App.Cafe || CafeOnDock) shown.Add(app);
            return shown;
        }
    }
    static bool CafeOnDock => CafeLayout.Instance != null && ArrangeMode.Instance != null;
    /// <summary>An app's name on its tab: the Reviews app is "Today" on the phone by day.</summary>
    public string LabelOf(App app) => Kind != Mode.Recap && app == App.Reviews ? "Today" : AppNames[(int)app];

    /// <summary>Over the night's notebook (40) and the straight face (45), under the circuit (80) and the night's fade (90).</summary>
    public const int SortingOrder = 60;
    /// <summary>The phone by day (the pause): over everything but the pad's cursor (5000).</summary>
    public const int PauseSortingOrder = 95;

    // ------------------------------------------------------------------ the look (the mock-up's colours)

    static Color Hex(int rgb) => new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1f);

    // The UI skin (playtest 3, session 3; UiSkin) was made from these; the shared ones come from it now, so the phone and
    // the rest of the game can't drift apart. Its green is the brand's (#2E7D5B): money, as on the HUD's cash stack.
    static readonly Color Ink = UiSkin.Ink, Soft = UiSkin.InkSoft, Faint = UiSkin.InkFaint, Line = UiSkin.Rule,
        CardWhite = UiSkin.Card, ScreenColour = UiSkin.Paper, Accent = UiSkin.Accent, AccentSoft = UiSkin.AccentSoft,
        Gold = UiSkin.Gold, GoldSoft = UiSkin.GoldSoft, GoldInk = UiSkin.GoldInk, StarOff = Hex(0xd9d2c8),
        StarOffDark = new Color(1f, 1f, 1f, .16f),
        Green = UiSkin.Brand, GreenSoft = UiSkin.BrandSoft, Red = UiSkin.Red, Track = UiSkin.Track,
        ButtonOff = Hex(0xe6dfd6), Bezel = Hex(0x111111), DarkText = UiSkin.BandText, DarkFaint = UiSkin.BandFaint,
        DarkLine = UiSkin.BandLine, IconBox = Hex(0xf3ede6), Cream = Hex(0xe9dfd3), SaveFailed = Hex(0xffb3a7);
    const string FaintHex = "#6B645C", AccentHex = "#944915";
    // 2 Nov 2026 (THE HOME SCREEN): the dock's panel, a shade under the screen's paper; a star still to come on the star bar
    // (white with a warm grey edge, 2.3:1 against the card: a shape, not words); the bar's track is the skin's.
    static readonly Color DockPanel = Hex(0xebe3d9), StarToCome = Hex(0xbdb2a5), StarEdge = UiSkin.GoldInk;
    // 7 Nov 2026: the apps' own soft colours and tints in one place (their headers, the bar's tiles drawn by the phone before the
    // sheet has them, the Shop's picture panels); and a level not yet bought on a Shop tile (a white dot, a warm grey edge).
    static readonly Color ShopSoft = Hex(0xe5efe7), NotesSoft = Hex(0xece7f5), NotesInk = Hex(0x6b5aa0), SettingsSoft = Hex(0xe6edf0),
        SettingsInk = Hex(0x4f6a7a), LevelToCome = Hex(0xa39a8f);

    // 20 OCT 2026 (Review 2's first full gather, the phone's own photos): words in a colour were still faint on their pale
    // chips. Orange on peach was 2.9:1 ("Low on beans", "+2 reputation", "Let down", "Lv.1"), the grey of a tab that isn't
    // open 2.7:1 (#A79D91, now #756B61: 5.2:1), green on mint 4.2, red on pink 3.9, gold on cream 4.1, a white price on
    // orange 3.6. The chips and boxes keep their colours; only the words on them are deeper, each 4.5:1 or more (WCAG AA
    // for small text): TextOn maps the brand's colour to its ink, and a price's pill is a deeper orange (4.6:1 under white).
    static readonly Color AccentText = Hex(0x944915), GreenText = Hex(0x256a4c), RedText = Hex(0x9e3a30),
        GoldText = Hex(0x86560a), PriceOrange = Hex(0xb35f22), LikedInk = Hex(0x5a7d2c), LikedText = Hex(0x4a6a22),
        OffInk = Hex(0x5c554e);   // 26 Oct 2026 (Readability): a greyed button's words, 5.5:1 on ButtonOff (TabOff was 3.9)

    /// <summary>The colour words take on a pale chip of the given colour: deeper, so they read (see above).</summary>
    static Color TextOn(Color ink)
    {
        if (ink == Accent) return AccentText;
        if (ink == Green) return GreenText;
        if (ink == Red) return RedText;
        if (ink == GoldInk) return GoldText;
        if (ink == LikedInk) return LikedText;   // "Liked it": olive on pale green was 4.1:1, now 5.3
        return ink;
    }

    static readonly Color[] AvatarColours =
    {
        Hex(0x4f7a9a), Hex(0xb8864a), Hex(0x7b6aa3), Hex(0x9a4f4f), Hex(0x5f8a6a), Hex(0x8a6f4f), Hex(0x4f8a8a), Hex(0xa0617f)
    };

    // ------------------------------------------------------------------ sizes, in the canvas's 1080-high units

    // 26 Oct 2026 (Readability; her ask: "your text needs to be bolder"; the word gather found the phone's lines at 16-18 px).
    // The phone is drawn wider (470 to 620) and a little taller (960 to 990), so its words could grow by a third (the type
    // table below) and still wrap where they did: a review line holds about as many words a line at 24 px in the wider phone as
    // it held at 18 in the old one, so Tonight stays one screen. 620 x 990 is still a phone's shape (about 1:1.6).
    const float PhoneWidth = 620f, PhoneHeight = 990f, BezelWidth = 14f;
    const float DisplayWidth = PhoneWidth - 2f * BezelWidth, DisplayHeight = PhoneHeight - 2f * BezelWidth;
    const float StatusHeight = 54f, CloseHeight = 56f;
    // 2 Nov 2026 (THE HOME SCREEN): the dock over Close up on Tonight: a 64-unit tile a cell, its name under it, a badge on its
    // corner. Five cells across the content's width are 111 units each. 7 Nov 2026 (ONE BAR ON EVERY PAGE): the bar on every page
    // of both phones, Close up at the foot under it; the pause phone's two or three tiles keep the same cells, centred, so a tile
    // is the same size and the same distance from its neighbour on either phone. Its names are 22 px now (the round's floor: every
    // word at least 22 px at 1080p), "Franchise" about 94 of the cell's 111. The open app's tile stands on a white plate.
    const float DockHeight = 100f, DockGap = 6f, TileSize = 64f, TileTop = 6f, DockCell = ContentWidth / 5f;
    const float PlateInset = 4f, PlateRadius = 18f;
    const float HopHeight = 14f, HopSeconds = .2f, HopStagger = .07f;   // the first evening's hop: under the phone's 0.2 s rule
    const float BadgeSize = 28f, BadgeRim = 2.5f;   // 7 Nov 2026: 26 to 28, for 22 px digits
    // The foot of the screen: Close up's top, the bar's top over it, and the app's window over the bar (every page alike).
    const float CloseTop = DisplayHeight - 14f - CloseHeight, DockTop = CloseTop - DockGap - DockHeight;
    const float Pad = 18f;                                     // the apps' side margin
    const float ContentWidth = DisplayWidth - 2f * Pad;        // a card's width
    const float CardPadX = 16f, CardGap = 10f;

    // 26 Oct 2026 (Readability): the phone's type, one table instead of a size at every line. Every line a player reads is
    // TypeBody (it was 18 px); the small all-caps kickers, chips and verdicts TypeLabel (16); the tab names and the badges'
    // digits are secondary labels, at the house's 20 px floor (16 and 14). Builders-common: "at least 24 px at 1080p (20 px
    // only for a secondary label), the most important line 28-34 px".
    const float TypeBody = 24f;     // a review line, a fact, a row's name and its line, the day's lines
    const float TypeLabel = 22f;    // Wednesday · Day 3, "Loved it", "New star!", "regular", a section's heading
    const float TypeTab = 22f;      // a lettered avatar's initial (7 Nov 2026: 20 to 22, the round's floor; the tab bar's names, 20, went)
    const float TypeDock = 22f;     // 7 Nov 2026: the bar's names, each under its tile (the round's 22 px floor; they were 20)
    const float TypeBadge = 22f;    // a badge's "2" or "!" (7 Nov 2026: 20 to 22, the floor)
    const float TypeFigure = 60f;   // 7 Nov 2026: the day's figure on Reviews' money card, big (the mock he chose)
    const float TypeStat = 30f;     // ...and each of its tiles' numbers
    const float TypeTask = 30f;     // 7 Nov 2026 (N5): the task on the pause phone's first card, big (the Now line is 26)
    const float TypeButton = 26f;   // Close up for the night / Back to work
    // (TypeLead, 28: the café's level under its stars on Franchise, went with the level's name on 2 Nov 2026: the picture.)
    const float TypeTitle = 32f;    // an app's title
    const float ScrollSpeed = 1100f;                           // keys and the right stick, per second
    const float Unbounded = 100000f;
    // TextMesh Pro's bold is the regular letters thickened, which spreads them out; this pulls them back
    // together, closer to the mock-up's bold (in hundredths of an em).
    const float BoldTightening = -2.5f;

    // The rounded-corner texture: its corner radius is its slice border, in pixels.
    const int RoundPixels = 96;
    const float RoundRadius = 40f;

    // ------------------------------------------------------------------ the motion (23 Oct 2026), in seconds and canvas units
    //
    // His note asked for a feeling, and Bible §4 for a phone that never slows him: so every motion is 0.2 s or less (the
    // target 0.12-0.18), an arrival eases out (quint for what must land precisely, a gentle back for what may settle), an exit
    // eases in, and the whole of an app switch is over within 0.25 s (RecapPhoneCheck holds it to that). Each is one number here.

    const float PhoneY = 28f;                                   // the phone's rest, a little above the screen's middle (26 Oct: 14 to 28, so the taller phone keeps clear of the hint under it)
    const float RiseSeconds = .18f, RiseDistance = 240f, RiseFade = .09f;      // out of the pocket: from below, a slight overshoot
    const float DropSeconds = .14f, DropDistance = 200f;                       // put away: down and out, faster as it goes
    const float SlideSeconds = .16f, SlideShare = 1f / 3f;                     // another app: in from a third of the width
    const float RowSeconds = .14f, RowStagger = .025f, RowLastStart = .10f, RowRise = 12f;   // its rows, a beat apart
    // The bar as the app changes (the tab bar's motion until 7 Nov 2026, moved onto the tiles): the plate's slide, the tile's pop,
    // the names' colours crossing over.
    const float PlateSeconds = .18f, PopSeconds = .16f, NameColourSeconds = .14f, PopScale = 1.15f;
    const float RingSeconds = .12f, RingPad = 9f, RingLeast = 8f;   // the pad's ring: its glide, its margin, the least of a button it hugs
    const float ScrollGlideSeconds = .14f, WheelStep = 18f;     // a wheel notch (the scroll rect's old sensitivity), now a glide
    const float StickEase = .04f, StickRest = 20f;              // the keys' and stick's speed eases in and out (units a second)
    const float SquishSeconds = .18f, ShakeSeconds = .18f, ShakeWidth = 5f;
    const float KnobSeconds = .14f, SliderSeconds = .10f;       // a switch's knob across; a slider's knob after its value
    const float BuzzSeconds = .05f, BuzzLow = .10f, BuzzHigh = .18f;   // a pad's press: the bench's lightest pulse (a tool picked up)

    // ------------------------------------------------------------------ what the rest of the game uses

    /// <summary>What opens and closes (RecapUI's panel): the dim over the café, the phone, the hint.</summary>
    public GameObject Root { get; private set; }
    /// <summary>"Close up for the night" (RecapUI's button: it sets the label and does the closing).</summary>
    public Button CloseButton { get; private set; }
    public TMP_Text CloseLabel { get; private set; }

    public App Current { get; private set; } = App.Tonight;
    // (DetailsOpen went on 7 Nov 2026 with the Details button: the money card is pictures, always open.)
    /// <summary>Whose facts are open in Notes (a NotebookPerson.who), or "" for the list alone.</summary>
    public string OpenPerson { get; private set; } = "";

    // What the phone showed when it was last built (for the checks and reports).
    /// <summary>A star landed today: Franchise wears a star (the tab and the home's tile; a gold dot until 2 Nov 2026).</summary>
    public bool FranchiseStar { get; private set; }
    public bool ShopAlert { get; private set; }
    /// <summary>24 Oct 2026 (Furniture): Day 1's evening, nothing bought yet: the first table waits. Its "!" is on the home's Café
    /// tile since 2 Nov 2026 (it was the Shop's; the Shop's "!" is the stock's alone now, as his D6 says).</summary>
    public bool FirstTableBadge { get; private set; }
    /// <summary>29 Nov 2026 (the phone says it): an evening after the first on which the café can grow (CafeCanGrow: a dust sheet
    /// still lies and the till holds the cheapest piece with seats on sale): the Café tile wears its "!" then too.</summary>
    public bool CafeGrowBadge { get; private set; }
    public int NotesNew { get; private set; }
    /// <summary>2 Nov 2026: the star bar as last built on Tonight (or Franchise): the stars filled, the share of the bar filled
    /// (0-1, five even segments, one a star), and its line ("31 / 80 reputation").</summary>
    public int StarBarStars { get; private set; }
    public float StarBarShare { get; private set; }
    public string StarBarLine { get; private set; } = "";
    /// <summary>2 Nov 2026: how many tiles hopped on the first evening (Franchise and Shop: 2), once that evening.</summary>
    public int Bounces { get; private set; }
    public int ReviewCardsShown { get; private set; }
    public int Builds { get; private set; }
    /// <summary>Tonight, as last built: its words before the review lines (the budget), the review lines shown, the people listed in Notes.</summary>
    public int TonightWords { get; private set; }
    public int TonightLines { get; private set; }
    public int PeopleListed { get; private set; }
    /// <summary>Tonight's takings split as last built ("$132 from your work · $10 from café guests"; "" on an evening the café's
    /// guests paid nothing), and the words it added to TonightWords.</summary>
    public string TonightSplit { get; private set; } = "";
    public int TonightSplitWords { get; private set; }
    /// <summary>24 Oct 2026 (Days): Tonight's thrift lines as last built ("Sold your thrift watch: +$55", "Tomorrow: ..."; "" when
    /// none), and the words each added to TonightWords (RecapPhoneCheck's budget rises by exactly those).</summary>
    public string TonightSold { get; private set; } = "";
    public string TonightTomorrow { get; private set; } = "";
    public int TonightSoldWords { get; private set; }
    public int TonightTomorrowWords { get; private set; }
    /// <summary>29 Nov 2026 (the phone says it): the guests' count beside the guests' money as Tonight last built it ("7 guests ·
    /// 10 seats"; "" on an evening the café's guests paid nothing), and the words it added to TonightWords.</summary>
    public string TonightGuests { get; private set; } = "";
    public int TonightGuestsWords { get; private set; }
    /// <summary>Tonight's split is on screen in full (it lands as the count-up does).</summary>
    public bool TonightSplitShown => tonightSplit != null && tonightSplit.gameObject.activeInHierarchy && tonightSplit.alpha >= .99f;
    /// <summary>Today's takings are still counting up (or about to, a quarter of a second after the evening's phone opens).</summary>
    public bool TakingsCounting => countSince >= 0f;
    /// <summary>9 Nov 2026 (the director's run 3: the day's-end phone read "$0 earned today" after a "today +$145" HUD), for the labs:
    /// the takings' figure as it reads now ("$0" while the count is about to start), and the day's total it counts up to.</summary>
    public string TakingsText => todayMoney != null ? todayMoney.text : "";
    public int TakingsTotal => todayEarned;

    /// <summary>Nothing on the phone is moving: no rise or drop, slide, rows arriving, tab pill, squish, shake, ring glide, scroll
    /// glide or easing, slider or switch knob (23 Oct). The labs wait for it before they read a position, a size or a colour, or
    /// take a photo. (The takings' count-up and the split's landing are words, with their own flags: TakingsCounting,
    /// TonightSplitShown.)</summary>
    public bool Settled => !motions.Running && !ringGliding && !scrollGliding && Mathf.Abs(scrollVelocity) < StickRest && !closing
                           && !KnobsGliding && (scroll == null || scroll.velocity.sqrMagnitude < 1f)
                           && !(bounceArmed && Current == App.Tonight);   // 2 Nov: the first evening's hop is still to come

    /// <summary>Fix round 3 (2 Nov 2026), for the checks' reports: what keeps the phone from Settled now, in words ("" when it is
    /// still): the motions running and how long they have left, the pad's ring gliding, the scroll gliding or coasting under the
    /// keys or stick, the drop, a switch's knob, the scroll rect's own coasting, the first evening's hop still to come.</summary>
    public string MovingNow
    {
        get
        {
            var parts = new List<string>();
            if (motions.Running) parts.Add($"{motions.Count} motion(s), {MotionLeft:0.00} s left on its clock");
            if (ringGliding) parts.Add("the pad's ring gliding");
            if (scrollGliding) parts.Add("the scroll gliding");
            if (Mathf.Abs(scrollVelocity) >= StickRest) parts.Add($"the keys' or stick's scroll at {scrollVelocity:0} a second");
            if (closing) parts.Add("dropping away");
            if (KnobsGliding) parts.Add("a switch's knob");
            if (scroll != null && scroll.velocity.sqrMagnitude >= 1f) parts.Add($"the scroll rect coasting at {scroll.velocity.magnitude:0} a second");
            if (bounceArmed && Current == App.Tonight) parts.Add("the first evening's hop still to come");
            return string.Join(", ", parts);
        }
    }

    /// <summary>Seconds until the motion running now has ended (0 when nothing moves; the keys' and stick's easing aside), as the
    /// phone schedules it: real time, but for the frame after a build, which counts at most a 60th of a second (Now). An app
    /// switch's, read the frame it begins, is the whole of it (RecapPhoneCheck: within 0.25 s).</summary>
    public float MotionLeft
    {
        get
        {
            float now = Now(), left = motions.Left(now);
            if (ringGliding) left = Mathf.Max(left, ringSince + RingSeconds - now);
            if (scrollGliding) left = Mathf.Max(left, scrollSince + ScrollGlideSeconds - now);
            for (int i = 0; i < knobs.Count; i++) if (knobs[i].gliding) left = Mathf.Max(left, knobs[i].since + SliderSeconds - now);
            if (closing) left = Mathf.Max(left, closeAt - now);
            return Mathf.Max(0f, left) / Mathf.Max(.001f, MotionScale);
        }
    }

    /// <summary>Labs only: how fast the phone's motion runs (1 in play; a lab slows it to photograph a motion on its way).</summary>
    public float MotionScale { get; set; } = 1f;

    /// <summary>The pad's gold ring (labs: once the phone is still, it sits exactly on the selected button).</summary>
    public RectTransform FocusRing => focusRing;

    /// <summary>The pause phone is dropping away: the game has its input back already, and nothing on the phone takes any.</summary>
    public bool Closing => closing;

    TMP_FontAsset font;
    RectTransform phoneBody, viewport, content, focusRing, closeRect;
    // 7 Nov 2026 (ONE BAR ON EVERY PAGE): the status bar's left, where "‹ Tonight" goes on the recap's apps (built with the app).
    RectTransform backArea;
    ScrollRect scroll;
    TMP_Text clockText, hintText;
    readonly List<Button> contentButtons = new List<Button>();
    readonly Dictionary<Button, string> buttonKeys = new Dictionary<Button, string>();
    readonly List<Object> made = new List<Object>();    // textures and sprites made while playing
    static readonly Vector3[] corners = new Vector3[4];

    bool dirty = true, scrollToTop = true, hintForPad, hintWritten, hintOnHome, hintSettingsAlone;
    // The pad's routes: every pressable thing in the current app in build order, and which row it's on (a row of pills
    // shares one: the D-pad goes along it left and right).
    readonly List<Selectable> navOrder = new List<Selectable>();
    readonly List<int> navRows = new List<int>();
    readonly Dictionary<Slider, string> sliderKeys = new Dictionary<Slider, string>();
    int navRow;
    bool sameRow;
    // Today's takings count up from $0 the first time an evening's phone shows them (6 Oct 2026, juice).
    TMP_Text todayMoney;
    int todayEarned, todayShown;
    float countSince = -1f;
    bool countDue = true;
    const float CountSeconds = .9f;
    // Tonight's split comes up as the count lands, over a quarter of a second (29 Nov 2026: and the guests' count over it, with it).
    TMP_Text tonightSplit, tonightGuests;
    const float SplitFade = .25f;
    GameObject lastRevealed;
    ReputationLedger preview;   // a made-up day (Fixit Fidget > Reputation > Preview), until the phone closes
    Notebook notesPreview;      // 2 Nov 2026: a made-up notebook (RecapPhoneCheck's Notes page), until the phone closes
    Sprite rounded, ring, focusRingSprite, circle, star, house, bag, note, tick, cupBody, cupLid, bean, beanCrease, moon, gear, bubble, sun;
    // 2 Nov 2026 (THE HOME SCREEN). The dock: the phone's own, over Close up, its tiles built with the app (7 Nov 2026: on every
    // page of both phones). What each tile's badge says as drawn ("star", "!", "2" or ""), for the checks; each tile's picture box
    // and name (the open one pops and its name crosses over to the accent as the app changes); the open app's plate.
    RectTransform dock, dockPlate;
    readonly string[] dockBadges = new string[Apps];
    readonly RectTransform[] dockTiles = new RectTransform[Apps];
    readonly TMP_Text[] dockNames = new TMP_Text[Apps];
    // 7 Nov 2026: the frame the phone last came up (the pad's ○ that closed Arrange the same frame doesn't also take it home).
    int shownFrame = -10;
    // 7 Nov 2026 (N5): the pause phone's task, the Now line as it stood when Start was pressed (its words and its chip).
    string taskWords = "", taskIcon = "";
    // The first evening's hop: due once an evening (NewEvening), armed when Tonight is built on Day 1, run as the money lands.
    bool bounceDue = true, bounceArmed;
    readonly List<RectTransform> bounceTiles = new List<RectTransform>(2);
    // The star bar's fill grows with the money as it counts (from this morning's reputation to tonight's), and the star that
    // landed today pops as it lands. Both are Tonight's (or Franchise's) last build's.
    RectTransform barFill, newStar;
    float barFrom, barTo, barHeight;
    bool starPopDue;
    // Notes (2 Nov 2026): whose folded facts are shown too ("" for none: three a person, today's always).
    string unfoldedPerson = "";
    // The Shop says what an upgrade does (29 Nov 2026; WHAT IT DOES, by the Shop's code): the header's line (made with the Shop,
    // null on every other app), each tile's line by its price's key as last built, the tile under the pointer (TileHover; "" for
    // none), and the key whose line the header holds now ("" for none). The last two outlive a build of the same app, so after a
    // buy the same place holds the same line.
    TMP_Text shopLine, headerName;
    // The café then and now (29 Nov 2026; AlbumCard): a lab's own pictures in the album's place (PreviewAlbum), until told otherwise.
    bool albumGiven;
    Texture albumFirst, albumLatest;
    int albumFirstDay, albumLatestDay;
    readonly Dictionary<string, string> shopLines = new Dictionary<string, string>();
    readonly HashSet<string> shopInReach = new HashSet<string>();
    string shopHover = "", shopSaid = "";
    // The upgrade just bought with the mouse ("" for none): its line stays in the header until the pointer really moves (TileHover).
    string shopHeld = "";

    // The motion (23 Oct 2026; UiTween). Its clock is the phone's own: unscaled time (the phone pauses the game), times MotionScale,
    // moved on once a frame by the first thing that asks (Now), so a motion begun anywhere in a frame starts from that frame.
    readonly UiTween.Set motions = new UiTween.Set(96);
    float motionNow;
    int motionFrame = -1, madeFrame = -1;
    int builtFrame = -10;             // the frame an app was last built (Rebuild): the next one counts at most a 60th of a second (Now)
    CanvasGroup rootGroup;            // the dim, the phone, the ring and the hint: they fade in and out together
    bool closing;                     // the pause phone dropping away (PutAway); Root goes off at closeAt
    float closeAt;
    bool cascadeDue;                  // the next build's rows arrive one after another (an app opened, the phone came out)
    int cascadeFrame = -1;            // ...and a second build in the same frame does it again
    int slideFrom;                    // the side the next app comes in from (Step: -1 the left, 1 the right; 0: by its order)
    // The pad's ring: where it's drawn (the screen's units), what it's around, and its glide from the last button.
    bool ringOn, ringGliding;
    GameObject ringFor;
    Vector2 ringCentre, ringSize, ringFromCentre, ringFromSize;
    float ringSince;
    // The scroll: a glide to a place (the wheel, the pad's ring), or the keys' and stick's speed easing in and out.
    bool scrollGliding;
    float scrollFrom, scrollTo, scrollSince, scrollVelocity, scrollWritten;
    // The last press (a button's key, and when): its squish and a switch's knob carry on into the app built again after it.
    string pressKey;
    float pressAt = -10f;
    float buzzUntil = -1f;            // a pad press's rumble stops then (real time)
    // Each slider's knob, following its value (SliderRow adds them; a build clears them).
    struct Knob
    {
        public Slider slider;
        public RectTransform handle, fill;
        public KnobDrag drag;         // the mouse dragging it: then the knob stays under the pointer (KnobFollows)
        public float from, to, since, shown;
        public bool gliding;
    }
    readonly List<Knob> knobs = new List<Knob>();

    // ------------------------------------------------------------------ making it

    /// <summary>Builds the phone on a canvas of its own, closed. RecapUI calls this once, in Start.</summary>
    public static RecapPhone Create() => Create(Mode.Recap);

    /// <summary>Builds a phone for <paramref name="kind"/>, closed: the recap's (RecapUI) or the pause's (PausePhone).</summary>
    public static RecapPhone Create(Mode kind)
    {
        bool recap = kind == Mode.Recap;
        var go = new GameObject(recap ? "Recap phone (while playing)" : "Pause phone (while playing)",
            typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = recap ? SortingOrder : PauseSortingOrder;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 1f;   // the phone is tall: it keeps fitting the screen's height at any shape
        var phone = go.AddComponent<RecapPhone>();
        phone.Kind = kind;
        if (!recap) phone.Current = App.Reviews;
        phone.Build();
        return phone;
    }

    void Build()
    {
        font = HudFont();
        MakeSprites();

        RectTransform screen = Stretch("Screen", transform);
        Root = screen.gameObject;
        var dim = Root.AddComponent<Image>();
        dim.color = new Color(0f, 0f, 0f, .55f);   // it catches clicks, so none reach the café behind
        // The whole of it fades in as the phone comes out and out as it drops away (23 Oct); while it drops, clicks pass through.
        rootGroup = Root.AddComponent<CanvasGroup>();

        RectTransform body = Anchored("Phone", screen, new Vector2(.5f, .5f), new Vector2(0f, PhoneY), new Vector2(PhoneWidth, PhoneHeight));
        phoneBody = body;
        Paint(body, Bezel, 60f);
        RectTransform display = Anchored("Display", body, new Vector2(.5f, .5f), Vector2.zero, new Vector2(DisplayWidth, DisplayHeight));
        Paint(display, ScreenColour, 48f);
        display.gameObject.AddComponent<Mask>().showMaskGraphic = true;   // the tab bar keeps to the screen's rounded corners

        BuildStatusBar(display);
        BuildContentArea(display);
        BuildCloseButton(display);
        BuildDockArea(display);   // 7 Nov 2026: the bar on every page; the tab bar is gone (ONE BAR ON EVERY PAGE)
        Layout();

        focusRing = Anchored("Selected (pad)", screen, new Vector2(.5f, .5f), Vector2.zero, new Vector2(10f, 10f));
        var ringImage = focusRing.gameObject.AddComponent<Image>();
        // The ring is gold with a dark edge either side (19 Oct 2026: on the orange restock button the gold alone was
        // nearly invisible, the reviewers found), baked into one sprite (FocusRingTexture), so it draws as one image.
        ringImage.sprite = focusRingSprite;
        ringImage.type = Image.Type.Sliced;
        ringImage.pixelsPerUnitMultiplier = RoundRadius / 15f;
        ringImage.color = Color.white;
        ringImage.raycastTarget = false;
        focusRing.gameObject.SetActive(false);

        RectTransform hint = Anchored("Controls", screen, new Vector2(.5f, 0f), new Vector2(0f, 12f), new Vector2(1600f, 30f));
        hint.pivot = new Vector2(.5f, 0f);
        hintText = hint.gameObject.AddComponent<TextMeshProUGUI>();
        // 22 px, rich text on: the buttons are icons (19 Oct 2026, ControlHints). 26 Oct 2026 (Readability): 24 px, and the skin's
        // shadow under it: it is words over the (dimmed) café, which the gather caught at 1.3:1 where the café was bright.
        Style(hintText, TypeBody, Cream, TextAlignmentOptions.Center, false, UiSkin.SemiBold, true);
        UiSkin.Shadowed(hintText);

        Root.SetActive(false);
        // Added while it's off, so they wake when it first comes on (23 Oct): RecapUI switches the recap's phone on and off itself
        // (its panel is Root), and the phone hears it here; the wheel over the apps glides.
        Root.AddComponent<RootWatch>().phone = this;
        viewport.gameObject.AddComponent<WheelGlide>().phone = this;
        madeFrame = Time.frameCount;
    }

    void BuildStatusBar(RectTransform display)
    {
        Paint(Box("Notch", display, (DisplayWidth - 128f) / 2f, 12f, 128f, 32f), Bezel, 16f);
        clockText = Words(display, "", 34f, 20f, 120f, TypeBody, Ink, wrap: false, style: FontStyles.Bold, rich: false);
        Place(clockText.rectTransform, 34f, 16f, 150f, 30f);
        clockText.alignment = TextAlignmentOptions.MidlineLeft;
        // 7 Nov 2026: where "‹ Tonight" goes on the recap's apps (BuildBackLink, built with the app), in the time's place.
        backArea = Box("Back", display, 0f, 0f, (DisplayWidth - 128f) / 2f - 8f, StatusHeight);
        // A battery, for the look: an outline, a charge and a nub. (No number: nothing to report.)
        RectTransform battery = Box("Battery", display, DisplayWidth - 34f - 30f, 24f, 28f, 14f);
        Paint(battery, Ink, 4f);
        Paint(Box("Inside", battery, 2f, 2f, 24f, 10f), ScreenColour, 2.5f);
        Paint(Box("Charge", battery, 4f, 4f, 15f, 6f), Ink, 1.5f);
        Paint(Box("Nub", display, DisplayWidth - 34f - 1f, 28.5f, 3f, 5f), Ink, 1f);
    }

    void BuildContentArea(RectTransform display)
    {
        float top = StatusHeight;
        viewport = Box("Apps", display, 0f, top, DisplayWidth, DockTop - 4f - top);   // over the bar (Layout)
        Paint(viewport, Color.clear, 0f, hits: true);   // the wheel and a drag scroll anywhere over it
        viewport.gameObject.AddComponent<RectMask2D>();
        content = Box("App", viewport, 0f, 0f, DisplayWidth, 10f);
        scroll = viewport.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = viewport;
        scroll.content = content;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.inertia = true;
        // The wheel is the phone's own now (23 Oct: WheelGlide, the same 18 units a notch, as a glide instead of a jump); a drag
        // and its fling stay the scroll rect's.
        scroll.scrollSensitivity = 0f;
    }

    void BuildCloseButton(RectTransform display)
    {
        RectTransform rect = Box("Close up", display, Pad, CloseTop, ContentWidth, CloseHeight);   // at the foot, on every page
        closeRect = rect;
        Image back = Paint(rect, Ink, 16f);
        CloseButton = Pressable(rect, back, null, null, dark: true);
        CloseLabel = Words(rect, Kind == Mode.Recap ? RecapUI.NightLabel : "Back to work", 0f, 0f, ContentWidth, TypeButton, Color.white,
            TextAlignmentOptions.Center, wrap: false, style: FontStyles.Bold, rich: false);
        Place(CloseLabel.rectTransform, 0f, 0f, ContentWidth, CloseHeight);
    }

    // 2 Nov 2026 (THE HOME SCREEN): the dock's place, over Close up; its tiles are built with the app (BuildDock), so they say what
    // the evening's badges say. A soft panel, a shade under the screen's paper, groups the tiles as a phone's dock does. 7 Nov 2026
    // (ONE BAR ON EVERY PAGE): on every page of both phones, in the same place (the tab bar that the apps had went).
    void BuildDockArea(RectTransform display)
    {
        dock = Box("Dock", display, Pad, DockTop, ContentWidth, DockHeight);
        Paint(dock, DockPanel, 22f);
    }

    // 7 Nov 2026 (ONE BAR ON EVERY PAGE; his: "i like how the logos or apps look now on the phone but still see it change whenever
    // we move to a different page"): one foot for every page of both phones. Close up at the very bottom, the bar over it, and the
    // app's window over the bar, so nothing at the foot moves when the app changes (until then the apps had a tab bar under Close
    // up and the home the dock over it, and Close up jumped between them).
    void Layout()
    {
        if (closeRect != null) Place(closeRect, Pad, CloseTop, ContentWidth, CloseHeight);
        if (dock != null)
        {
            Place(dock, Pad, DockTop, ContentWidth, DockHeight);
            bool bar = !(SettingsOnly && Kind != Mode.Recap);   // 7 Nov 2026: the title's Settings has no bar (SettingsOnly)
            if (dock.gameObject.activeSelf != bar) dock.gameObject.SetActive(bar);
        }
        if (viewport != null) Place(viewport, 0f, StatusHeight, DisplayWidth, DockTop - 4f - StatusHeight);
    }

    // ------------------------------------------------------------------ what RecapUI and the checks call

    /// <summary>The apps are built again from the game's data before the next frame is drawn (while the phone is up).</summary>
    public void Refresh() => dirty = true;

    /// <summary>Builds the current app again at once (while the phone is up; otherwise when it next opens).</summary>
    public void RebuildNow()
    {
        if (Root != null && Root.activeInHierarchy) Rebuild();
        else dirty = true;
    }

    /// <summary>A new day's recap: back to Tonight, Notes' list closed, at the top.</summary>
    public void NewEvening()
    {
        countDue = true;
        Current = App.Tonight;
        OpenPerson = "";
        unfoldedPerson = "";
        preview = null;
        notesPreview = null;
        shopHover = shopSaid = shopHeld = "";   // 29 Nov 2026: the Shop's line is the evening's own
        albumGiven = false;          // ...and a new evening's pictures are the album's own
        albumFirst = albumLatest = null;
        bounceDue = true;     // 2 Nov 2026: the first evening's hop, once (armed when Tonight is built on Day 1)
        bounceArmed = false;
        Bounces = 0;
        scrollToTop = true;
        dirty = true;
        Layout();
    }

    /// <summary>Opens one of the apps, at its top. While the phone is up, another app slides in from the side it was asked for and
    /// its rows arrive; the app already open glides back to its top (23 Oct). Whatever was moving finishes first. The Café (2 Nov
    /// 2026) is no app of the phone's: it opens Arrange the café. 7 Nov 2026: on the bar, the plate slides from the old app's tile
    /// to the new one's, the names' colours cross over and the new tile pops (BarMoves).</summary>
    public void Open(App app)
    {
        if (app == App.Cafe)
        {
            OpenCafe();
            return;
        }
        FinishMotion();   // a press during a motion: the motion ends at once, then the press acts
        if (app != App.Tonight) bounceArmed = false;   // the first evening's hop is the home's, then or never
        App was = Current;
        // Where the plate stood on the bar before this (none on the home): the new one slides from there.
        bool plateWas = dockPlate != null && dockPlate.gameObject.activeInHierarchy;
        float plateX = plateWas ? dockPlate.anchoredPosition.x : 0f;
        int side = slideFrom != 0 ? slideFrom : Math.Sign(Order(app) - Order(was));
        slideFrom = 0;
        bool moving = Root != null && Root.activeInHierarchy && !closing;
        float offset = ScrollOffset;
        Current = app;
        quitArmed = resetArmed = false;   // anything else opened takes Quit's question back
        if (app != was) shopHover = shopSaid = shopHeld = "";   // 29 Nov 2026: the Shop's line goes with the page (its tiles are gone)
        scrollToTop = !moving || app != was;
        Layout();
        if (moving && app != was) cascadeDue = true;
        RebuildNow();
        if (!moving) return;
        float now = Now();
        if (app == was)
        {
            // Its own tile again: back to its top in a glide (it was built where it stood).
            if (offset > .5f) GlideScrollTo(0f);
            PopTile(app, now);
            return;
        }
        if (side != 0) motions.MoveX(content, side * DisplayWidth * SlideShare, 0f, now, SlideSeconds, UiTween.Ease.OutQuint);
        BarMoves(was, app, plateWas, plateX, now);
    }

    /// <summary>Opens Notes on one person's facts (the closing screen's notebook line).</summary>
    public void OpenPersonIn(string who)
    {
        OpenPerson = who ?? "";
        Open(App.Notes);
    }

    /// <summary>The next app to the right (1) or the left (-1) in the apps' order (Tonight first), wrapping round. It slides in from
    /// that side, even when it wraps (the press says which way, not the order).</summary>
    public void Step(int by)
    {
        App[] shown = Visible;
        int at = Mathf.Max(0, Array.IndexOf(shown, Current));
        slideFrom = by > 0 ? 1 : by < 0 ? -1 : 0;
        Tap(shown[((at + by) % shown.Length + shown.Length) % shown.Length]);
    }

    // ------------------------------------------------------------------ the phone by day (PausePhone)

    /// <summary>"Quit" pressed twice in Settings (PausePhone quits).</summary>
    public event Action QuitPressed;
    bool quitArmed;
    bool resetArmed;   // 16 Nov 2026: Back to defaults asked again (DefaultsCard)
    /// <summary>True after Quit's first press, until anything else is opened.</summary>
    public bool QuitArmed => quitArmed;
    /// <summary>16 Nov 2026: Back to defaults has been pressed once and asks again (the checks).</summary>
    public bool DefaultsArmed => resetArmed;

    /// <summary>
    /// Opens the pause phone: by day on Today, at night on Notes. 7 Nov 2026 (his N5: "I'm gonna press start to see on the
    /// objective what my current task is"): <paramref name="task"/> is the Now line's task as it stood when Start was pressed, and
    /// <paramref name="taskIcon"/> its chip (a sheet icon name, "" for none): the first card of the page it opens on, big (by day
    /// before the money, at night over Notes). Nothing when the line said nothing.
    /// </summary>
    public void OpenPause(bool night, string task = "", string taskIcon = "")
    {
        if (Kind == Mode.Recap) return;
        Kind = night ? Mode.NightPause : Mode.Pause;
        SettingsOnly = false;   // 7 Nov 2026: a pause by day or at night has the whole phone (the title sets it again after this)
        Current = night ? App.Notes : App.Reviews;
        taskWords = (task ?? "").Trim();
        this.taskIcon = taskIcon ?? "";
        OpenPerson = "";
        quitArmed = resetArmed = false;
        scrollToTop = true;
        dirty = true;
        hintWritten = false;
        CloseLabel.text = night ? "Back to the night" : "Back to work";
        Layout();
        // It rises out of the pocket (RootWatch hears it come on); taken out again while it was still dropping away, it rises
        // from where it had got to.
        bool wasOn = Root.activeSelf;
        Root.SetActive(true);
        if (wasOn) BeginRise();
    }

    /// <summary>Puts the pause phone away: it drops out of sight (PutAway) while the game already has its input back.</summary>
    public void ClosePause()
    {
        quitArmed = resetArmed = false;
        PutAway();
    }

    /// <summary>
    /// Puts the phone away: it drops and fades over DropSeconds (0.14 s) and then goes off (Root). On the way down clicks pass
    /// through it and it takes no keys or pad (23 Oct); Settled is false until it has gone. Taken out again before then, it rises
    /// from where it got to. (The pause phone's way out; RecapUI still switches the closing recap off at once.)
    /// </summary>
    public void PutAway()
    {
        if (Root == null || !Root.activeSelf || closing) return;
        // Whatever else is moving (the squish of "Back to work", a slide) carries on as it drops: the drop takes over the rise.
        float now = Now();
        closing = true;
        closeAt = now + DropSeconds;
        rootGroup.blocksRaycasts = false;   // the mouse's clicks reach the café again,
        rootGroup.interactable = false;     // and A or the D-pad on a button or slider still selected does nothing on the way down
        motions.MoveY(phoneBody, phoneBody.anchoredPosition.y, PhoneY - DropDistance, now, DropSeconds, UiTween.Ease.InCubic);
        motions.Alpha(rootGroup, rootGroup.alpha, 0f, now, DropSeconds, UiTween.Ease.InQuad);
    }

    /// <summary>Scrolls the current app just far enough to show the button or slider with this key (checks' photos). At once, not
    /// in a glide: a check reads what it scrolled to straight after.</summary>
    public bool RevealKey(string key)
    {
        Selectable target = ContentButton(key);
        if (target == null) target = ContentSlider(key);
        if (target == null) return false;
        FinishMotion();   // measured where the rows come to rest, not where they are on the way
        Canvas.ForceUpdateCanvases();
        Reveal((RectTransform)target.transform, false);
        return true;
    }

    /// <summary>A slider in the current app by its key ("master", "music", "effects", "look", "padlook"), or null.</summary>
    public Slider ContentSlider(string key)
    {
        foreach (KeyValuePair<Slider, string> pair in sliderKeys)
            if (pair.Key != null && pair.Value == key) return pair.Key;
        return null;
    }

    /// <summary>The first thing a pad can press in the current app (or the bottom button).</summary>
    public Selectable FirstSelectable
    {
        get
        {
            foreach (Selectable s in navOrder) if (s != null && s.IsInteractable() && s.gameObject.activeInHierarchy) return s;
            return CloseButton;
        }
    }

    // (ToggleDetails went on 7 Nov 2026 with the Details button: Details is the money card's pictures, always shown.)

    /// <summary>Shows a made-up day's reviews until the phone closes (Fixit Fidget > Reputation > Preview a busy day).</summary>
    public void Preview(ReputationLedger sample)
    {
        preview = sample;
        Current = App.Tonight;
        scrollToTop = true;
        Layout();
        RebuildNow();
    }

    /// <summary>2 Nov 2026: Notes shows a made-up notebook until the phone closes, or until it is given null (RecapPhoneCheck's
    /// Notes page: his 1 Nov Grace page, ten lines). Nothing is saved; the evening's own notebook is untouched.</summary>
    public void PreviewNotes(Notebook sample)
    {
        notesPreview = sample;
        OpenPerson = "";
        unfoldedPerson = "";
        RebuildNow();
    }

    /// <summary>29 Nov 2026 (the café then and now), for the labs: Tonight's then-and-now card shows these pictures and days in the
    /// album's place (with either null, or one day twice, there is no card: it takes two), until PreviewAlbumOff or a new evening. It
    /// outlives the phone's going away (unlike Preview), so a lab's whole run can hold the card still. The textures stay the
    /// caller's: the phone never destroys a picture it shows.</summary>
    public void PreviewAlbum(Texture first, int firstDay, Texture latest, int latestDay)
    {
        albumGiven = true;
        albumFirst = first;
        albumFirstDay = firstDay;
        albumLatest = latest;
        albumLatestDay = latestDay;
        if (Current == App.Tonight) RebuildNow();
    }

    /// <summary>29 Nov 2026: the album's own pictures again (CafeAlbum).</summary>
    public void PreviewAlbumOff()
    {
        albumGiven = false;
        albumFirst = albumLatest = null;
        if (Current == App.Tonight) RebuildNow();
    }

    // (Tab(App) went on 7 Nov 2026 with the tab bar: the bar's tiles are DockTile(App).)
    /// <summary>The evening's badge for an app is up (the truth the bar's tiles draw: UpdateBadges). Since 7 Nov 2026 it is read
    /// from the badges' own truth, the tab bar that drew them being gone.</summary>
    public bool BadgeShowing(App app) => BadgeMark(app).Length > 0;
    /// <summary>A badge's words: "!" or a count ("2", "9+"); "" for none and for a star.</summary>
    public string BadgeText(App app)
    {
        string mark = BadgeMark(app);
        return mark == StarBadge ? "" : mark;
    }
    /// <summary>2 Nov 2026: the badge is a star (Franchise, the day a star lands), not a word or a number.</summary>
    public bool BadgeIsStar(App app) => BadgeMark(app) == StarBadge;
    /// <summary>2 Nov 2026 (THE HOME SCREEN): an app's tile on the bar, or null when it has none (Tonight: the home has no tile).
    /// 7 Nov 2026: on every page of both phones (it was the home's alone).</summary>
    public Button DockTile(App app) => ContentButton(DockKey(app));
    /// <summary>What a dock tile's badge says as drawn: "star", "!", a count ("2", "9+"), or "" for none.</summary>
    public string DockBadge(App app) => dockBadges[(int)app] ?? "";
    /// <summary>7 Nov 2026: the app whose tile stands on the bar's plate (lit: where you are), as last built; false on the home.</summary>
    public bool DockLit(App app) => dockPlate != null && dockPlate.gameObject.activeInHierarchy && Current == app && dockTiles[(int)app] != null;
    /// <summary>7 Nov 2026: the bar's plate behind the open app's tile (null on the home, which has no tile), for the checks.</summary>
    public RectTransform DockPlate => dockPlate != null && dockPlate.gameObject.activeInHierarchy ? dockPlate : null;
    /// <summary>A tile's name under it as drawn ("Franchise", "Today"), or null.</summary>
    public TMP_Text DockName(App app) => dockNames[(int)app];
    /// <summary>The dock itself (where nothing else should draw over the tiles), or null.</summary>
    public RectTransform Dock => dock;
    /// <summary>A dock tile's button key: "app:Reviews", "app:Franchise", "app:Shop", "app:Notes", "app:Cafe" (and on the pause phone
    /// "app:Reviews" for Today, "app:Settings").</summary>
    public static string DockKey(App app) => "app:" + app;
    /// <summary>7 Nov 2026: the recap's way home on its apps, "‹ Tonight" in the status bar (key "home"), or null on the home.</summary>
    public Button BackLink => ContentButton(HomeKey);
    /// <summary>The back link's key.</summary>
    public const string HomeKey = "home";
    /// <summary>The back link's words: the home's name after a phone's back chevron.</summary>
    public const string BackWords = "‹ Tonight";
    /// <summary>7 Nov 2026 (N5): the pause phone's task as it opened ("" for none): the Now line's words and its chip.</summary>
    public string TaskWords => taskWords;
    public string TaskIcon => taskIcon;
    /// <summary>Whose folded facts Notes shows too ("" for none: three a person, and today's).</summary>
    public string UnfoldedPerson => unfoldedPerson;
    public IReadOnlyList<Button> ContentButtons => contentButtons;
    /// <summary>The phone itself (its body, bezel included): where nothing else should draw while it's up.</summary>
    public RectTransform PhoneRect => phoneBody;
    public RectTransform Viewport => viewport;
    public float ScrollOffset => content != null ? content.anchoredPosition.y : 0f;
    public float ScrollRange => content != null ? Mathf.Max(0f, content.rect.height - viewport.rect.height) : 0f;
    public bool FocusRingShowing => focusRing != null && focusRing.gameObject.activeSelf;
    public string HintText => hintText != null ? hintText.text : "";

    /// <summary>A button on the phone now by its key: on every page the bar's "app:&lt;App&gt;" (DockKey), and on the recap's apps
    /// the way home, "home" (7 Nov 2026); on Tonight (2 Nov 2026) "stars" (the star bar: Franchise); in the Shop "restock:cups",
    /// "restock:beans" (the packs, 2 Nov 2026), "thrift", "upgrade:&lt;asset name&gt;" (each a tile's price since 7 Nov 2026);
    /// in Notes "person:&lt;who&gt;", "fold:&lt;who&gt;" ("N more"); in Settings "invert", "aimhelp:&lt;Light|Strong|Off&gt;",
    /// "movehelp", "swapsticks", "morning:&lt;Full|Short|Off&gt;", "quality:&lt;Low|Medium|High&gt;", "quit". Null if it isn't
    /// there. (Gone on 7 Nov 2026: "details", Details being pictures; "arrange", YOUR CAFÉ's button, the Café tile being on every page.)</summary>
    public Button ContentButton(string key)
    {
        foreach (KeyValuePair<Button, string> pair in buttonKeys)
            if (pair.Key != null && pair.Value == key) return pair.Key;
        return null;
    }

    /// <summary>Every piece of text in the current app, one per line, as drawn (rich-text tags included).</summary>
    public string ContentText()
    {
        var all = new StringBuilder();
        if (content == null) return "";
        foreach (TMP_Text text in content.GetComponentsInChildren<TMP_Text>(false))
            all.Append(text.text).Append('\n');
        return all.ToString();
    }

    /// <summary>True when the whole of <paramref name="target"/> is inside the apps' window.</summary>
    public bool IsFullyVisible(RectTransform target)
    {
        if (target == null || viewport == null) return false;
        target.GetWorldCorners(corners);
        Vector3 low = viewport.InverseTransformPoint(corners[0]), high = viewport.InverseTransformPoint(corners[2]);
        Rect window = viewport.rect;
        return low.y >= window.yMin - .5f && high.y <= window.yMax + .5f;
    }

    public string Describe()
    {
        if (Root == null) return "Recap phone: not built.";
        return $"{(Kind == Mode.Recap ? "Recap" : Kind == Mode.Pause ? "Pause (day)" : "Pause (night)")} phone: " +
               $"{(Root.activeInHierarchy ? closing ? "dropping away" : "open" : "closed")} on {LabelOf(Current)}, built {Builds} times; " +
               $"{ReviewCardsShown} review cards when Reviews was last built; badges: Franchise {(FranchiseStar ? "star" : "none")}, " +
               $"Shop {(ShopAlert ? "!" : "none")}, Notes {NotesNew}, Café {(FirstTableBadge || CafeGrowBadge ? "!" : "none")}; the star bar " +
               $"{StarBarStars} stars, {StarBarShare:P0} (\"{StarBarLine}\"); the app is {content.rect.height:0} tall in a " +
               $"{viewport.rect.height:0} window, scrolled {ScrollOffset:0}; {(Settled ? "still" : $"moving ({motions.Count} motions, {MotionLeft:0.00} s left)")}.";
    }

    // ------------------------------------------------------------------ every frame, while it's up

    void Update()
    {
        Now();               // the motion's clock moves on every frame, up or not (23 Oct)
        StopBuzz(false);
        if (Root == null) return;
        if (!Root.activeInHierarchy)
        {
            preview = null;
            notesPreview = null;
            // Nothing moves on a phone that's away (a slider set from outside while it was off lands at once), so Settled holds.
            if (motions.Running || KnobsGliding)
            {
                motions.Finish();
                FinishKnobs();
            }
            return;
        }
        if (closing) return;   // dropping away: the game has its input back, and the phone takes none
        HandleInput();
        TrackSelection();
        SayShopLine();
        UpdateHint();
        CountUp();
        LandSplit();
        // 2 Nov 2026 (N047, "It needs to bounce with juice"): the first evening's hop, Franchise then Shop, as the money lands (at
        // once on an evening with nothing to count). Only on the home, and only once (leaving the home first takes it back: Open).
        if (bounceArmed && countSince < 0f && Current == App.Tonight && !closing)
        {
            bounceArmed = false;
            Hop();
        }
    }

    // Today's takings, counting up (the text is made again only when the figure changes).
    // 2 Nov 2026 (the Recap phone lab, 1 Nov: "FAIL the takings still count up from $0 (not yet $142)"): the count eases out, so
    // its figure rounds to the day's total for the last sixth of its 0.9 s (from t 0.85 for $142), while it still said it was
    // counting: the chime and the split under it came 0.14 s after the figure had stopped. It was the screen, not the check: the
    // count lands now the moment the figure reaches the total (TakingsCounting false, the chime, the split), so "counting" always
    // means "not yet the total". The star bar's fill grows with the same curve (today's reputation), and the star that landed
    // today pops as the money lands.
    void CountUp()
    {
        if (countSince < 0f) return;
        if (todayMoney == null)
        {
            // 9 Nov 2026 (looked into for the director's run 3, dayshape/07: "$0 earned today"; the lab had photographed the wrong of two
            // recap phones before its count began, so the game was right): a count whose figure is gone (the page built again without
            // one) has nothing to count into, so it lands at once rather than waiting for ever ("$0" on every later build, the split
            // out of sight, the first evening's hop never coming, Settled never true). A guard; nothing seen has needed it.
            countSince = -1f;
            return;
        }
        float t = (Time.unscaledTime - countSince) / CountSeconds;
        if (t < 0f) return;
        t = Mathf.Clamp01(t);
        float eased = 1f - (1f - t) * (1f - t) * (1f - t);
        int now = Mathf.RoundToInt(todayEarned * eased);
        bool landed = t >= 1f || now >= todayEarned;
        if (landed)
        {
            now = todayEarned;
            eased = 1f;
        }
        if (barFill != null) SetBarFill(Mathf.LerpUnclamped(barFrom, barTo, eased));
        if (now != todayShown)
        {
            todayShown = now;
            todayMoney.text = "$" + now;
            if (!landed) Sfx.Play2D("recap.count", .5f);   // the landing's own chime is the last tick
        }
        if (landed)
        {
            countSince = -1f;
            Sfx.Play2D("recap.counted");
            PopNewStar();
        }
    }

    // Tonight's split stays out of sight while the takings count up, then comes up as they land (with "recap.counted"): the
    // day's total first, then what it was made of. Built after the count (another app and back, a Preview), it's simply there.
    // The count itself is untouched: this only reads whether it is still running.
    void LandSplit()
    {
        if (tonightSplit == null) return;
        float want = countSince >= 0f ? 0f : 1f;
        if (Mathf.Approximately(tonightSplit.alpha, want)) return;
        tonightSplit.alpha = Mathf.MoveTowards(tonightSplit.alpha, want, Time.unscaledDeltaTime / SplitFade);
        if (tonightGuests != null) tonightGuests.alpha = tonightSplit.alpha;   // 29 Nov 2026: the guests' count lands with their money
    }

    // After everything that builds or moves the phone this frame, before it's drawn: the app built if it must be, every motion a
    // step on (a motion begun this frame draws its start), then the ring placed on where its button now is.
    void LateUpdate()
    {
        if (Root == null || !Root.activeInHierarchy) return;
        if (dirty) Rebuild();
        float now = Now();
        motions.Step(now);
        StepKnobs(now);
        StepScroll(now);
        if (closing && now >= closeAt)
        {
            EndClose();
            return;
        }
        PlaceFocusRing(now);
    }

    void HandleInput()
    {
        Keyboard keys = Keyboard.current;
        int step = 0;
        if (keys != null)
        {
            if (keys.qKey.wasPressedThisFrame || keys.leftArrowKey.wasPressedThisFrame) step--;
            if (keys.eKey.wasPressedThisFrame || keys.rightArrowKey.wasPressedThisFrame) step++;
            App[] shown = Visible;
            for (int i = 0; i < shown.Length; i++)
                if (keys[Key.Digit1 + i].wasPressedThisFrame || keys[Key.Numpad1 + i].wasPressedThisFrame)
                {
                    Tap(shown[i]);
                    return;
                }
        }
        if (PadInput.Pressed(PadButton.LeftShoulder)) step--;
        if (PadInput.Pressed(PadButton.RightShoulder)) step++;
        if (step != 0)
        {
            Step(step);
            return;
        }
        // 7 Nov 2026 (his N3, "○ goes home"): on the recap's apps the pad's ○ is the way home, as "‹ Tonight" is. Not the frame the
        // phone came up nor the next: Arrange the café closes on ○ and brings the phone back up in that same frame, on the page it
        // was opened from, and the press that closed it must not also take it home. (The pause phone's ○ puts it away: PausePhone.)
        if (Kind == Mode.Recap && Current != App.Tonight && Time.frameCount > shownFrame + 1 && PadInput.Pressed(PadButton.East))
        {
            Tap(App.Tonight);
            return;
        }

        float move = 0f;   // positive: further down the app
        if (keys != null)
        {
            if (keys.sKey.isPressed || keys.downArrowKey.isPressed) move += 1f;
            if (keys.wKey.isPressed || keys.upArrowKey.isPressed) move -= 1f;
        }
        move -= PadInput.Curved(PadInput.RightStick).y;
        // The keys and the stick set a speed the scroll eases toward (StickEase, 0.04 s), so it starts and stops in a glide rather
        // than a step, coasting to rest within 0.2 s of a release (23 Oct); at an end it stops at once. Closed form in the frame's
        // time, so 15 fps and 60 agree.
        float dt = Time.unscaledDeltaTime, want = Mathf.Abs(move) > .001f ? move * ScrollSpeed : 0f;
        scrollVelocity += (want - scrollVelocity) * (1f - Mathf.Exp(-dt / StickEase));
        if (want == 0f && Mathf.Abs(scrollVelocity) < StickRest) scrollVelocity = 0f;
        if (scrollVelocity == 0f) return;
        scrollGliding = false;   // the keys or the stick have the scroll now
        float before = ScrollOffset;
        ScrollBy(scrollVelocity * dt);
        if (Mathf.Abs(ScrollOffset - before) < .01f && Mathf.Abs(scrollVelocity * dt) > .01f) scrollVelocity = 0f;   // at an end
    }

    // A pad player's selection is kept in view (the D-pad can move it to a button scrolled out of sight).
    // A keyboard-and-mouse player keeps no selection at all: a clicked button would otherwise answer
    // Enter, and the arrows would walk a highlight around the phone.
    void TrackSelection()
    {
        EventSystem events = EventSystem.current;
        if (events == null) return;
        GameObject selected = events.currentSelectedGameObject;
        bool mine = selected != null && selected.transform.IsChildOf(Root.transform);
        if (!PadInput.UsingPad)
        {
            if (mine) events.SetSelectedGameObject(null);
            lastRevealed = null;
            return;
        }
        if (!mine || selected == lastRevealed) return;
        lastRevealed = selected;
        if (selected.transform.IsChildOf(content)) Reveal((RectTransform)selected.transform);
    }

    // The pad's ring, every frame: around the selected button, wherever it is now (rising with the phone, sliding in with its app,
    // scrolling into view). A new button: the ring glides there from where it was, resizing on the way (23 Oct; it used to jump),
    // and lands exactly on it. A button in an app is hugged only where it shows in the window (the scroll brings the rest in).
    // One the D-pad has just moved to while none of it shows yet (the scroll or its app's slide is bringing it in): the ring keeps
    // its last place and glides to it once some of it shows, rather than blinking out and back (the review's finding 1). Any other
    // time none of its button shows (a stick scrolled it away), the ring goes; the first time it shows, it is simply there.
    void PlaceFocusRing(float now)
    {
        EventSystem events = EventSystem.current;
        GameObject selected = events != null ? events.currentSelectedGameObject : null;
        RectTransform target = selected != null ? selected.transform as RectTransform : null;
        Vector2 centre = Vector2.zero, size = Vector2.zero;
        bool candidate = !closing && PadInput.UsingPad && target != null && selected.activeInHierarchy && target.IsChildOf(Root.transform);
        bool inView = candidate && RingAround(target, out centre, out size);
        bool waiting = candidate && !inView && ringOn && selected != ringFor
                       && (scrollGliding || selected != lastRevealed || motions.Has(content, UiTween.Kind.MoveX));
        bool show = inView || waiting;
        if (focusRing.gameObject.activeSelf != show) focusRing.gameObject.SetActive(show);
        if (!show)
        {
            ringOn = ringGliding = false;
            ringFor = null;
            return;
        }
        if (waiting)
        {
            ringGliding = false;   // drawn where it last was; its glide starts when some of the button shows
            return;
        }
        if (!ringOn)
        {
            ringOn = true;
            ringGliding = false;
            ringFor = selected;
        }
        else if (selected != ringFor)
        {
            ringFor = selected;
            ringGliding = true;
            ringSince = now;
            ringFromCentre = ringCentre;
            ringFromSize = ringSize;
        }
        float t = ringGliding ? (now - ringSince) / RingSeconds : 1f;
        if (t >= 1f)
        {
            ringGliding = false;
            ringCentre = centre;
            ringSize = size;
        }
        else
        {
            float e = UiTween.Eased(UiTween.Ease.OutQuint, t);
            ringCentre = Vector2.LerpUnclamped(ringFromCentre, centre, e);
            ringSize = Vector2.LerpUnclamped(ringFromSize, size, e);
        }
        focusRing.anchoredPosition = ringCentre;
        focusRing.sizeDelta = ringSize;
    }

    // Where the ring goes around target, in the screen's own units: the button's box (for one in an app, the part of it inside the
    // window) and RingPad more, half either side; as before, so a still ring sits exactly where it always did. False when none of
    // an app's button is in the window.
    bool RingAround(RectTransform target, out Vector2 centre, out Vector2 size)
    {
        var screen = (RectTransform)Root.transform;
        target.GetWorldCorners(corners);
        Vector2 low = screen.InverseTransformPoint(corners[0]), high = screen.InverseTransformPoint(corners[2]);
        if (target.IsChildOf(content))
        {
            viewport.GetWorldCorners(corners);
            low = Vector2.Max(low, screen.InverseTransformPoint(corners[0]));
            high = Vector2.Min(high, screen.InverseTransformPoint(corners[2]));
        }
        centre = (low + high) / 2f;
        size = high - low + new Vector2(RingPad, RingPad);
        return high.x - low.x >= RingLeast && high.y - low.y >= RingLeast;
    }

    void UpdateHint()
    {
        bool pad = PadInput.UsingPad, home = Current == App.Tonight, alone = SettingsOnly && Kind != Mode.Recap;
        if (hintWritten && pad == hintForPad && home == hintOnHome && alone == hintSettingsAlone) return;
        hintWritten = true;
        hintForPad = pad;
        hintOnHome = home;
        hintSettingsAlone = alone;
        // 16 Nov 2026 (round 1, hole A2; the Start screen lab's 05-settings-from-the-title: "Start Back · LB / RB Apps · Move, adjust ·
        // A Press" under the phone, with no apps to go to, beside the title's own "A Choose · B Back"): Settings over the title is one
        // page, so its line offers only what works there: back (○, as the title's own back; Start and Esc put it away too), move and
        // adjust, press. No Apps (there are none) and no Jump. The title's own strip steps aside meanwhile (TitleMenuUI.ToSettings).
        if (alone)
        {
            hintText.text = pad
                ? $"{PadInput.Label(PadButton.East)}  Back        {PadInput.Icon("dpad_updown", "D-pad")}  Move, adjust        {PadInput.Label(PadButton.South)}  Press"
                : $"{ControlHints.Key("Esc")}  Back        {ControlHints.Key("W")} / {ControlHints.Key("S")}  Scroll        {ControlHints.Key("Click")}  Press";
            return;
        }
        // Icons, not words (19 Oct 2026; her: "Instead of writing out square, just put the icon"): the pad's own buttons, or
        // the keycaps and the mouse; never in brackets (ControlHints, PadInput.Label).
        string apps = $"{PadInput.Label(PadButton.LeftShoulder)} / {PadInput.Label(PadButton.RightShoulder)}  Apps";
        string press = $"{PadInput.Label(PadButton.South)}  Press";
        string dpad = PadInput.Icon("dpad_updown", "D-pad");
        string keyApps = $"{ControlHints.Key("Q")} / {ControlHints.Key("E")}  Apps";
        string keyScroll = $"{ControlHints.Key("W")} / {ControlHints.Key("S")}  Scroll";
        string keyPress = $"{ControlHints.Key("Click")}  Press";
        if (Kind != Mode.Recap)
        {
            hintText.text = pad
                ? $"{PadInput.Label(PadButton.Start)}  Back        {apps}        {dpad}  Move, adjust        {press}"
                : $"{ControlHints.Key("Esc")}  Back        {keyApps}        {ControlHints.Key("1")}-{ControlHints.Key(Visible.Length.ToString())}  Jump        {keyScroll}        {keyPress}";
            return;
        }
        // 7 Nov 2026: on the recap's apps a pad's ○ goes home (HandleInput), and the hint says so ("Tonight": where it goes).
        string padHome = home ? "" : $"        {PadInput.Label(PadButton.East)}  {LabelOf(App.Tonight)}";
        hintText.text = pad
            ? $"{apps}        {PadInput.Icon("rs", "Right stick")}  Scroll        {dpad}  Move        {press}{padHome}"
            : $"{keyApps}        {ControlHints.Key("1")}-{ControlHints.Key("5")}  Jump        {keyScroll}        {keyPress}";
    }

    void Tap(App app)
    {
        FinishMotion();
        Sfx.Play2D("phone.tap");
        Buzz();   // a pad's press (LB/RB, A on a tab): a light rumble; nothing on the keys or the mouse
        quitArmed = resetArmed = false;
        Open(app);
    }

    void ScrollBy(float amount)
    {
        scroll.StopMovement();
        SetScroll(content.anchoredPosition.y + amount);
    }

    void SetScroll(float offset)
    {
        float range = Mathf.Max(0f, content.rect.height - viewport.rect.height);
        content.anchoredPosition = new Vector2(content.anchoredPosition.x, Mathf.Clamp(offset, 0f, range));
        scrollWritten = content.anchoredPosition.y;   // where the phone itself last put it (StepScroll: a drag since takes over)
    }

    // Scrolls just far enough to show the whole of target, with a little room around it: in a glide (the pad's ring moving to a
    // button out of sight, 23 Oct), or at once (a check's RevealKey). Measured from where a glide under way is going.
    void Reveal(RectTransform target, bool glide = true)
    {
        target.GetWorldCorners(corners);
        float top = -content.InverseTransformPoint(corners[1]).y, bottom = -content.InverseTransformPoint(corners[0]).y;
        float offset = scrollGliding ? scrollTo : content.anchoredPosition.y, window = viewport.rect.height;
        const float room = 14f;
        float to;
        if (top - room < offset) to = top - room;
        else if (bottom + room > offset + window) to = bottom + room - window;
        else return;
        if (glide) GlideScrollTo(to);
        else
        {
            scrollGliding = false;
            SetScroll(to);
        }
    }

    // A glide to a scroll offset (clamped to the app), from wherever the scroll is now: ScrollGlideSeconds, easing out.
    void GlideScrollTo(float offset)
    {
        float range = Mathf.Max(0f, content.rect.height - viewport.rect.height);
        offset = Mathf.Clamp(offset, 0f, range);
        scroll.StopMovement();
        scrollVelocity = 0f;
        if (Mathf.Abs(offset - ScrollOffset) < .5f)
        {
            scrollGliding = false;
            SetScroll(offset);
            return;
        }
        scrollFrom = ScrollOffset;
        scrollTo = offset;
        scrollSince = Now();
        scrollGliding = true;
        scrollWritten = ScrollOffset;
    }

    // One frame of the scroll's glide. A drag (or its fling) moves the app itself: then the glide gives way to it.
    void StepScroll(float now)
    {
        if (!scrollGliding) return;
        if (Mathf.Abs(content.anchoredPosition.y - scrollWritten) > .01f)
        {
            scrollGliding = false;
            return;
        }
        float t = (now - scrollSince) / ScrollGlideSeconds;
        if (t >= 1f) scrollGliding = false;
        SetScroll(t >= 1f ? scrollTo : Mathf.LerpUnclamped(scrollFrom, scrollTo, UiTween.Eased(UiTween.Ease.OutCubic, t)));
    }

    // The wheel or a trackpad over the apps (WheelGlide): as far as the scroll rect used to jump for it (WheelStep a notch, the
    // same reading of the notch), as a glide; notches in a row add up.
    void WheelScroll(Vector2 delta)
    {
        if (closing || content == null || Root == null || !Root.activeInHierarchy) return;
        float d = Mathf.Abs(delta.x) > Mathf.Abs(delta.y) ? delta.x : -delta.y;   // the scroll rect's own reading, vertical only
        if (Mathf.Abs(d) < 1e-4f) return;
        GlideScrollTo((scrollGliding ? scrollTo : ScrollOffset) + d * WheelStep);
    }

    // ------------------------------------------------------------------ the motion (23 Oct 2026; see the header and UiTween)

    // The motion's clock: unscaled time (the phone pauses the game) times MotionScale, moved on once a frame by whatever asks first,
    // so anything begun in a frame, wherever in it, starts from that frame's time. The frame after an app is built counts at most a
    // 60th of a second (the review's finding 2): building it (dozens of texts measured) makes the frame it's built in long, and on
    // his Mac, at 15-20 fps, the whole of that time would go on the motion, so the first frame anyone saw would show the rise or the
    // slide nearly over: a pop, not a rise. (The motion runs that much behind real time; the labs' grace allows a frame for it.)
    float Now()
    {
        if (motionFrame != Time.frameCount)
        {
            motionFrame = Time.frameCount;
            float dt = Time.unscaledDeltaTime;
            if (Time.frameCount == builtFrame + 1) dt = Mathf.Min(dt, 1f / 60f);
            motionNow += dt * Mathf.Max(0f, MotionScale);
        }
        return motionNow;
    }

    // A press during a motion: everything that moves is put where it was going, at once, and then the press acts (never a wait).
    // The pause phone dropping away is put away for good.
    void FinishMotion()
    {
        if (closing)
        {
            EndClose();
            return;
        }
        motions.Finish();
        FinishKnobs();
        if (scrollGliding)
        {
            scrollGliding = false;
            SetScroll(scrollTo);
        }
        scrollVelocity = 0f;
        ringGliding = false;   // the ring lands on its button this frame (PlaceFocusRing)
    }

    // RootWatch: Root has come on (RecapUI's recap at closing, OpenPause's pause phone) or gone off (Close up, the drop's end). On
    // in the very frame it was made (RecapUI's Start: a game resumed at closing, from a save or a lab's), it is simply there: it
    // never came out of a pocket, and the labs that photograph it as they open on a recap see it whole.
    void RootShown()
    {
        shownFrame = Time.frameCount;   // 7 Nov 2026: the press that brought it up (○ closing Arrange) acts on nothing here
        if (Time.frameCount == madeFrame) return;
        BeginRise();
    }

    void RootHidden()
    {
        closing = false;
        cascadeDue = false;   // rows arrive only on a phone that's up (BeginRise asks again when it next comes out)
        bounceArmed = false;  // 2 Nov 2026: the first evening's hop is the home's, while it's up
        starPopDue = false;
        shopHover = shopSaid = shopHeld = "";   // 29 Nov 2026: nothing is pointed at on a phone that's away
        motions.Finish();
        FinishKnobs();
        scrollGliding = false;
        scrollVelocity = 0f;
        ringOn = ringGliding = false;
        ringFor = null;
        if (phoneBody != null) phoneBody.anchoredPosition = new Vector2(phoneBody.anchoredPosition.x, PhoneY);
        if (rootGroup != null)
        {
            rootGroup.alpha = 1f;
            rootGroup.blocksRaycasts = rootGroup.interactable = true;
        }
        // A press's rumble plays out its 0.05 s (Close up's A is felt as the recap goes): Update stops it on time, phone up or not.
    }

    // Out of the pocket: the phone rises from below the screen's foot with a slight overshoot and settles, everything on it fading
    // in, and the first build's rows arrive. Taken out again while it was still dropping away, it rises from where it got to.
    void BeginRise()
    {
        if (phoneBody == null || rootGroup == null) return;
        float now = Now();
        bool fromDrop = closing;
        float y = fromDrop ? phoneBody.anchoredPosition.y : PhoneY - RiseDistance, alpha = fromDrop ? rootGroup.alpha : 0f;
        closing = false;
        motions.Finish();
        FinishKnobs();
        scrollGliding = false;
        scrollVelocity = 0f;
        ringOn = ringGliding = false;
        rootGroup.blocksRaycasts = rootGroup.interactable = true;   // a press during the rise acts (it finishes the rise first)
        motions.MoveY(phoneBody, y, PhoneY, now, RiseSeconds, UiTween.Ease.OutBack);
        motions.Alpha(rootGroup, alpha, 1f, now, RiseFade, UiTween.Ease.OutCubic);
        cascadeDue = true;
    }

    // The drop has ended: Root goes off (RootHidden puts everything back in place for the next time it comes out).
    void EndClose()
    {
        closing = false;
        if (Root != null && Root.activeSelf) Root.SetActive(false);
        else RootHidden();
    }

    // Where an app sits in the phone's order now (-1: not one of its apps, as Tonight isn't by day); a loop, not Array.IndexOf
    // on an enum. The slide's side comes from it (Tonight first, then the bar's apps in their order).
    int Order(App app)
    {
        App[] shown = Visible;
        for (int i = 0; i < shown.Length; i++) if (shown[i] == app) return i;
        return -1;
    }

    // 7 Nov 2026 (ONE BAR ON EVERY PAGE): the bar as the app changes, the tab bar's motion moved onto the tiles. The plate slides from
    // the old app's tile to the new one's (settling with a touch of overshoot), the two names' colours cross over, and the new
    // tile pops. From the home (no tile lit) the plate is simply there; the pop still plays. To the home, nothing is lit.
    void BarMoves(App was, App now, bool plateWas, float plateX, float t0)
    {
        PopTile(now, t0);
        if (dockPlate == null || !dockPlate.gameObject.activeInHierarchy || !plateWas) return;
        motions.MoveX(dockPlate, plateX, dockPlate.anchoredPosition.x, t0, PlateSeconds, UiTween.Ease.OutBack);
        TMP_Text off = dockNames[(int)was], on = dockNames[(int)now];
        if (off != null) motions.Colour(off, AccentText, Soft, t0, NameColourSeconds, UiTween.Ease.OutCubic);
        if (on != null) motions.Colour(on, Soft, AccentText, t0, NameColourSeconds, UiTween.Ease.OutCubic);
    }

    // A tile pops (1 to PopScale and back, about its middle): the app it opens has just come up (or come back to its top).
    void PopTile(App app, float t0)
    {
        RectTransform tile = dockTiles[(int)app];
        if (tile == null || !tile.gameObject.activeInHierarchy) return;
        motions.Scale(tile, 1f, PopScale, t0, PopSeconds, UiTween.Ease.Pop);
    }

    // Rows arriving: an app just opened (or the phone just out) has its rows rise into place one after another. A row is what
    // sits side by side in the app (a card and its shadow, a heading's icon and its words): the app's own pieces, in the order they
    // were built, top to bottom. Each rises RowRise units and fades in over RowSeconds, RowStagger after the row above, the last
    // starting by RowLastStart, so all of it is over within a quarter of a second however much the app holds. Only the rows in
    // the window move; the rest are out of sight and stay put. A piece fades with a canvas group of its own, which never stops a
    // press (a press finishes it all first anyway).
    void RowsArrive()
    {
        float windowTop = ScrollOffset, windowBottom = windowTop + viewport.rect.height, now = Now();
        int count = content.childCount, rows = 0;
        // Twice over the pieces: first to count the rows in the window (the beat between them shrinks if there are many), then to
        // set each one going.
        for (int pass = 0; pass < 2; pass++)
        {
            float stagger = rows > 1 ? Mathf.Min(RowStagger, RowLastStart / (rows - 1)) : 0f;
            int row = -1;
            float bottom = float.NegativeInfinity;
            for (int i = 0; i < count; i++)
            {
                var piece = content.GetChild(i) as RectTransform;
                if (piece == null || !piece.gameObject.activeSelf) continue;   // the last build's, on its way out
                float top = TopOf(piece), height = piece.rect.height;
                if (top >= windowBottom) break;                                 // below the window, and so is the rest
                if (top + height <= windowTop) continue;                        // above it (scrolled past)
                if (top >= bottom - 1f) row++;
                bottom = Mathf.Max(bottom, top + height);
                if (pass == 0) continue;
                float start = now + row * stagger, y = piece.anchoredPosition.y;
                motions.MoveY(piece, y - RowRise, y, start, RowSeconds, UiTween.Ease.OutCubic);
                if (!piece.TryGetComponent(out CanvasGroup group)) group = piece.gameObject.AddComponent<CanvasGroup>();
                motions.Alpha(group, 0f, 1f, start, RowSeconds, UiTween.Ease.OutQuad);
            }
            if (pass == 0) rows = row + 1;
            if (rows == 0) return;
        }
    }

    // How far down the app a piece's top is (its pivot may be its middle, once pressed).
    static float TopOf(RectTransform piece) => -piece.anchoredPosition.y - (1f - piece.pivot.y) * piece.rect.height;

    // Every button on the phone, pressed (the first of its listeners): what was moving finishes at once, then the button squishes and
    // springs back with the tap (Close up has its own sounds: RecapUI's and PausePhone's) and, on a pad, a light rumble. What the
    // button does comes next; if that builds the app again, the squish carries on on its new self (SquishAgain).
    void Pressed(Button button)
    {
        FinishMotion();
        float now = Now();
        pressKey = buttonKeys.TryGetValue(button, out string key) ? key : null;
        pressAt = now;
        Squish((RectTransform)button.transform, now);
        if (button != CloseButton) Sfx.Play2D("phone.tap");
        Buzz();
    }

    // The squish: down to 0.94 and back up past 1.03, about the button's middle (UiTween.Ease.Squish). A card that is a button (a
    // person, the notebook line) takes its shadow with it (FinishCard puts the shadow just before it), so no grey edge shows.
    void Squish(RectTransform box, float start)
    {
        if (box == null) return;
        CentrePivot(box);
        motions.Scale(box, 1f, UiTween.SquishLow, start, SquishSeconds, UiTween.Ease.Squish);
        int at = box.parent == content ? box.GetSiblingIndex() : 0;
        if (at <= 0) return;
        var shadow = content.GetChild(at - 1) as RectTransform;
        if (shadow == null || shadow.name != "Shadow") return;
        CentrePivot(shadow);
        motions.Scale(shadow, 1f, UiTween.SquishLow, start, SquishSeconds, UiTween.Ease.Squish);
    }

    // The app built again just after a press (a switch flipped, a person opened, a purchase): the same key's new button carries on
    // its squish from where it was. (Not on a row that's arriving: the press finished that, and a new app's keys aren't the old's.)
    void SquishAgain()
    {
        if (pressKey == null || Now() - pressAt >= SquishSeconds) return;
        Button again = ContentButton(pressKey);
        if (again == null) return;
        var box = (RectTransform)again.transform;
        if (motions.Has(box, UiTween.Kind.Scale) || motions.Has(box, UiTween.Kind.MoveY)) return;
        Squish(box, pressAt);
    }

    // A click on a button that can't be pressed now (Nudge), or since 29 Nov 2026 a click or a pad's A on a price out of reach
    // (Pressable's outOfReach): a tiny shake, side to side, and no sound (nothing in the bank says "no" softly yet). Whatever was
    // moving finishes first, as for any press.
    void Refuse(RectTransform box)
    {
        if (closing || box == null) return;
        FinishMotion();
        float x = box.anchoredPosition.x;
        motions.MoveX(box, x, x + ShakeWidth, Now(), ShakeSeconds, UiTween.Ease.Shake);
    }

    // A pad's press: the bench's lightest pulse, BuzzSeconds long, only with Settings' Vibration on and the pad in hand (the keys
    // and the mouse feel nothing). Stopped by StopBuzz on real time, not the motion's clock (a lab's slow motion doesn't stretch it).
    void Buzz()
    {
        if (!PadInput.UsingPad || !GameSettings.Vibration || !Application.isFocused) return;
        PadInput.Rumble(BuzzLow, BuzzHigh);
        buzzUntil = Time.unscaledTime + BuzzSeconds;
    }

    // The rumble off: once its time is up (every frame), or at once (the phone gone).
    void StopBuzz(bool atOnce)
    {
        if (buzzUntil < 0f || (!atOnce && Time.unscaledTime < buzzUntil)) return;
        buzzUntil = -1f;
        PadInput.StopRumble();
    }

    // A slider's value has changed: after a D-pad step or a click along it, its knob glides there from where it's drawn; while the
    // mouse drags it (KnobDrag), it is simply there.
    void KnobFollows(Slider slider)
    {
        for (int i = 0; i < knobs.Count; i++)
        {
            Knob k = knobs[i];
            if (k.slider != slider) continue;
            if (k.drag != null && k.drag.dragging)
            {
                // Dragged by the mouse: the knob stays under the pointer (the slider has put it at its value; a glide would trail
                // the hand by a tenth of a second).
                k.shown = k.to = slider.normalizedValue;
                k.gliding = false;
                if (k.handle != null && k.fill != null) DrawKnob(in k);
            }
            else
            {
                k.from = k.shown;
                k.to = slider.normalizedValue;
                k.since = Now();
                k.gliding = true;
            }
            knobs[i] = k;
            return;
        }
    }

    // One frame of the sliders' knobs: each drawn where its glide has got to (the slider put it at its value; this goes over that,
    // the handle and the fill together, until the glide ends at the value itself).
    void StepKnobs(float now)
    {
        for (int i = 0; i < knobs.Count; i++)
        {
            Knob k = knobs[i];
            if (!k.gliding) continue;
            if (k.slider == null || k.handle == null || k.fill == null) { k.gliding = false; knobs[i] = k; continue; }
            float t = (now - k.since) / SliderSeconds;
            if (t >= 1f) k.gliding = false;
            k.shown = t >= 1f ? k.to : Mathf.LerpUnclamped(k.from, k.to, UiTween.Eased(UiTween.Ease.OutCubic, t));
            DrawKnob(in k);
            knobs[i] = k;
        }
    }

    void FinishKnobs()
    {
        for (int i = 0; i < knobs.Count; i++)
        {
            Knob k = knobs[i];
            if (!k.gliding) continue;
            k.gliding = false;
            k.shown = k.to;
            if (k.slider != null && k.handle != null && k.fill != null) DrawKnob(in k);
            knobs[i] = k;
        }
    }

    bool KnobsGliding
    {
        get
        {
            for (int i = 0; i < knobs.Count; i++) if (knobs[i].gliding) return true;
            return false;
        }
    }

    // The knob and the fill at a share of the way along (as Unity's slider places them: the knob's anchors at the share, the fill's
    // right edge there).
    static void DrawKnob(in Knob k)
    {
        k.handle.anchorMin = new Vector2(k.shown, 0f);
        k.handle.anchorMax = new Vector2(k.shown, 1f);
        k.fill.anchorMax = new Vector2(k.shown, 1f);
    }

    // The phone's own little helpers, made in code with it (nothing in the scene changes). Unity calls them; they hand over.

    // On the screen (Root): RecapUI switches the recap's phone on and off itself (its panel is Root), so the phone hears it here.
    sealed class RootWatch : MonoBehaviour
    {
        internal RecapPhone phone;
        void OnEnable() { if (phone != null) phone.RootShown(); }
        void OnDisable() { if (phone != null) phone.RootHidden(); }
    }

    // On the apps' window: the wheel (or two fingers on a trackpad) scrolls in a glide. The scroll rect still has the drag.
    sealed class WheelGlide : MonoBehaviour, IScrollHandler
    {
        internal RecapPhone phone;
        public void OnScroll(PointerEventData data) { if (phone != null) phone.WheelScroll(data.scrollDelta); }
    }

    // On a button that can't be pressed now (a price out of reach): Unity sends it no press, but this hears the click.
    sealed class Nudge : MonoBehaviour, IPointerClickHandler
    {
        internal RecapPhone phone;
        public void OnPointerClick(PointerEventData data)
        {
            if (phone == null || data.button != PointerEventData.InputButton.Left) return;
            if (TryGetComponent(out Button button) && !button.IsInteractable()) phone.Refuse((RectTransform)transform);
        }
    }

    // On a Shop tile that has a line to say (29 Nov 2026: an upgrade): the pointer is over it, anywhere on the tile (Unity tells a
    // tile when the pointer comes onto its price too, and not that it left while it is still over one of them). No exit comes for
    // a tile built again under the pointer (a buy), so the line stays where it was.
    sealed class TileHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        internal RecapPhone phone;
        internal string key = "";
        public void OnPointerEnter(PointerEventData data)
        {
            if (phone == null) return;
            // Just after a buy the page is built again, and Unity tells whichever new tile lies under a pointer that hasn't moved.
            // The header holds the bought upgrade's line until the pointer really moves (the lab's run of 29 Nov on his Mac: the
            // check's own pointer bought Bulk Restock while the Mac's mouse rested on Shelf Space, and the header changed to it).
            if (phone.shopHeld.Length > 0 && key != phone.shopHeld && !data.IsPointerMoving()) return;
            phone.shopHeld = "";
            phone.shopHover = key;
        }

        public void OnPointerExit(PointerEventData data)
        {
            if (phone == null || phone.shopHover != key) return;
            phone.shopHover = phone.shopHeld = "";
        }
    }

    // On a slider: the mouse dragging it (Unity sends the slider's drag to everything on it that listens), so its knob stays under
    // the pointer while it's dragged, and glides only after a D-pad step or a click along it (KnobFollows).
    sealed class KnobDrag : MonoBehaviour, IBeginDragHandler, IEndDragHandler
    {
        internal bool dragging;
        public void OnBeginDrag(PointerEventData data) => dragging = true;
        public void OnEndDrag(PointerEventData data) => dragging = false;
        void OnDisable() => dragging = false;   // put away or built again mid-drag: no end comes
    }

    // ------------------------------------------------------------------ building the current app

    ReputationLedger Ledger => preview ?? (SaveManager.Instance != null ? SaveManager.Instance.Reputation : null);
    // The notebook Notes reads: a made-up one while a check shows it (PreviewNotes, 2 Nov 2026), else the save's.
    Notebook Book => notesPreview ?? (SaveManager.Instance != null ? SaveManager.Instance.Notebook : null);
    static int Today => DayClock.Instance != null ? DayClock.Instance.Day : 0;

    void Rebuild()
    {
        dirty = false;
        Builds++;
        builtFrame = Time.frameCount;   // this frame is long: the motion's clock won't count it all (Now)
        // A pad player keeps their place across a rebuild (after buying, say): the same button, as far down.
        string keep = SelectedKey();
        bool top = scrollToTop;
        float offset = top ? 0f : content.anchoredPosition.y;
        scrollToTop = false;
        scroll.StopMovement();
        if (top)
        {
            scrollGliding = false;        // a new app starts still, at its top (a glide under way carries on through a rebuild)
            scrollVelocity = 0f;
        }
        knobs.Clear();                    // the sliders are new (SliderRow adds them again)

        contentButtons.Clear();
        buttonKeys.Clear();
        navOrder.Clear();
        navRows.Clear();
        sliderKeys.Clear();
        navRow = 0;
        sameRow = false;
        tonightSplit = tonightGuests = null;   // Tonight makes them again; another app has none
        shopLine = headerName = null;          // 29 Nov 2026: the Shop makes its line again; another app has none
        barFill = newStar = null;   // 2 Nov 2026: the star bar's, made again with Tonight or Franchise
        starPopDue = false;
        bounceTiles.Clear();
        for (int i = 0; i < dockBadges.Length; i++) dockBadges[i] = "";
        Array.Clear(dockTiles, 0, dockTiles.Length);
        Array.Clear(dockNames, 0, dockNames.Length);
        dockPlate = null;
        ClearChildren(content);
        ClearChildren(dock);       // the bar's tiles are the app's (7 Nov 2026: every page's), built with it
        ClearChildren(backArea);   // ...and so is the way home

        // The status bar's time: the night's own while the night runs (the pause phone at night).
        NightWalk night = NightWalk.Instance != null && NightWalk.Instance.Active ? NightWalk.Instance : null;
        clockText.text = night != null ? ShopUI.FormatHour(night.ClockHour)
            : DayClock.Instance != null ? ShopUI.FormatHour(DayClock.Instance.CurrentHour) : "";
        UpdateBadges();

        // 7 Nov 2026: the recap's apps have "‹ Tonight" where the time is: built first, so it is the pad's first row (up from the
        // app's first button); the bar is built last, the pad's last row (over Close up), on every page.
        BuildBackLink();
        float y = 8f;
        switch (Current)
        {
            case App.Reviews: y = Kind == Mode.Recap ? BuildReviews(y) : BuildToday(y); break;
            case App.Franchise: y = BuildFranchise(y); break;
            case App.Shop: y = BuildShop(y); break;
            case App.Notes: y = BuildNotes(y); break;
            case App.Settings: y = BuildSettings(y); break;
            default: y = BuildTonight(y); break;
        }
        BuildDock();
        content.sizeDelta = new Vector2(DisplayWidth, y + 8f);
        SetScroll(offset);
        WireNavigation();

        EventSystem events = EventSystem.current;
        if (keep != null && PadInput.UsingPad && events != null)
        {
            Selectable again = ContentButton(keep);
            if (again == null) again = ContentSlider(keep);
            if (again != null && again.interactable) events.SetSelectedGameObject(again.gameObject);
        }
        lastRevealed = null;

        // The motion (23 Oct): an app just opened, or the phone just out, has its rows arrive (a second build in the same frame
        // too); a press's squish carries on, on the same button in the app built again.
        if (cascadeDue || cascadeFrame == Time.frameCount)
        {
            cascadeDue = false;
            cascadeFrame = Time.frameCount;
            RowsArrive();
        }
        SquishAgain();
    }

    // The last build's pieces go (switched off at once, so nothing reads them, and destroyed at the frame's end); a second rebuild
    // in the same frame passes over the ones already going.
    static void ClearChildren(RectTransform parent)
    {
        if (parent == null) return;
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            GameObject old = parent.GetChild(i).gameObject;
            if (!old.activeSelf) continue;
            old.SetActive(false);
            Destroy(old);
        }
    }

    string SelectedKey()
    {
        EventSystem events = EventSystem.current;
        GameObject selected = events != null ? events.currentSelectedGameObject : null;
        if (selected == null) return null;
        foreach (KeyValuePair<Button, string> pair in buttonKeys)
            if (pair.Key != null && pair.Key.gameObject == selected) return pair.Value;
        foreach (KeyValuePair<Slider, string> pair in sliderKeys)
            if (pair.Key != null && pair.Key.gameObject == selected) return pair.Value;
        return null;
    }

    // A pressable thing joins the D-pad's routes: on a row of its own, or on the row before it (sameRow: pills side by side).
    void AddNav(Selectable selectable)
    {
        navOrder.Add(selectable);
        navRows.Add(sameRow && navRows.Count > 0 ? navRows[navRows.Count - 1] : ++navRow);
    }

    // The D-pad's routes: down the app's rows of pressable things (the ones that can be pressed; 29 Nov 2026: a Shop price out of
    // reach among them, so the Shop's grid keeps its columns: PricePill), the bar's tiles the last row,
    // then the bottom button; up the same way back; along a row left and right. A slider is a row of its own with no
    // neighbours either side, so left and right move it (Unity's slider does that when nothing is there). Built after
    // every rebuild, since the app's buttons are new each time. 7 Nov 2026 (ONE BAR ON EVERY PAGE): one route on every page of
    // both phones: up from Close up is the bar, on the open app's tile (on the home, its first: Reviews, as it was), and down
    // from Close up is nothing (the tab bar under it went); "‹ Tonight", built first, is the row over the app's first.
    void WireNavigation()
    {
        var rows = new List<List<Selectable>>();
        int lastRow = int.MinValue;
        for (int i = 0; i < navOrder.Count; i++)
        {
            Selectable s = navOrder[i];
            if (s == null || !s.interactable) continue;
            if (navRows[i] != lastRow) { rows.Add(new List<Selectable>()); lastRow = navRows[i]; }
            rows[rows.Count - 1].Add(s);
        }
        for (int r = 0; r < rows.Count; r++)
        {
            List<Selectable> row = rows[r];
            for (int c = 0; c < row.Count; c++)
                row[c].navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnUp = r > 0 ? rows[r - 1][Mathf.Min(c, rows[r - 1].Count - 1)] : null,
                    selectOnDown = r < rows.Count - 1 ? rows[r + 1][Mathf.Min(c, rows[r + 1].Count - 1)] : CloseButton,
                    selectOnLeft = c > 0 ? row[c - 1] : null,
                    selectOnRight = c < row.Count - 1 ? row[c + 1] : null
                };
        }
        // Up from Close up: the bar (the last row), on the open app's tile, else its first.
        Selectable up = null;
        if (rows.Count > 0)
        {
            List<Selectable> bar = rows[rows.Count - 1];
            Button open = DockTile(Current);
            up = open != null && bar.Contains(open) ? open : bar[0];
        }
        CloseButton.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = up, selectOnDown = null };
    }

    // (UpdateTabs went on 7 Nov 2026 with the tab bar: the bar's tiles are drawn lit or not as they are built, BuildDock, and an
    // app switch's motion runs over them, BarMoves.)

    void UpdateBadges()
    {
        ReputationLedger rep = Ledger;
        ShopInventory stock = ShopInventory.Instance;
        Notebook book = Book;
        // 2 Nov 2026 (his D6): "a star on Franchise the day a star lands, '!' on Shop when stock is low", a number on Notes.
        FranchiseStar = rep != null && rep.EarnedStarToday;
        ShopAlert = stock != null && (stock.CupsLow || stock.BeansLow);
        NotesNew = NewLines(book, Today);
        // 24 Oct 2026 (Furniture): on Day 1's evening a "!" says a first table waits to be placed. It was the Shop's; since 2 Nov
        // 2026 it is the home's Café tile's (Arrange is one press from the home), so the Shop's "!" means the stock alone.
        FirstTableBadge = Kind == Mode.Recap && FirstTableWaiting();
        // 29 Nov 2026 (the phone says it; the reviewer's item 4: "After Day 1's evening, nothing points at the Café app"): from
        // Day 2 the same "!" on any evening the café can grow. Day 1 keeps its own rule above (the free first table).
        CafeGrowBadge = Kind == Mode.Recap && CafeCanGrow();
    }

    // A badge that is a star, not a word (BadgeMark's for it).
    const string StarBadge = "star";

    // What an app's badge says, from the truth UpdateBadges keeps (7 Nov 2026: one place, the bar's tiles and BadgeShowing reading it
    // alike): Franchise's star the day a star lands, the Shop's "!" while cups or beans are low (the recap's; the pause phone sells
    // nothing), Notes' count, the Café's "!" for Day 1's first table and, since 29 Nov 2026, on any later evening the café can
    // grow (CafeGrowBadge); "" for none.
    string BadgeMark(App app)
    {
        switch (app)
        {
            case App.Franchise: return FranchiseStar ? StarBadge : "";
            case App.Shop: return ShopAlert ? "!" : "";
            case App.Notes: return NotesNew > 0 ? NotesText(NotesNew) : "";
            case App.Cafe: return FirstTableBadge || CafeGrowBadge ? "!" : "";
            default: return "";
        }
    }

    static string NotesText(int count) => count > 9 ? "9+" : count.ToString();

    /// <summary>2 Nov 2026: Notes' number, how many lines are new today as Notes shows them (a fact said twice today is one line,
    /// as the rows' "N new" count it: FreshLines), so the badge and the rows agree.</summary>
    public static int NewLines(Notebook book, int day)
    {
        if (book == null) return 0;
        int n = 0;
        foreach (NotebookPerson person in NotebookRecap.People(book)) n += FreshLines(person, book, day);
        return n;
    }

    // ------------------------------------------------------------------ Tonight (the closing screen)

    // THE HOME SCREEN (2 Nov 2026; the header): the day's money on the dark card, the star bar with the second café at its end,
    // the three review lines worth reading, then the dock's five tiles with their badges (the phone's own, over Close up). No
    // notebook line, no low-stock line and no More: Notes' number and the Shop's "!" say those. Everything but the review lines
    // is counted against the budget, the dock's names too.
    float BuildTonight(float y)
    {
        TonightWords = 0;
        TonightLines = 0;
        DayClock clock = DayClock.Instance;
        ReputationLedger rep = Ledger;
        y = TonightCard(y, clock, rep);
        // 10 Nov 2026 (the spine): a cart has no stars; where the star bar is, its quest (the deposit's bar, the steps ticked).
        if (Spine.OnCart)
        {
            QuestCardsShown = 0;
            return QuestCard(y, Quests.Main);
        }
        y = StarCard(y, rep);
        y = AlbumCard(y);   // 29 Nov 2026: the café then and now, between the stars and the reviews
        List<ReviewCard> three = ReputationLedger.PickCards(CardsOf(rep));
        foreach (ReviewCard card in three)
        {
            y = ReviewLine(y, card);
            TonightLines++;
        }
        // (The dock is built after this by Rebuild, on every page since 7 Nov 2026: the pad's way up from Close up is the dock, then
        // the star bar.)
        return y;
    }

    // The day on a dark card: what it earned (counting up), what it was made of, the thrift find and tomorrow, the reviews and
    // what they did; and a failed save in red. (Its small stars, top right, are the star bar's now: StarCard.)
    float TonightCard(float y, DayClock clock, ReputationLedger rep)
    {
        RectTransform card = Box("Tonight", content, Pad, y, ContentWidth, 10f);
        Paint(card, Ink, 18f);
        TMP_Text kicker = Counted(Words(card, clock != null ? Kicker(clock.Day) : "Closed", CardPadX, 14f, ContentWidth - 2f * CardPadX, TypeLabel, DarkFaint,
            style: FontStyles.Bold, rich: false));   // 7 Nov 2026: title case, so no capitals' letter spacing
        float top = Bottom(kicker.rectTransform) + 6f;

        // The takings, large, counting up into their own space from the left (24 Oct 2026: the thrift find's sale counted in).
        int finds = FindsTonight(clock);
        TMP_Text money = Words(card, "$" + (clock != null ? clock.Earned + finds : 0), 0f, 0f, 0f, 40f, DarkText, wrap: false,
            style: FontStyles.Bold, rich: false);
        Vector2 moneySize = money.rectTransform.sizeDelta;
        money.horizontalAlignment = HorizontalAlignmentOptions.Left;
        todayMoney = money;
        todayEarned = clock != null ? clock.Earned + finds : 0;
        StartCount();
        if (countSince >= 0f) money.text = "$" + todayShown;
        Place(money.rectTransform, CardPadX, top, Mathf.Max(moneySize.x, 150f), moneySize.y);
        TonightWords += 1;
        float earnedTop = Bottom(money.rectTransform) - 2f;
        TMP_Text earned = Counted(Words(card, "earned today", CardPadX, earnedTop, 260f, TypeBody, DarkFaint, rich: false));

        // What Ace's own work earned apart from the café's guests (12 Oct, his pick of the findings' §10.7: "$X from your work
        // · $Y from café guests" on Tonight too; the first hour's Day 1 read "$65 earned today" with nobody served, all of it
        // the guests'). Under "earned today", small, in the card's quiet colour: the same line, size and colour as on the
        // Reviews and Today cards. Nothing on an evening the guests paid nothing. Out of sight while the takings count up, it
        // lands with them (LandSplit). Its words count against the budget (8, always: two figures, six words).
        float cy = Bottom(earned.rectTransform);
        TonightSplit = clock != null ? TakingsSplit(clock.Earned, clock.PatronIncome, finds) : "";
        TonightSplitWords = 0;
        if (TonightSplit.Length > 0)
        {
            int before = TonightWords;
            TMP_Text split = Counted(Words(card, TonightSplit, CardPadX, cy + 6f, ContentWidth - 2f * CardPadX, TypeBody, DarkFaint, rich: false));
            TonightSplitWords = TonightWords - before;
            split.name = "Takings split";
            split.alpha = countSince >= 0f ? 0f : 1f;
            tonightSplit = split;
            cy = Bottom(split.rectTransform);
        }

        // 29 Nov 2026 (the phone says it; the reviewer's item 4: "the seats he buys never show what they earn"): the count that
        // explains the guests' money, "7 guests · 10 seats" (GuestsLine), on "earned today"'s row at the card's right: right over
        // the split's "$10 from café guests", in the same quiet colour, and it takes no height (Tonight stays one screen). Only
        // on an evening the guests paid (the split says their money then), landing with it (LandSplit). Its words count against
        // the budget like every other word here.
        TonightGuests = "";
        TonightGuestsWords = 0;
        int guests = clock != null && clock.PatronIncome > 0 && !Spine.OnCart ? GuestsToday(clock) : -1;
        if (guests > 0)
        {
            TonightGuests = GuestsLine(guests, SeatsOpen());
            int before = TonightWords;
            TMP_Text sat = Counted(Words(card, TonightGuests, 0f, 0f, 0f, TypeBody, DarkFaint, wrap: false, rich: false));
            TonightGuestsWords = TonightWords - before;
            sat.name = GuestsName;
            Vector2 satSize = sat.rectTransform.sizeDelta;
            Place(sat.rectTransform, ContentWidth - CardPadX - satSize.x, earnedTop, satSize.x, satSize.y);
            sat.alpha = countSince >= 0f ? 0f : 1f;
            tonightGuests = sat;
        }

        // 24 Oct 2026 (Days): the thrift find that sold tonight, and what tomorrow brings (the next day's previewLine).
        cy = ThriftLines(card, clock, cy);

        // The reviews, and what they did to the reputation. (10 Nov 2026, the spine: not on the cart; nobody reviews a cart.)
        if (!Spine.OnCart)
        {
            cy += 12f;
            Paint(Box("Rule", card, CardPadX, cy, ContentWidth - 2f * CardPadX, 1f), DarkLine, 0f);
            cy += 10f;
            int n = rep != null ? rep.ReviewCount : 0;
            string reviews = n == 0 ? "No reviews today." : $"{n} review{(n == 1 ? "" : "s")} today  ·  {ReputationRecap.Signed(rep.TodayChange)} reputation";
            cy = Bottom(Counted(Words(card, reviews, CardPadX, cy, ContentWidth - 2f * CardPadX, TypeBody, DarkText, rich: false)).rectTransform);
        }

        string error = SaveManager.Instance != null ? SaveManager.Instance.LastSaveError : "";
        if (!string.IsNullOrEmpty(error))
            cy = Bottom(Words(card, "<b>Save failed:</b> <noparse>" + error + "</noparse>", CardPadX, cy + 9f, ContentWidth - 2f * CardPadX, TypeBody, SaveFailed).rectTransform);
        card.sizeDelta = new Vector2(ContentWidth, cy + 14f);
        return y + card.sizeDelta.y + CardGap;
    }

    // One review worth reading: the avatar, the name and its verdict on one row, the line under them.
    float ReviewLine(float y, ReviewCard review)
    {
        RectTransform card = CardBox("Review line", y);
        Face(card, CardPadX, 12f, 32f, review.name);   // 1 Nov 2026 (N104): her picture, as on her row in Notes
        float x = CardPadX + 44f, width = ContentWidth - x - CardPadX;
        TMP_Text name = Words(card, review.name, x, 10f, 0f, TypeBody, Ink, wrap: false, style: FontStyles.Bold, rich: false);
        float nameWidth = name.rectTransform.sizeDelta.x;
        if (nameWidth > width - VerdictRoom - 10f)
        {
            Object.Destroy(name.gameObject);
            name = Words(card, review.name, x, 10f, width - VerdictRoom - 10f, TypeBody, Ink, style: FontStyles.Bold, rich: false);
            nameWidth = name.rectTransform.sizeDelta.x;
        }
        Verdict(card, review.review, x + nameWidth + 8f, 10f + name.rectTransform.sizeDelta.y / 2f, TypeLabel);
        TMP_Text line = Words(card, review.line, x, Bottom(name.rectTransform) + 2f, width, TypeBody, Soft, rich: false);
        return FinishCard(card, Mathf.Max(12f + 32f, Bottom(line.rectTransform)) + 11f, y);
    }

    // The evening's first build of the takings starts their count, once an evening (countDue). A day that earned nothing has
    // nothing to count (2 Nov 2026): "counting" never shows the day's own total (CountUp).
    void StartCount()
    {
        if (!countDue) return;
        countDue = false;
        countSince = todayEarned > 0 ? Time.unscaledTime + .25f : -1f;
        todayShown = 0;
    }

    // ------------------------------------------------------------------ the star bar (2 Nov 2026; his D6 and D11)

    /// <summary>The goal's line under HQ's road (his D11, the words he took on 2 Nov; 16 Nov 2026: "across town" went, as the
    /// second Ace's is the road's next stop, Seattle).</summary>
    public const string FranchiseLine = "Five stars, and HQ backs a second Ace's.";
    /// <summary>At five stars, when the next stop lights up. PLACEHOLDER COPY (his sister's to write).</summary>
    public const string FranchiseDoneLine = "Five stars! " + Spine.NextCityName + " is next.";

    /// <summary>16 Nov 2026: HQ's road, left to right (storyboard 1's map piece): the city Ace's is in, the next, two still to come,
    /// and HQ at the end. The labs find each stop by its name (RoadStopName).</summary>
    public static readonly string[] RoadStops = { HudCity.SanFrancisco, Spine.NextCityName, "?", "?", "HQ" };

    /// <summary>A stop's name on HQ's road, as the labs look for it: "Stop 1: San Francisco (here)", "Stop 2: Seattle (to come)" (or
    /// "(open)" at five stars), "Stop 3: ?", "Stop 5: HQ".</summary>
    public static string RoadStopName(int index, bool fiveStars) =>
        $"Stop {index + 1}: {RoadStops[index]}" + (index == 0 ? " (here)" : index == 1 ? (fiveStars ? " (open)" : " (to come)") : "");

    /// <summary>
    /// How much of the star bar is filled for <paramref name="stars"/> stars and <paramref name="reputation"/>: five even
    /// segments, one a star, each filling from its star's reputation to the next one's (ReputationRules.StarThresholds, read
    /// here, never copied: the ladder is K's to tune). Two stars and 31 of the third's 80 is (2 + 1/50) / 5. Even segments,
    /// not a scale of reputation, so the first stars aren't squeezed into the bar's first tenth.
    /// </summary>
    public static float StarShare(int stars, int reputation)
    {
        stars = Mathf.Clamp(stars, 0, ReputationRules.MaxStars);
        if (stars >= ReputationRules.MaxStars) return 1f;
        int from = ReputationRules.CurrentThreshold(stars), to = ReputationRules.NextThreshold(stars);
        float part = to > from ? Mathf.Clamp01((reputation - from) / (float)(to - from)) : 0f;
        return (stars + part) / ReputationRules.MaxStars;
    }

    /// <summary>The star bar's line: "31 / 80 reputation" (the reputation, and the next star's; N053a: "22 to go" read as days, so
    /// the unit is said), "All five stars" at five.</summary>
    public static string StarLine(int stars, int reputation)
    {
        stars = Mathf.Clamp(stars, 0, ReputationRules.MaxStars);
        if (stars >= ReputationRules.MaxStars) return "All five stars";
        return $"{Mathf.Max(0, reputation)} / {ReputationRules.NextThreshold(stars)} reputation";
    }

    // Tonight's star bar on a card of its own (N047: "It needs to say one, two, three, how many stars?"): the five stars along one
    // bar, the second café's chip at its end (the goal, the picture Day 1's card and the star toasts wear), "31 / 80 reputation"
    // under it and "New star!" on the day one lands. The bar fills with today's reputation as the money counts, and the new star
    // pops as it lands. The whole card opens Franchise (the goal, explained).
    float StarCard(float y, ReputationLedger rep)
    {
        RectTransform card = CardBox("Stars", y);
        int stars = rep != null ? Mathf.Clamp(rep.StarsEarned, 0, ReputationRules.MaxStars) : 0;
        int reputation = rep != null ? Mathf.Max(0, rep.Reputation) : 0;
        // 29 Nov 2026: 10 from the top, 4 over the line and 8 under the card's last row (they were 12, 6 and 12), so the promise's
        // line under them makes the card 22 taller, not 32 (an evening with no picture to show still fits one screen).
        const float chip = 46f, starSize = 30f, top = 10f;
        float right = ContentWidth - CardPadX - chip - 10f - starSize / 2f;   // the fifth star's middle, the chip after it
        // Where the bar began this morning (today's change undone), so its fill can grow as the money counts.
        int morningStars = rep != null ? Mathf.Clamp(rep.StarsBefore, 0, stars) : stars;
        int morning = rep != null ? Mathf.Max(0, rep.Reputation - rep.TodayChange) : reputation;
        StarBar(card, CardPadX + 4f, right, top + chip / 2f, starSize, stars, reputation, true, morningStars, morning,
            rep != null && rep.EarnedStarToday);
        SecondCafeChip(card, ContentWidth - CardPadX - chip, top, chip);
        float row = top + chip + 4f;
        StarBarLine = StarLine(stars, reputation);
        TMP_Text line = Counted(Words(card, StarBarLine, CardPadX, row, 0f, TypeBody, Soft, wrap: false, rich: false));
        float bottom = Bottom(line.rectTransform);
        if (rep != null && rep.EarnedStarToday)
        {
            RectTransform pill = Tag(card, "New star!", 0f, row + line.rectTransform.sizeDelta.y / 2f, GoldSoft, GoldInk, TypeLabel);
            Place(pill, ContentWidth - CardPadX - pill.sizeDelta.x, row + line.rectTransform.sizeDelta.y / 2f - pill.sizeDelta.y / 2f,
                pill.sizeDelta.x, pill.sizeDelta.y);
            TonightWords += 2;
            bottom = Mathf.Max(bottom, Bottom(pill));
        }
        // 29 Nov 2026 (THE EVENING'S PROMISE): what the star leads to, one soft line with HQ's mark (StarPromise).
        StarPromiseLine = StarPromise(stars, rep != null && rep.EarnedStarToday);
        if (StarPromiseLine.Length > 0)
        {
            const float markHeight = 26f;
            float middle = bottom + 4f + markHeight / 2f;
            RectTransform mark = HqMark(card, CardPadX, middle, false, markHeight);
            TMP_Text promise = Counted(Words(card, StarPromiseLine, 0f, 0f, 0f, TypeLabel, Soft, wrap: false, rich: false));
            promise.name = PromiseName;
            Vector2 said = promise.rectTransform.sizeDelta;
            Place(promise.rectTransform, CardPadX + mark.sizeDelta.x + 8f, middle - said.y / 2f, said.x, said.y);
            bottom = Mathf.Max(Bottom(mark), Bottom(promise.rectTransform));
        }
        Pressable(card, card.GetComponent<Image>(), "stars", () => Open(App.Franchise), dark: false);
        return FinishCard(card, bottom + 8f, y);
    }

    // ------------------------------------------------------------------ what a star brings (29 Nov 2026; StarPrizes)

    // THE RULE (the lead's, 29 Nov 2026; StarPrizes' header): money grows the room, which is his; stars grow the shop front, which
    // is HQ's. Each star puts a brass star over the door and HQ sends something for the front, the morning AFTER the star is
    // counted. The phone says it beforehand (every rung of HQ's ladder on Quests: PrizeLine), promises it on the evening the star
    // lands and names the next one on any other (Tonight's stars card: StarPromise). The words are StarPrizes' alone, never
    // written again here; HQ's mark is the giver and the picture.

    /// <summary>29 Nov 2026: the names of HQ's small mark, of a rung's prize line (Quests) and of the evening's promise (Tonight's
    /// stars card), for the checks.</summary>
    public const string HqMarkName = "HQ mark", PrizeName = "Star prize", PromiseName = "Star promise";
    /// <summary>29 Nov 2026: how the evening's promise begins: on the evening a star lands (what arrives in the morning), and on
    /// any other (what the next star brings). Two words each, so with StarPrizes' four the line is six at most. PLACEHOLDER COPY.
    /// (Not "Tomorrow:": the dark card's own line begins so, and says the day's hook.)</summary>
    public const string PromiseMorning = "By morning: ", PromiseNext = "Next star: ";
    /// <summary>29 Nov 2026: Tonight's promise as last built ("" for none).</summary>
    public string StarPromiseLine { get; private set; } = "";

    /// <summary>
    /// 29 Nov 2026 (THE EVENING'S PROMISE): the stars card's soft line. On the evening a star has landed, what arrives in the
    /// morning ("By morning: the board and planters"; the fifth too: "By morning: HQ's offer"); on any other evening, what the
    /// next star brings ("Next star: tables on the pavement"); with the five in and none new, "" (the lease's row on Quests says
    /// the rest). The prize's words are StarPrizes.Words, their first letter small after the colon unless it begins a name.
    /// </summary>
    public static string StarPromise(int stars, bool landedToday)
    {
        stars = Mathf.Clamp(stars, 0, ReputationRules.MaxStars);
        if (landedToday && stars >= 1)
        {
            string arrives = StarPrizes.Words(stars);
            return arrives.Length > 0 ? PromiseMorning + SmallFirst(arrives) : "";
        }
        if (stars >= ReputationRules.MaxStars) return "";
        string next = StarPrizes.Words(stars + 1);
        return next.Length > 0 ? PromiseNext + SmallFirst(next) : "";
    }

    // "The board and planters" after a colon reads "the board and planters"; "HQ's offer" keeps its capitals (a name: its second
    // letter is a capital too).
    static string SmallFirst(string words) =>
        words.Length > 1 && char.IsUpper(words[0]) && char.IsLower(words[1]) ? char.ToLowerInvariant(words[0]) + words.Substring(1) : words;

    /// <summary>29 Nov 2026: which star a quest's step is the rung of (1 to 5, by its id: Quests.StepStar), or 0 for any other step.</summary>
    public static int StarOfRung(QuestStep step)
    {
        if (step == null) return 0;
        for (int star = 1; star <= ReputationRules.MaxStars; star++) if (step.id == Quests.StepStar(star)) return star;
        return 0;
    }

    // HQ's mark, small: the dark disc HQ's road ends in (HqRoad's last stop), as a round-ended pill just wide enough for its two
    // letters at the phone's smallest type; grey once what it gave has arrived (faded). Its left edge at x, its middle on centreY.
    RectTransform HqMark(RectTransform parent, float x, float centreY, bool faded, float height = 28f)
    {
        RectTransform mark = Box(HqMarkName, parent, x, centreY - height / 2f, height, height);
        Paint(mark, faded ? Track : Ink, height / 2f);
        TMP_Text letters = Words(mark, StarPrizes.Giver, 0f, 0f, 0f, TypeLabel, faded ? Soft : CardWhite, TextAlignmentOptions.Center, wrap: false,
            style: FontStyles.Bold, rich: false);
        float width = Mathf.Max(height, Mathf.Ceil(letters.rectTransform.sizeDelta.x) + 12f);
        mark.sizeDelta = new Vector2(width, height);
        Place(letters.rectTransform, 0f, 0f, width, height);
        return mark;
    }

    // A star rung's prize under its name (QuestRow): HQ's mark and StarPrizes.Words(star) in the soft small type. A rung that is
    // done keeps its line with the mark gone grey: what HQ has sent. (The words stay InkSoft either way: the phone's floor for
    // grey words on a white card, 19 Oct 2026.) Returns the line's foot; top for a step that is no star's rung.
    float PrizeLine(RectTransform card, QuestStep step, bool done, float x, float top)
    {
        int star = StarOfRung(step);
        string prize = star > 0 ? StarPrizes.Words(star) : "";
        if (prize.Length == 0) return top;
        TMP_Text brings = Words(card, prize, 0f, 0f, 0f, TypeLabel, Soft, wrap: false, rich: false);
        brings.name = PrizeName;
        Vector2 said = brings.rectTransform.sizeDelta;
        const float markHeight = 26f;
        float middle = top + 2f + Mathf.Max(said.y, markHeight) / 2f;
        RectTransform mark = HqMark(card, x, middle, done, markHeight);
        Place(brings.rectTransform, x + mark.sizeDelta.x + 8f, middle - said.y / 2f, said.x, said.y);
        return Mathf.Max(Bottom(mark), Bottom(brings.rectTransform));
    }

    // A step as the Quests page draws it done or to do: the quests' own record. Under a made-up ledger (Preview: a lab's evening,
    // Fixit Fidget > Reputation > Preview) a star's rung follows that ledger's stars instead, as HQ's road over the ladder already
    // does, so the page can be shown at no stars and at five in one sitting; nothing is latched or saved by it.
    bool ShownDone(QuestStep step)
    {
        int star = StarOfRung(step);
        return preview != null && star > 0 ? preview.StarsEarned >= star : Quests.Done(step);
    }

    // ...and a rung's reputation under such a ledger, as its count and its bar read it (the ledger's own otherwise: Quests).
    int ShownCount(QuestStep step, bool done)
    {
        if (preview == null || StarOfRung(step) <= 0) return Quests.Count(step);
        return done ? step.target : Mathf.Clamp(preview.ReputationNow, 0, Mathf.Max(0, step.target));
    }

    // ------------------------------------------------------------------ the café then and now (29 Nov 2026; CafeAlbum)

    // THE CAFÉ THEN AND NOW (his words that night: "the cafe itself should be the baby, and seeing it grow ... should be sooo
    // aparent"; a parent keeps the first photo). Between the stars and the reviews, one card: the album's first morning of this game
    // beside this morning's (CafeAlbum.First and Latest: the roof's own view of the room, 960 x 540), each with its day under it
    // and nothing else. NO CARD UNTIL THERE ARE TWO PICTURES OF TWO DAYS (the photo review's item 4, the lead's call that night: a
    // lone first picture had nothing to be compared with, and on Day 1's evening it pushed every review, with its new points, off
    // the screen and its own "Day 1" under the fold): the first evening is one screen, as it was, and from the second evening on
    // the two stand side by side. The pictures are the album's: shown through a RawImage inside a paper frame (NotePhotos.Thumb's
    // way: a rounded frame, a border, the photo inside), cut to the café (AlbumCrop), never copied and never destroyed here. The
    // card is built again when the album says a picture came or went (AlbumChanged). Tonight scrolls for it: the reviews follow
    // the pictures (it was one screen since 2 Nov; the first review still shows on an evening like the lab's).

    /// <summary>29 Nov 2026: the names of the then-and-now card, its two pictures' frames and a picture's day, for the checks.</summary>
    public const string AlbumName = "Then and now", AlbumThenName = "Picture: then", AlbumNowName = "Picture: now", AlbumDayName = "Picture day";
    /// <summary>29 Nov 2026: how many pictures Tonight's then-and-now card last showed: 2, or 0 for no card.</summary>
    public int AlbumPictures { get; private set; }

    const float AlbumGap = 10f, AlbumBorder = 4f, AlbumRadius = 10f;

    /// <summary>
    /// 29 Nov 2026 (the photo review's item 3: at 249 px wide the whole crossroads made a new table 11 x 7 px, and Day 1 and Day 3
    /// read as one picture twice): THE PART OF THE ALBUM'S PICTURE THE CARD SHOWS, the café and its pavement, as a share of the
    /// picture from its bottom left (a RawImage's uvRect). Measured on the album's real pictures of that night (960 x 540: the
    /// building stands in columns 283 to 678, its back wall at row 118 from the top, the kerb in front at about row 484): columns
    /// 144 to 816 and rows 112 to 490, so the whole building, its two corner signs, the brass rail over the door and the pavement
    /// down to the kerb are in, and the streets around are out. Everything draws 1.43 times bigger. Width and height are the
    /// same share, so the cut keeps the picture's own shape; the frame is made in the cut's shape whatever these numbers are
    /// (AlbumPicture), so nothing is ever stretched. Both pictures get this one cut, to be compared by eye. The one place to tune.
    /// </summary>
    public static readonly Rect AlbumCrop = new Rect(.150f, .093f, .700f, .700f);

    float AlbumCard(float y)
    {
        AlbumPictures = 0;
        Texture first = albumGiven ? albumFirst : CafeAlbum.First, latest = albumGiven ? albumLatest : CafeAlbum.Latest;
        int firstDay = albumGiven ? albumFirstDay : CafeAlbum.FirstDay, latestDay = albumGiven ? albumLatestDay : CafeAlbum.LatestDay;
        // Two pictures of two days, or no card (the album's Latest is its First while only one exists).
        if (first == null || latest == null || latest == first || latestDay == firstDay) return y;
        RectTransform card = CardBox(AlbumName, y);
        const float top = 12f;
        float width = (ContentWidth - 2f * CardPadX - AlbumGap) / 2f;
        float bottom = AlbumPicture(card, AlbumThenName, first, firstDay, CardPadX, top, width);
        bottom = Mathf.Max(bottom, AlbumPicture(card, AlbumNowName, latest, latestDay, CardPadX + width + AlbumGap, top, width));
        AlbumPictures = 2;
        return FinishCard(card, bottom + 10f, y);
    }

    // One picture in its paper frame, width wide at (x, y) on the card: the part of it AlbumCrop names (the café and its pavement),
    // the frame in that part's own shape (its height over its width in pixels: 16 to 9 for today's cut), and "Day 3" centred under
    // it (a word on the closing screen: counted). Returns its foot.
    float AlbumPicture(RectTransform card, string name, Texture picture, int day, float x, float y, float width)
    {
        Rect cut = AlbumCrop;
        float cutWidth = cut.width * picture.width, cutHeight = cut.height * picture.height;
        float shape = cutWidth > 0f && cutHeight > 0f ? cutHeight / cutWidth : 9f / 16f;
        float photoWidth = width - 2f * AlbumBorder, photoHeight = Mathf.Round(photoWidth * shape), height = photoHeight + 2f * AlbumBorder;
        RectTransform frame = Box(name, card, x, y, width, height);
        Paint(frame, IconBox, AlbumRadius);
        RectTransform photo = Box("Photo", frame, AlbumBorder, AlbumBorder, photoWidth, photoHeight);
        var shown = photo.gameObject.AddComponent<RawImage>();
        shown.texture = picture;
        shown.uvRect = cut;
        shown.raycastTarget = false;
        float foot = y + height;
        if (day <= 0) return foot;
        TMP_Text when = Counted(Words(card, "Day " + day, 0f, 0f, 0f, TypeLabel, Soft, TextAlignmentOptions.Top, wrap: false, style: FontStyles.Bold, rich: false));
        when.name = AlbumDayName;
        Place(when.rectTransform, x, foot + 4f, width, when.rectTransform.sizeDelta.y);
        return Bottom(when.rectTransform);
    }

    // The album took a picture or dropped its pictures (CafeAlbum.Changed): Tonight is built again, if it is the page that is up.
    void AlbumChanged()
    {
        if (Kind == Mode.Recap && Current == App.Tonight && !albumGiven) Refresh();
    }

    void OnEnable() => CafeAlbum.Changed += AlbumChanged;

    // The bar itself, from x0 (its start) to x1 (the fifth star's middle), its middle at centreY: the track, the fill to the share
    // (StarShare) and the five stars on it, the earned ones gold. Tonight's (animate) grows from this morning's share to tonight's
    // as the money counts (CountUp), and the star that landed today pops as the money lands; a bar built once the count has
    // landed is simply full.
    void StarBar(RectTransform parent, float x0, float x1, float centreY, float starSize, int stars, int reputation,
                 bool animate, int morningStars, int morning, bool newToday)
    {
        const float height = 10f;
        float width = x1 - x0, share = StarShare(stars, reputation);
        Paint(Box("Track", parent, x0, centreY - height / 2f, width, height), Track, height / 2f);
        RectTransform fill = Box("Fill", parent, x0, centreY - height / 2f, Mathf.Max(height, width * share), height);
        Paint(fill, Gold, height / 2f);
        StarBarStars = stars;
        StarBarShare = share;
        if (animate)
        {
            barFill = fill;
            barHeight = height;
            barFrom = width * StarShare(morningStars, morning);
            barTo = width * share;
            if (countSince >= 0f) SetBarFill(barFrom);   // the count is still to land: it grows from this morning's
        }
        for (int i = 0; i < ReputationRules.MaxStars; i++)
        {
            RectTransform mark = StarMark(parent, x0 + width * (i + 1) / ReputationRules.MaxStars, centreY, starSize, i < stars, "Bar star " + (i + 1));
            if (animate && newToday && i == stars - 1 && countSince >= 0f)
            {
                newStar = mark;      // pops as the money lands (PopNewStar)
                starPopDue = true;
            }
        }
    }

    // One star, centred at (cx, cy): earned, gold with a deeper gold edge; still to come, white with a warm grey edge (the bar
    // runs behind both). Its box turns about its middle, so it can pop.
    RectTransform StarMark(RectTransform parent, float cx, float cy, float size, bool earned, string name)
    {
        float edge = size + 6f;
        RectTransform box = Box(name, parent, cx - edge / 2f, cy - edge / 2f, edge, edge);
        Image outline = box.gameObject.AddComponent<Image>();
        outline.sprite = star;
        outline.color = earned ? StarEdge : StarToCome;
        outline.raycastTarget = false;
        Picture(box, star, earned ? Gold : Color.white, 3f, 3f, size, size).name = earned ? "Earned" : "To come";
        CentrePivot(box);
        return box;
    }

    // The fill's width as the money counts (CountUp).
    void SetBarFill(float width)
    {
        if (barFill == null) return;
        barFill.sizeDelta = new Vector2(Mathf.Max(barHeight, width), barHeight);
    }

    // The star that landed today pops as the money lands (once).
    void PopNewStar()
    {
        if (!starPopDue) return;
        starPopDue = false;
        if (newStar == null) return;
        motions.Scale(newStar, 1f, 1.3f, Now(), .2f, UiTween.Ease.Pop);
    }

    // The second café as the goal's chip (NoteIcons.SecondCafe, the sheet's note_second_cafe): the end of the star bar. Without
    // the sheet, the phone's own: a paper disc in a gold ring with the café's house in green.
    void SecondCafeChip(RectTransform parent, float x, float y, float size)
    {
        Sprite chip = NoteIcons.SpriteOf(NoteIcons.SecondCafe);
        if (chip != null)
        {
            Image image = Picture(parent, chip, Color.white, x, y, size, size);
            image.preserveAspect = true;
            image.name = "Second café";
            return;
        }
        Image ring = Picture(parent, circle, Gold, x, y, size, size);
        ring.name = "Second café";
        Picture((RectTransform)ring.transform, circle, ScreenColour, 3f, 3f, size - 6f, size - 6f);
        Picture((RectTransform)ring.transform, house, Green, size * .22f, size * .2f, size * .56f, size * .56f);
    }

    // ------------------------------------------------------------------ the dock (2 Nov 2026; his D6)

    // The bar's tiles (DockApps), each a cell of the dock: its picture (the sheet's app_*, else the phone's own glyph on the app's
    // colour), its name under it, and its badge on the tile's corner. One row for the pad; a click anywhere on the cell. On the
    // first evening Franchise and Shop are armed to hop once as the money lands (Hop).
    // 7 Nov 2026 (ONE BAR ON EVERY PAGE): on every page of both phones, the same tiles in the same cells (the recap's five fill the
    // bar; the pause phone's two or three keep the cells' width, centred). The open app's tile stands on a white plate, its name in
    // the accent's ink (as the open tab's was): where you are. The home lights nothing (it has no tile: "‹ Tonight" and ○ lead
    // there). Only the home's words count against the closing screen's budget.
    void BuildDock()
    {
        if (dock == null) return;
        IReadOnlyList<App> apps = DockApps;
        if (apps.Count == 0) return;
        bool home = Kind == Mode.Recap && Current == App.Tonight;
        float cell = DockCell, left = (ContentWidth - cell * apps.Count) / 2f;
        int open = -1;
        for (int i = 0; i < apps.Count; i++) if (apps[i] == Current) open = i;
        if (open >= 0)
        {
            // The plate first, so it draws under the tiles; it slides to the next app's tile as the app changes (BarMoves).
            dockPlate = Box("Open app", dock, left + open * cell + PlateInset, 2f, cell - 2f * PlateInset, DockHeight - 4f);
            Paint(dockPlate, CardWhite, PlateRadius);
        }
        for (int i = 0; i < apps.Count; i++)
        {
            App app = apps[i];
            bool lit = i == open;
            RectTransform box = Box("App: " + AppNames[(int)app], dock, left + i * cell, 0f, cell, DockHeight);
            Paint(box, new Color(1f, 1f, 1f, 0f), 0f, hits: true);   // the name under the tile takes the click too
            RectTransform tile = Box("Tile", box, (cell - TileSize) / 2f, TileTop, TileSize, TileSize);
            Image face = TileFace(tile, app);
            TMP_Text name = Words(box, LabelOf(app), 0f, 0f, 0f, TypeDock, lit ? AccentText : Soft, TextAlignmentOptions.Top, wrap: false,
                style: FontStyles.Bold, rich: false);
            name.name = "Name";
            if (home) Counted(name);
            Place(name.rectTransform, 0f, TileTop + TileSize + 3f, cell, name.rectTransform.sizeDelta.y);
            DockBadgeOn(tile, app, home);
            CentrePivot(tile);   // it pops about its middle as its app opens (PopTile); its badge rides on its corner
            sameRow = i > 0;
            App opens = app;
            Pressable(box, face, DockKey(app), () => OpenFromDock(opens), dark: false);
            sameRow = false;
            dockTiles[(int)app] = tile;
            dockNames[(int)app] = name;
            if (home && (app == App.Franchise || app == App.Shop)) bounceTiles.Add(tile);
        }
        // The first evening's hop (N047's "bounce", his D6: "On the first evening, Shop and Franchise bounce once"): due once an
        // evening, armed when the home is built on Day 1 (a made-up day shown with Preview never hops).
        if (home && bounceDue)
        {
            bounceDue = false;
            bounceArmed = Today == 1 && preview == null;
        }
    }

    // 7 Nov 2026 (ONE BAR ON EVERY PAGE): the recap's way home on its apps, "‹ Tonight" in the status bar's left where a phone keeps
    // its back link (the time stays on the home, and on the pause phone, whose apps are all tiles). A soft accent pill, the words
    // in the accent's ink; its press opens the home (its squish and tap play first: Pressed). Built first in the app, so it is the
    // pad's first row, over the app's first button.
    void BuildBackLink()
    {
        bool show = Kind == Mode.Recap && Current != App.Tonight;
        if (clockText != null && clockText.gameObject.activeSelf == show) clockText.gameObject.SetActive(!show);
        if (!show || backArea == null) return;
        TMP_Text words = Words(backArea, BackWords, 0f, 0f, 0f, TypeLabel, AccentText, TextAlignmentOptions.Center, wrap: false,
            style: FontStyles.Bold, rich: false);
        float width = Mathf.Ceil(words.rectTransform.sizeDelta.x) + 24f, height = 34f;
        RectTransform pill = Box("Button: " + HomeKey, backArea, 22f, 12f, width, height);
        Image face = Paint(pill, AccentSoft, height / 2f);
        words.rectTransform.SetParent(pill, false);
        Place(words.rectTransform, 0f, 0f, width, height);
        Pressable(pill, face, HomeKey, () => Open(App.Tonight), dark: false);
    }

    // A tile's face: the sheet's picture (app_*), or the phone's own (its glyph in the app's colour on its soft colour, inside an
    // ink edge, the sheet's look) when the sheet hasn't got it yet (Button icons - Make not run since the pull).
    Image TileFace(RectTransform tile, App app)
    {
        AppLook(app, out Color soft, out Color tint, out Sprite glyph, out string sheetName);
        Sprite drawn = NoteIcons.SpriteOf(sheetName);
        if (drawn != null)
        {
            Image picture = tile.gameObject.AddComponent<Image>();
            picture.sprite = drawn;
            picture.preserveAspect = true;
            picture.color = Color.white;
            picture.raycastTarget = false;
            return picture;
        }
        Image edge = Paint(tile, Ink, 16f);
        Paint(Box("Face", tile, 2.5f, 2.5f, TileSize - 5f, TileSize - 5f), soft, 14f);
        Picture(tile, glyph, tint, (TileSize - 36f) / 2f, (TileSize - 36f) / 2f, 36f, 36f);
        return edge;
    }

    // Each app's colours, its glyph (the phone's own, for a tile the sheet hasn't got yet) and its tile on the sheet: the app
    // headers' colours. 7 Nov 2026: the pause phone's tiles too, Today (the Reviews app by day: a sun) and Settings (a gear).
    void AppLook(App app, out Color soft, out Color tint, out Sprite glyph, out string sheetName)
    {
        if (app == App.Reviews && Kind != Mode.Recap)
        {
            soft = GoldSoft; tint = GoldInk; glyph = sun; sheetName = NoteIcons.AppToday;   // Today, by day
            return;
        }
        switch (app)
        {
            case App.Reviews: soft = GoldSoft; tint = GoldInk; glyph = bubble; sheetName = NoteIcons.AppReviews; break;
            case App.Franchise: soft = AccentSoft; tint = Accent; glyph = house; sheetName = NoteIcons.AppFranchise; break;
            case App.Shop: soft = ShopSoft; tint = Green; glyph = bag; sheetName = NoteIcons.AppShop; break;
            case App.Notes: soft = NotesSoft; tint = NotesInk; glyph = note; sheetName = NoteIcons.AppNotes; break;
            case App.Settings: soft = SettingsSoft; tint = SettingsInk; glyph = gear; sheetName = NoteIcons.AppSettings; break;
            default: soft = IconBox; tint = Green; glyph = chair; sheetName = NoteIcons.AppCafe; break;   // the Café
        }
    }

    // A tile's badge on its top-right corner (the evening's, UpdateBadges): Franchise's star, the Shop's and the Café's "!",
    // Notes' count. A pill in the badge's colour inside an ink rim (the sheet's look), its mark white. A count is a word on the
    // home's budget (onHome); on the other pages no budget is kept.
    void DockBadgeOn(RectTransform tile, App app, bool onHome)
    {
        // The truth is BadgeMark's (UpdateBadges'); the pause phone's Notes wears its count too. Its colour is the app's.
        string mark = BadgeMark(app);
        Color colour = app == App.Franchise ? Gold : app == App.Notes ? PriceOrange : Red;
        dockBadges[(int)app] = mark;
        if (mark.Length == 0) return;
        CornerBadge(tile, TileSize - 6f, 6f, mark, colour);
        if (onHome && mark != StarBadge) TonightWords += WordBudget.Words(mark);   // a count is a word on the home ("2"); "!" isn't one
    }

    // A tile pressed (its squish, tap and rumble have played: Pressed): its app, or Arrange for the Café.
    void OpenFromDock(App app)
    {
        if (app == App.Cafe) OpenCafe();
        else Open(app);
    }

    // The Café tile (2 Nov 2026): Arrange the café (the phone drops away, and comes back up when Arrange is left: RecapUI.
    // ReturnFromArrange, since 7 Nov 2026 on the page it was opened from, the tile being on every page). Where Arrange can't open,
    // the tile shakes like a price out of reach.
    void OpenCafe()
    {
        ArrangeMode arrange = ArrangeMode.Instance;
        if (arrange != null && arrange.TryOpen()) return;
        Button tile = ContentButton(DockKey(App.Cafe));
        if (tile != null) Refuse((RectTransform)tile.transform);
    }

    // The first evening's hop: Franchise, then Shop a beat later, up HopHeight and back, each HopSeconds (the phone's 0.2 s rule).
    void Hop()
    {
        float now = Now();
        int n = 0;
        foreach (RectTransform tile in bounceTiles)
        {
            if (tile == null) continue;
            float y = tile.anchoredPosition.y;
            motions.MoveY(tile, y, y + HopHeight, now + n * HopStagger, HopSeconds, UiTween.Ease.Pop);
            n++;
        }
        Bounces = n;
    }

    // Words on the closing screen count against the budget (the review lines don't: they're the day's own words).
    TMP_Text Counted(TMP_Text words)
    {
        TonightWords += WordBudget.Words(Plain(words.text));
        return words;
    }

    /// <summary>Text without its rich-text tags (for counting words as they read).</summary>
    public static string Plain(string rich)
    {
        if (string.IsNullOrEmpty(rich)) return "";
        var plain = new StringBuilder(rich.Length);
        bool inTag = false;
        foreach (char c in rich)
        {
            if (c == '<') { inTag = true; continue; }
            if (c == '>') { inTag = false; plain.Append(' '); continue; }
            if (!inTag) plain.Append(c);
        }
        return plain.ToString();
    }

    // ------------------------------------------------------------------ Reviews

    float BuildReviews(float y)
    {
        y = TodayCard(y);
        y = AppHeader(y, star, GoldSoft, Gold, "Ace's Café", "Repair café · Coffee · Reviews");
        ReputationLedger rep = Ledger;
        // (16 Nov 2026, hole B6: the money card's third tile is the reviews' count unless a find sold tonight: MoneyTiles.)
        y = SummaryCard(y, rep, countSaidAbove: FindsTonight(DayClock.Instance) <= 0);
        // 2 Nov 2026: the day's lesson (its worst kind of review, in a line) was Franchise's "What changed today"; Franchise is a
        // picture now (his D11), and the lesson is the reviews' own, so it sits under their bars. Only from real cards: a recap
        // saved before them doesn't know why each review said what it said.
        string lesson = rep != null && rep.Cards.Count > 0 ? ReputationRecap.Lesson(rep.Cards) : "";
        if (!string.IsNullOrEmpty(lesson)) y = HintBox(y, lesson, "Lesson");
        List<ReviewCard> cards = CardsOf(rep);
        ReviewCardsShown = 0;
        for (int i = cards.Count - 1; i >= 0; i--)   // newest first
        {
            y = ReviewCardView(y, cards[i]);
            ReviewCardsShown++;
        }
        return y;
    }

    // The day's reviews as cards. A recap saved before every review had a line of its own shows its
    // quotes instead (the best, the worst and a regular's), split back into line and signature.
    static List<ReviewCard> CardsOf(ReputationLedger rep)
    {
        var list = new List<ReviewCard>();
        if (rep == null) return list;
        if (rep.Cards.Count > 0)
        {
            list.AddRange(rep.Cards);
            return list;
        }
        for (int i = 0; i < rep.Quotes.Count; i++)
        {
            Review verdict = i < rep.QuoteReviews.Count ? rep.QuoteReviews[i] : Review.None;
            if (verdict == Review.None) continue;
            bool split = ReputationRules.SplitQuote(rep.Quotes[i], out string line, out string name);
            list.Add(new ReviewCard { name = split ? name : "a customer", line = split ? line : rep.Quotes[i], review = verdict });
        }
        return list;
    }

    // "Thursday · Day 4" over today's takings (6 Oct, break-ins chunk C: the days have names, Day 1 a Monday). "· CLOSED"
    // made way for the weekday: the phone only comes out at closing, and the line has 230 px. 7 Nov 2026: in title case, as the
    // weekday is written everywhere else (it was in capitals: the round's rule, his 19 Oct standard, no label in capitals).
    static string Kicker(int day) => Weekdays.Label(day);

    // DETAILS AS PICTURES (7 Nov 2026; his 6 Nov: "Details... where it shows the money, the day earned today, and how much. It looks
    // very, very ugly. Just a bunch of words"; his N3 a, the mock he chose). Reviews' dark card: the weekday, the day's figure big
    // with "earned today" on its baseline (counting up, as Tonight's does), then four tiles, each a picture, a number and one word
    // (MoneyTiles): your work, the café's guests, the reviews and the reputation; on an evening a find sold, the finds in the
    // reviews' place (the summary right under the card says how many reviews). The Details button and its twelve label-and-number
    // rows are gone: who was served, walked out or turned away, the repairs by grade, the tips and the closing till leave the phone
    // (the day's log keeps them; the till is the HUD's jar and the Shop's chip). A failed save still says so, in red, under them.
    // 3.13, ONE NUMBER (his Day 1: the card said $300 and Details "Earned today $245", the find's $55 counted on the card alone):
    // the figure is the day's whole takings, the find's sale in it, and the tiles' money adds up to it, as Tonight's split does.
    float TodayCard(float y)
    {
        DayClock clock = DayClock.Instance;
        ReputationLedger rep = Ledger;
        RectTransform card = Box("Today", content, Pad, y, ContentWidth, 10f);
        Paint(card, Ink, 18f);
        float inner = ContentWidth - 2f * CardPadX;
        TMP_Text kicker = Words(card, clock != null ? Kicker(clock.Day) : "Closed", CardPadX, 13f, inner, TypeLabel, DarkFaint,
            style: FontStyles.Bold, rich: false);
        float top = Bottom(kicker.rectTransform) + 2f;
        int finds = FindsTonight(clock);   // 24 Oct 2026 (Days): the thrift find's sale at closing
        int total = clock != null ? clock.Earned + finds : 0;
        TMP_Text money = Words(card, "$" + total, 0f, 0f, 0f, TypeFigure, DarkText, wrap: false, style: FontStyles.Bold, rich: false);
        money.name = "The day's figure";
        Vector2 moneySize = money.rectTransform.sizeDelta;
        money.horizontalAlignment = HorizontalAlignmentOptions.Left;   // sized for the whole figure; it counts up into that space
        todayMoney = money;
        todayEarned = total;
        StartCount();
        if (countSince >= 0f) money.text = "$" + todayShown;
        Place(money.rectTransform, CardPadX, top, moneySize.x, moneySize.y);
        // "earned today" beside the whole figure, on its baseline (the first line's baseline sits an ascender under its top).
        TMP_Text earned = Words(card, "earned today", CardPadX + moneySize.x + 14f, top + FaceAscent() * (TypeFigure - TypeBody), 0f,
            TypeBody, DarkFaint, wrap: false, rich: false);
        earned.name = "Earned today";
        float bottom = StatTiles(card, Bottom(money.rectTransform) + 4f, clock, rep, finds);
        string error = SaveManager.Instance != null ? SaveManager.Instance.LastSaveError : "";
        if (!string.IsNullOrEmpty(error))
            bottom = Bottom(Words(card, "<b>Save failed:</b> <noparse>" + error + "</noparse>", CardPadX, bottom + 9f,
                inner, TypeBody, SaveFailed).rectTransform);
        card.sizeDelta = new Vector2(ContentWidth, bottom + 14f);
        return y + card.sizeDelta.y + CardGap;
    }

    /// <summary>
    /// 7 Nov 2026 (DETAILS AS PICTURES, 3.13): the money card's tiles for an evening, in order, each its picture (a sheet icon), its
    /// number and its one word: your work (the day's earned less the café's guests'), the café's guests, then your finds on an
    /// evening a find sold (else the reviews), then the reputation the reviews made. The money tiles add up to the card's figure,
    /// <paramref name="earned"/> + <paramref name="finds"/> (DayClock.Earned is the work and the guests; the find's sale is
    /// apart from it, as ThriftShelf pays it to the till). Public for the checks.
    /// </summary>
    public static List<(string picture, string number, string word)> MoneyTiles(int earned, int patronIncome, int finds, int reviews,
                                                                                int reputationChange)
    {
        int guests = Mathf.Max(0, patronIncome);
        var tiles = new List<(string picture, string number, string word)>
        {
            (NoteIcons.StatWork, "$" + Mathf.Max(0, earned - guests), "work"),
            (NoteIcons.StatGuests, "$" + guests, "guests"),
        };
        if (finds > 0) tiles.Add((NoteIcons.StatFinds, "$" + finds, "finds"));
        else tiles.Add((NoteIcons.StatReviews, Mathf.Max(0, reviews).ToString(), reviews == 1 ? "review" : "reviews"));
        tiles.Add((NoteIcons.StatReputation, ReputationRecap.Signed(reputationChange), "reputation"));
        return tiles;
    }

    // The money card's tiles (MoneyTiles), side by side across the card: paper on the dark card, the picture at the top, the number
    // big under it, its word under that (each 22 px or more: the round's floor). y is where they start; returns their foot.
    const float StatHeight = 124f, StatArt = 48f, StatGap = 8f;

    float StatTiles(RectTransform card, float y, DayClock clock, ReputationLedger rep, int finds)
    {
        List<(string picture, string number, string word)> tiles = MoneyTiles(clock != null ? clock.Earned : 0,
            clock != null ? clock.PatronIncome : 0, finds, rep != null ? rep.ReviewCount : 0, rep != null ? rep.TodayChange : 0);
        float inner = ContentWidth - 2f * CardPadX, width = (inner - (tiles.Count - 1) * StatGap) / tiles.Count;
        for (int i = 0; i < tiles.Count; i++)
        {
            var stat = tiles[i];
            RectTransform tile = Box("Stat: " + stat.word, card, CardPadX + i * (width + StatGap), y, width, StatHeight);
            Paint(tile, ScreenColour, 14f);
            StatPicture(tile, stat.picture, (width - StatArt) / 2f, 8f, StatArt);
            TMP_Text shown = Words(tile, stat.number, 0f, 0f, 0f, TypeStat, Ink, TextAlignmentOptions.Top, wrap: false, style: FontStyles.Bold, rich: false);
            shown.name = "Number";
            Place(shown.rectTransform, 0f, 8f + StatArt + 2f, width, shown.rectTransform.sizeDelta.y);
            TMP_Text said = Words(tile, stat.word, 0f, 0f, 0f, TypeLabel, Soft, TextAlignmentOptions.Top, wrap: false, rich: false);
            said.name = "Word";
            Place(said.rectTransform, 0f, Bottom(shown.rectTransform) - 2f, width, said.rectTransform.sizeDelta.y);
        }
        // 29 Nov 2026 (the phone says it): the count that explains the guests' tile, "7 guests · 10 seats", once on the page: a
        // quiet line under the tiles that starts under the guests' tile (the second), so a table bought shows as seats tonight
        // and as guests tomorrow. Not on the cart, nor in a scene with no guests' door (GuestsToday).
        float foot = y + StatHeight;
        int guests = clock != null && !Spine.OnCart ? GuestsToday(clock) : -1;
        if (guests < 0 || tiles.Count < 2) return foot;
        TMP_Text sat = Words(card, GuestsLine(guests, SeatsOpen()), 0f, 0f, 0f, TypeBody, DarkFaint, wrap: false, rich: false);
        sat.name = GuestsName;
        Vector2 satSize = sat.rectTransform.sizeDelta;
        float satX = Mathf.Min(CardPadX + width + StatGap, ContentWidth - CardPadX - satSize.x);
        Place(sat.rectTransform, Mathf.Max(CardPadX, satX), foot + 6f, satSize.x, satSize.y);
        return Bottom(sat.rectTransform);
    }

    // ------------------------------------------------------------------ guests and seats (29 Nov 2026, the phone says it)

    /// <summary>29 Nov 2026: the name of the guests' count's label on Tonight's dark card and on Reviews' money card (the checks).</summary>
    public const string GuestsName = "Guests and seats";

    /// <summary>
    /// 29 Nov 2026 (the phone says it; his words that night: "the cafe itself should be the baby, and seeing it grow ... should be
    /// sooo aparent"): the count beside the guests' money, "7 guests · 10 seats" (one guest, one seat in the singular; the guests
    /// alone in a scene with no café layout). PLACEHOLDER COPY (four words).
    /// </summary>
    public static string GuestsLine(int guests, int seats)
    {
        if (guests < 0) return "";
        string said = guests + (guests == 1 ? " guest" : " guests");
        return seats > 0 ? said + " · " + seats + (seats == 1 ? " seat" : " seats") : said;
    }

    /// <summary>
    /// 29 Nov 2026: the café's guests who paid today, from numbers the game already keeps: the day's record of their money
    /// (DayClock.PatronIncome) over what one guest pays on the way in (PatronSpawner.PayPerPatron: every guest pays it once). So
    /// it is right on a recap restored from a save and on a lab's made-up evening too. -1 when it can't be known (no guests' door
    /// in the scene, or guests who pay nothing).
    /// </summary>
    public static int GuestsToday(DayClock clock)
    {
        if (guestDoor == null) guestDoor = FindAnyObjectByType<PatronSpawner>();   // (the codebase's own call: any one, no order asked)
        int each = guestDoor != null ? guestDoor.PayPerPatron : 0;
        if (clock == null || each <= 0) return -1;
        return Mathf.RoundToInt(Mathf.Max(0, clock.PatronIncome) / (float)each);
    }

    // The guests' door (the scene's PatronSpawner), found once a scene (a destroyed one reads as null, and is found again).
    static PatronSpawner guestDoor;

    /// <summary>29 Nov 2026: the seats open in the room tonight (CafeLayout.Seats: the pieces that are on, and the repair bar's
    /// three); 0 without a café layout.</summary>
    public static int SeatsOpen() => CafeLayout.Instance != null ? CafeLayout.Instance.Seats : 0;

    // A money tile's picture: the sheet's stat_* (a plain picture), or, before the sheet has it, the phone's own glyph in a colour.
    void StatPicture(RectTransform parent, string icon, float x, float y, float size)
    {
        Sprite drawn = NoteIcons.SpriteOf(icon);
        if (drawn != null)
        {
            Image picture = Picture(parent, drawn, Color.white, x, y, size, size);
            picture.preserveAspect = true;
            picture.name = "Picture - " + icon;
            return;
        }
        Sprite glyph;
        Color tint;
        switch (icon)
        {
            case NoteIcons.StatGuests: glyph = chair; tint = Green; break;
            case NoteIcons.StatFinds: glyph = tick; tint = Green; break;
            case NoteIcons.StatReviews: glyph = bubble; tint = GoldInk; break;
            case NoteIcons.StatReputation: glyph = star; tint = Gold; break;
            default: glyph = gear; tint = Accent; break;   // your work
        }
        Picture(parent, glyph, tint, x + size * .15f, y + size * .15f, size * .7f, size * .7f).name = "Picture - " + icon;
    }

    // The UI font's ascender in em as TextMesh Pro draws it (its face scale counted): how far a line's baseline sits under its top,
    // per pixel of size. 0.905 (UiFontSteps' Liberation line box) without the font.
    float FaceAscent()
    {
        if (font == null || font.faceInfo.pointSize <= 0f) return .905f;
        float scale = font.faceInfo.scale > 0f ? font.faceInfo.scale : 1f;
        return font.faceInfo.ascentLine / font.faceInfo.pointSize * scale;
    }

    // A bar for each verdict, best first, in its colour, under a heading.
    // 16 Nov 2026 (round 1, hole B6; the Recap lab's 02-reviews of 15 Nov: "5 reviews" and "+2 reputation" on the money card's tiles,
    // then "Today: 5 new reviews" with a "+2 reputation" tag right under them): each fact once. The card above this one always says
    // the reputation the reviews made (the money card's last tile in the evening; the day's dark card, "5 reviews so far · +2
    // reputation", by day), so the tag is gone. The heading says how many only when the card above doesn't
    // (<paramref name="countSaidAbove"/> false: an evening a find sold puts the finds in the reviews' tile); else "Today's reviews".
    public const string SummaryHeading = "Today's reviews";

    float SummaryCard(float y, ReputationLedger rep, bool countSaidAbove)
    {
        RectTransform card = CardBox("Summary", y);
        int total = rep != null ? rep.ReviewCount : 0;
        string head = countSaidAbove ? SummaryHeading
            : total == 0 ? "Today: no new reviews" : $"Today: {total} new review{(total == 1 ? "" : "s")}";
        TMP_Text heading = Words(card, head, CardPadX, 13f, 0f, TypeBody, Ink, wrap: false, style: FontStyles.Bold, rich: false);
        float cy = Bottom(heading.rectTransform) + 8f;
        const float labelWidth = 150f;   // "Never again" at 24 px (26 Oct 2026, Readability: was 110 at 18)
        float trackX = CardPadX + labelWidth + 6f, trackWidth = ContentWidth - 2f * CardPadX - labelWidth - 6f - 36f;
        foreach (Review verdict in VerdictOrder)
        {
            int count = rep != null ? rep.Count(verdict) : 0;
            VerdictColours(verdict, out _, out Color strong);
            TMP_Text label = Words(card, VerdictWord(verdict), CardPadX, cy, labelWidth, TypeBody, Soft, wrap: false, rich: false);
            float row = label.rectTransform.sizeDelta.y, barTop = cy + row / 2f - 5f;
            Paint(Box("Bar", card, trackX, barTop, trackWidth, 10f), Track, 5f);
            if (count > 0 && total > 0)
                Paint(Box("Share", card, trackX, barTop, Mathf.Max(10f, trackWidth * count / total), 10f), strong, 5f);
            Words(card, count.ToString(), trackX + trackWidth, cy, 36f, TypeBody, Soft, TextAlignmentOptions.TopRight, rich: false);
            cy += row + 3f;
        }
        return FinishCard(card, cy + 10f, y);
    }

    // One review: the person's picture (or an avatar with the initial), the name (and "regular"), its verdict, "today", the line.
    float ReviewCardView(float y, ReviewCard review)
    {
        RectTransform card = CardBox("Review", y);
        Face(card, CardPadX, 14f, 40f, review.name);   // 1 Nov 2026 (N104): one picture per person, here as in Notes
        float x = CardPadX + 52f, width = ContentWidth - x - CardPadX;
        TMP_Text name = Words(card, review.name, x, 12f, 0f, TypeBody, Ink, wrap: false, style: FontStyles.Bold, rich: false);
        if (review.regular)
            Tag(card, "regular", x + name.rectTransform.sizeDelta.x + 8f, 12f + name.rectTransform.sizeDelta.y / 2f, AccentSoft, Accent);
        float verdictTop = Bottom(name.rectTransform) + 3f;
        RectTransform pill = Verdict(card, review.review, x, verdictTop + 16f, TypeLabel);
        TMP_Text when = Words(card, "today", 0f, 0f, 0f, TypeBody, Soft, wrap: false, rich: false);
        Vector2 whenSize = when.rectTransform.sizeDelta;
        Place(when.rectTransform, x + pill.sizeDelta.x + 8f, verdictTop + 16f - whenSize.y / 2f, whenSize.x, whenSize.y);
        TMP_Text line = Words(card, review.line, x, verdictTop + 32f + 6f, width, TypeBody, Ink, rich: false);
        return FinishCard(card, Mathf.Max(14f + 40f, Bottom(line.rectTransform)) + 14f, y);
    }

    // ------------------------------------------------------------------ the verdicts (playtest 4)

    /// <summary>The verdicts, best first: the reputation spec's order (§3: Loved it +2, Liked it +1, Fine 0, Let down -1,
    /// Never again -2).</summary>
    public static readonly Review[] VerdictOrder = { Review.LovedIt, Review.LikedIt, Review.Fine, Review.LetDown, Review.NeverAgain };

    /// <summary>A review's verdict as the phone says it: the game's own words (ReputationRules.Label).</summary>
    public static string VerdictWord(Review review) => ReputationRules.Label(review);

    // A verdict's pill: wide enough for the widest word and its points ("Never again -2") at the line's size.
    const float VerdictRoom = 186f;   // 29 Nov 2026: 150 ("Never again" as a 22 px pill) and its points' 36 (was 112 at 16 px until 26 Oct)

    // Each verdict in its own colour (the reputation spec §12: "Verdicts are words for now, each in its own colour"): its
    // soft colour behind, its strong colour for the word and for its bar.
    static void VerdictColours(Review review, out Color back, out Color ink)
    {
        switch (review)
        {
            case Review.LovedIt: back = GreenSoft; ink = Green; break;
            case Review.LikedIt: back = Hex(0xe7f1d6); ink = LikedInk; break;
            case Review.LetDown: back = AccentSoft; ink = Accent; break;
            case Review.NeverAgain: back = UiSkin.RedSoft; ink = Red; break;
            default: back = Track; ink = Soft; break;   // Fine, and no review
        }
    }

    // A verdict, in words and its colour, as a pill whose left edge is at x, centred on centreY.
    // 29 Nov 2026 (the phone says it; the reviewer's item 2: "A review is worth points, and no screen ever shows them"): the pill
    // carries the review's points after its word, "Loved it +2", "Liked it +1", "Let down -1", "Never again -2" ("Fine" alone: it
    // is worth nothing), from ReputationRules.Points and signed as the day's total is (ReputationRecap.Signed), so the rows add up
    // to the day's "+2 reputation" in front of the player. The points are a label of their own in the pill ("Points"), so the
    // word stays the verdict's own label: the screens' said-twice check lets two reviews share a verdict's word, and a short
    // number alone is no fact to it (ReviewScreen.Said).
    RectTransform Verdict(RectTransform card, Review review, float x, float centreY, float size)
    {
        VerdictColours(review, out Color back, out Color ink);
        RectTransform pill = Tag(card, VerdictWord(review), x, centreY, back, ink, size);
        pill.name = "Verdict";
        string points = VerdictPoints(review);
        if (points.Length == 0) return pill;
        TMP_Text worth = Words(pill, points, 0f, 0f, 0f, size, TextOn(ink), TextAlignmentOptions.Center, wrap: false, style: FontStyles.Bold, rich: false);
        worth.name = PointsName;
        // The word keeps its place (centred in the pill as Tag made it, TagPad either side); the points come PointsGap after it,
        // and the pill grows to hold them with the same margin at its right.
        float had = pill.sizeDelta.x, wide = Mathf.Ceil(worth.rectTransform.sizeDelta.x);
        pill.sizeDelta = new Vector2(had + PointsGap + wide, pill.sizeDelta.y);
        Place(worth.rectTransform, had - TagPad + PointsGap, 0f, wide, pill.sizeDelta.y);
        return pill;
    }

    /// <summary>29 Nov 2026: a review's points as its pill says them after the verdict's word: "+2", "+1", "-1", "-2"; "" for
    /// "Fine" and for no review (worth nothing). ReputationRules.Points, signed as the day's total is.</summary>
    public static string VerdictPoints(Review review)
    {
        int points = ReputationRules.Points(review);
        return points == 0 ? "" : ReputationRecap.Signed(points);
    }

    /// <summary>29 Nov 2026: a review's whole tag as the player reads it: "Loved it +2", "Fine", "Never again -2".</summary>
    public static string VerdictTag(Review review)
    {
        string points = VerdictPoints(review);
        return points.Length == 0 ? VerdictWord(review) : VerdictWord(review) + " " + points;
    }

    /// <summary>29 Nov 2026: the name of the points' label inside a verdict's pill ("Verdict"), for the checks.</summary>
    public const string PointsName = "Points";
    const float PointsGap = 6f;   // between a verdict's word and its points
    const float TagPad = 7f;      // a tag's margin either side of its words (Tag: 14 in all)

    /// <summary>
    /// Under the café's stars: before the first star, the reputation it still needs ("3 to your first star"; playtest 4: "no
    /// stars yet" said nothing about what earns one); after it, how many ("1 star", "2 stars").
    /// </summary>
    public static string StarsLine(int stars, int reputation)
    {
        stars = Mathf.Clamp(stars, 0, ReputationRules.MaxStars);
        if (stars == 0) return $"{Mathf.Max(1, ReputationRules.NextThreshold(0) - Mathf.Max(0, reputation))} to your first star";
        return stars == 1 ? "1 star" : stars + " stars";
    }

    /// <summary>The same by day (the phone's Today), with today's reviews counted in as they will be at closing: "a new star
    /// at closing" once they reach the next one.</summary>
    public static string LiveStarsLine(ReputationLedger rep)
    {
        if (rep == null) return StarsLine(0, 0);
        int stars = Mathf.Clamp(rep.StarsEarned, 0, ReputationRules.MaxStars);
        int projected = Mathf.Max(0, rep.Settled ? rep.Reputation : rep.Reputation + rep.TodayChange);
        int next = ReputationRules.NextThreshold(stars);
        if (next >= 0 && !rep.Settled && projected >= next) return "a new star at closing";
        return StarsLine(stars, projected);
    }

    /// <summary>"$132 from your work · $10 from café guests" when the café's guests paid today; "" when they didn't.</summary>
    public static string TakingsSplit(int earned, int patronIncome) => TakingsSplit(earned, patronIncome, 0);

    /// <summary>
    /// 24 Oct 2026 (Days): with the thrift find's sale at closing, "$132 from your work · $10 from café guests · $55 from your
    /// finds" (the guests' part only when they paid); "" when neither the guests nor a find added anything.
    /// <paramref name="earned"/> is DayClock.Earned (the work and the guests), the finds apart from it.
    /// </summary>
    public static string TakingsSplit(int earned, int patronIncome, int finds)
    {
        if (patronIncome <= 0 && finds <= 0) return "";
        string split = $"${Mathf.Max(0, earned - Mathf.Max(0, patronIncome))} from your work";
        if (patronIncome > 0) split += $" · ${patronIncome} from café guests";
        if (finds > 0) split += $" · ${finds} from your finds";
        return split;
    }

    /// <summary>What the thrift find sold for at this closing (0 by day, or when none sold): ThriftShelf's record.</summary>
    static int FindsTonight(DayClock clock) => clock != null && clock.DayOver ? ThriftShelf.SoldFor(clock.Day) : 0;

    // 24 Oct 2026 (Days): Tonight's two thrift lines, under the takings' split: what sold (in the card's own colour, it is
    // money) and tomorrow's line (the quiet colour). Their words count against the budget like the split's.
    float ThriftLines(RectTransform card, DayClock clock, float cy)
    {
        TonightSold = clock != null && clock.DayOver ? ThriftShelf.SoldLine(clock.Day) : "";
        TonightTomorrow = clock != null ? TomorrowLine(clock.Day) : "";
        TonightSoldWords = TonightTomorrowWords = 0;
        float width = ContentWidth - 2f * CardPadX;
        if (TonightSold.Length > 0)
        {
            int before = TonightWords;
            TMP_Text sold = Counted(Words(card, TonightSold, CardPadX, cy + 6f, width, TypeBody, DarkText, style: FontStyles.Bold, rich: false));
            sold.name = "Thrift find sold";
            TonightSoldWords = TonightWords - before;
            cy = Bottom(sold.rectTransform);
        }
        if (TonightTomorrow.Length > 0)
        {
            int before = TonightWords;
            TMP_Text next = Counted(Words(card, TonightTomorrow, CardPadX, cy + 6f, width, TypeBody, DarkFaint, rich: false));
            next.name = "Tomorrow";
            TonightTomorrowWords = TonightWords - before;
            cy = Bottom(next.rectTransform);
        }
        return cy;
    }

    /// <summary>"Tomorrow: a full house, and a cracked screen." (the next day's DayDefinition.previewLine), or "" when it has none.</summary>
    public static string TomorrowLine(int today)
    {
        // 10 Nov 2026 (the spine): the evening the cart's deposit is saved, tomorrow is the café's (the button says so: the keys).
        if (Spine.KeysReady) return "Tomorrow: Ace's opens.";
        CustomerSpawner spawner = Downtime.Spawner;
        DayDefinition next = spawner != null ? spawner.AuthoredDay(today + 1) : null;
        string line = next != null ? (next.previewLine ?? "").Trim() : "";
        return line.Length == 0 ? "" : "Tomorrow: " + line;
    }

    // ------------------------------------------------------------------ Franchise

    // 2 Nov 2026 (his D11, after N053/N054: "I'm clueless what that part means"; "What is franchising, as someone who doesn't know
    // or is 12 or 13 or 14?"): the goal as a picture. Ace's café, the second Ace's greyed beside it, the five stars between them,
    // the one line, and the bar's numbers. Until 2 Nov it was the stars' names ("Open for business"), HQ's requests ("Reach 30
    // reputation for your second star · 22 to go", read as days, N053a) and what changed today (the lesson is Reviews' now).
    float BuildFranchise(float y)
    {
        y = AppHeader(y, house, AccentSoft, Accent, QuestsTitle, "");
        ReputationLedger rep = Ledger;
        // 10 Nov 2026 (the spine): the page is the Quests. In the café its first card is the goal's picture, the quests in play
        // under it; on the cart there are no stars to draw, so the quests alone. 16 Nov 2026: the picture is HQ's road (HqRoad):
        // San Francisco with its stars, Seattle next, two to come, HQ; the two cafés and the star bar under them went.
        if (Spine.InCafe)
        {
            if (rep == null) return MessageCard(y, "No word from HQ yet.");
            y = HqRoad(y, rep);
        }
        return BuildQuests(y);
    }

    // ------------------------------------------------------------------ the quests (10 Nov 2026, the spine: Quests, QuestHud)

    // THE QUESTS PAGE. His words (10 Nov): "the whole checkpoint or the building up to whatever you're currently working on".
    // Every quest in play is a card: its picture, its name (at most four words), who gave it or what it gets, how many of its
    // steps are in, and the steps themselves, each a tick, a picture, at most four words and its count on a thin gold bar. The
    // main quest first; the side quests under their heading. Read-only but for one button: the lease, at closing, once the five
    // stars are in and the till holds it (Spine.SignTheLease). PLACEHOLDER COPY and pictures (the icon sheet's own).

    /// <summary>How many quest cards the Quests page last drew (labs).</summary>
    public int QuestCardsShown { get; private set; }
    /// <summary>The key of the lease's button on the Quests page (labs press it by its key).</summary>
    public const string LeaseKey = "quest:lease";

    float BuildQuests(float y)
    {
        QuestCardsShown = 0;
        bool sides = false;
        foreach (Quest quest in Quests.InPlay())
        {
            if (quest.kind == QuestKind.Side && !sides)
            {
                sides = true;
                y = Section(y, "Side quests");
            }
            y = QuestCard(y, quest);
        }
        if (QuestCardsShown == 0) y = MessageCard(y, "Nothing to do yet.");
        return y;
    }

    float QuestCard(float y, Quest quest)
    {
        if (quest == null) return y;
        QuestCardsShown++;
        RectTransform card = CardBox("Quest: " + quest.id, y);
        const float pic = 52f, top = 12f;
        float x = CardPadX;
        Sprite drawn = NoteIcons.SpriteOf(quest.icon);
        if (drawn != null)
        {
            Picture(card, drawn, Color.white, x, top, pic, pic).preserveAspect = true;
            x += pic + 12f;
        }
        // 29 Nov 2026: under a made-up ledger (Preview) the star rungs follow that ledger (ShownDone); otherwise the quests' own record.
        int stepsIn = 0;
        QuestStep next = null;
        foreach (QuestStep step in quest.steps)
        {
            if (ShownDone(step)) stepsIn++;
            else if (next == null) next = step;
        }
        bool done = preview == null ? Quests.Done(quest) : stepsIn == quest.steps.Length;
        // How far along, at the right: "2 / 3", or Done in gold.
        RectTransform tag = Tag(card, done ? "Done" : stepsIn + " / " + quest.steps.Length, 0f, 0f, done ? GoldSoft : Track,
            done ? GoldInk : Soft, TypeLabel);
        float tagWidth = tag.sizeDelta.x;
        Place(tag, ContentWidth - CardPadX - tagWidth, top + 2f, tagWidth, tag.sizeDelta.y);
        tag.name = "Steps";
        float width = ContentWidth - x - CardPadX - tagWidth - 8f;
        TMP_Text title = Words(card, quest.title, x, top - 2f, width, TypeBody + 2f, Ink, style: FontStyles.Bold, rich: false);
        title.name = "Quest title";
        string line = quest.note.Length > 0 ? quest.note : quest.from.Length > 0 ? "From " + quest.from : quest.prize.Length > 0 ? "For " + LowerThe(quest.prize) : "";
        float bottom = Bottom(title.rectTransform);
        if (line.Length > 0) bottom = Bottom(Words(card, line, x, bottom - 2f, ContentWidth - x - CardPadX, TypeLabel, Soft, rich: false).rectTransform);
        float cy = Rule(card, Mathf.Max(bottom, top + pic) + 10f);
        foreach (QuestStep step in quest.steps) cy = QuestRow(card, step, step == next, cy);
        if (quest.id == Quests.SecondAces && next != null && next.id == Quests.StepLease) cy = LeaseButton(card, cy);
        return FinishCard(card, cy + 4f, y);
    }

    // "The keys to Ace's" reads "For the keys to Ace's" under a title; a name keeps its capital ("For Ace's Seattle").
    static string LowerThe(string prize) =>
        prize.StartsWith("The ", StringComparison.Ordinal) ? "the " + prize.Substring(4) : prize;

    // One step: its tick (gold once it is in), its picture, its words (bold while it is the next one), its count at the right,
    // and under a counted step still to do, its bar. 16 Nov 2026 (HQ's ladder): only the next step counts with a bar; a counted step
    // after it shows its target alone, softly ("200"), as the ladder's later rungs all count the same reputation, and three bars
    // saying "31" were the same number three times on one card.
    float QuestRow(RectTransform card, QuestStep step, bool next, float cy)
    {
        bool done = ShownDone(step);   // 29 Nov 2026: the quests' record, or a made-up ledger's stars for a star's rung
        const float disc = 26f, pic = 30f;
        Image mark = Picture(card, circle, done ? Gold : Track, CardPadX, cy + 3f, disc, disc);
        mark.name = done ? "Step done" : "Step to do";
        if (done) Picture((RectTransform)mark.transform, tick, Color.white, 5f, 5f, disc - 10f, disc - 10f);
        float x = CardPadX + disc + 10f;
        Sprite drawn = NoteIcons.SpriteOf(step.icon);
        if (drawn != null)
        {
            Picture(card, drawn, done ? new Color(1f, 1f, 1f, .55f) : Color.white, x, cy + 1f, pic, pic).preserveAspect = true;
            x += pic + 8f;
        }
        bool later = !done && !next;
        string counted = later ? Quests.TargetWords(step)
            : preview != null && StarOfRung(step) > 0 ? ShownCount(step, done) + " / " + step.target : Quests.CountWords(step);
        float countWidth = 0f;
        if (counted.Length > 0)
        {
            TMP_Text n = Words(card, counted, 0f, 0f, 0f, TypeLabel, done || later ? Soft : GoldText, wrap: false, style: later ? FontStyles.Normal : FontStyles.Bold, rich: false);
            n.name = "Step count";
            countWidth = n.rectTransform.sizeDelta.x;
            Place(n.rectTransform, ContentWidth - CardPadX - countWidth, cy + 3f, countWidth, n.rectTransform.sizeDelta.y);
        }
        TMP_Text words = Words(card, step.words, x, cy, ContentWidth - x - CardPadX - countWidth - 8f, TypeBody, done ? Soft : Ink,
            style: next ? FontStyles.Bold : FontStyles.Normal, rich: false);
        words.name = "Step";
        // 29 Nov 2026 (WHAT EACH STAR BRINGS): under a star rung's name, HQ's mark and what the star brings; the bar under both.
        float bottom = Mathf.Max(PrizeLine(card, step, done, x, Bottom(words.rectTransform)), cy + disc + 3f);
        if (!done && next && step.target > 1)
        {
            float barWidth = ContentWidth - x - CardPadX;
            Paint(Box("Step bar", card, x, bottom + 4f, barWidth, 8f), Track, 4f);
            float share = step.target > 0 ? Mathf.Clamp01(ShownCount(step, done) / (float)step.target) : 0f;
            if (share > 0f) Paint(Box("Step bar fill", card, x, bottom + 4f, Mathf.Max(8f, Mathf.Round(barWidth * share)), 8f), Gold, 4f);
            bottom += 14f;
        }
        return bottom + 10f;
    }

    // The lease: the café's one quest step that is a press. At closing with the five stars in and the till holding it, a gold
    // button; until then the same pill greyed, saying what is missing in two or three words (never "to go": he read Franchise's
    // old "22 to go" as days, N053).
    float LeaseButton(RectTransform card, float cy)
    {
        bool ready = Spine.LeaseReady && Kind == Mode.Recap;
        ReputationLedger rep = Ledger;
        int stars = rep != null ? rep.StarsEarned : 0;
        int till = ShopEconomy.Instance != null ? ShopEconomy.Instance.Money : 0;
        string label = ready ? "Sign · $" + Spine.Lease
            : stars < ReputationRules.MaxStars ? "Five stars first"
            : till < Spine.Lease ? "$" + (Spine.Lease - till) + " more"
            : "Sign at closing";
        const float height = 46f;
        RectTransform pill = Box("Sign the lease", card, CardPadX, cy, ContentWidth - 2f * CardPadX, height);
        Image face = Paint(pill, ready ? PriceOrange : ButtonOff, height / 2f);
        TMP_Text words = Words(pill, label, 0f, 0f, 0f, TypeBody, ready ? Color.white : OffInk, TextAlignmentOptions.Center, wrap: false,
            style: FontStyles.Bold, rich: false);
        Place(words.rectTransform, 0f, 0f, pill.sizeDelta.x, height);
        if (ready)
            Pressable(pill, face, LeaseKey, () =>
            {
                if (!Spine.SignTheLease()) return;
                Refresh();
                // (The café's own picture, in colour: the sheet's second café is the greyed one, "to come".)
                SpineCard.Show(NoteIcons.CafeAce, "Ace's " + Spine.NextCityName, "The lease is signed. To be continued.", 5f, null);
            }, dark: true);
        return cy + height + 8f;
    }

    // HQ'S ROAD (16 Nov 2026, the quest round; storyboard 1's map piece: "HQ's own map of its cafés ... Five stars light the next
    // stop. A picture you travel, not a car you drive"). Two Point Hospital's map, small: every place a picture on one road, the
    // one you are in with its stars under it, the next greyed until its stars are in, the ones after it a "?" and HQ at the end.
    // It takes the place of the two cafés with the five stars between them and the star bar under them (2 Nov, his D11): the
    // quest's card under it counts each star now (HQ's ladder), so the bar's numbers said the same thing twice on one page.
    // Words: the two cities' names and one line; the stars, the "?" and HQ are pictures.
    const float RoadHere = 112f, RoadNext = 72f, RoadFar = 50f, RoadHereColumn = 160f, RoadStar = 22f;

    float HqRoad(float y, ReputationLedger rep)
    {
        RectTransform card = CardBox("HQ's road", y);
        int stars = Mathf.Clamp(rep.StarsEarned, 0, ReputationRules.MaxStars);
        bool five = stars >= ReputationRules.MaxStars;
        const float top = 14f;
        float column = (ContentWidth - 2f * CardPadX - RoadHereColumn) / (RoadStops.Length - 1);   // the four stops after the first
        float hereX = CardPadX + RoadHereColumn / 2f, middle = top + RoadHere / 2f;
        float StopX(int i) => i == 0 ? hereX : CardPadX + RoadHereColumn + column * (i - .5f);

        // The road first, under the stops: a dash every 18 units from the first café's edge to HQ, gold as far as the next stop
        // once the five stars are in (they light it).
        float from = hereX + RoadHere / 2f + 4f, to = StopX(RoadStops.Length - 1);
        RectTransform road = Box("Road", card, from, middle - 2f, to - from, 4f);
        for (float x = 0f; x < road.sizeDelta.x; x += 18f)
            Paint(Box("Dash", road, x, 0f, Mathf.Min(10f, road.sizeDelta.x - x), 4f), five && from + x < StopX(1) ? Gold : StarToCome, 2f);

        // 1. The city the café is in: Ace's, in colour, the size of the road's "you are here".
        RectTransform here = CafePicture(card, false, false, hereX - RoadHere / 2f, top, RoadHere);
        here.name = RoadStopName(0, five);
        // 2. The next city: the second Ace's, greyed with its "2" until the stars are in, then in colour with a gold "2".
        RectTransform next = CafePicture(card, true, five, StopX(1) - RoadNext / 2f, middle - RoadNext / 2f, RoadNext);
        next.name = RoadStopName(1, five);
        // 3 and 4: still to come. 5: HQ, at the road's end.
        for (int i = 2; i < RoadStops.Length; i++)
        {
            bool hq = i == RoadStops.Length - 1;
            Image disc = Picture(card, circle, hq ? Ink : Track, StopX(i) - RoadFar / 2f, middle - RoadFar / 2f, RoadFar, RoadFar);
            disc.name = RoadStopName(i, five);
            TMP_Text mark = Words((RectTransform)disc.transform, RoadStops[i], 0f, 0f, 0f, hq ? TypeLabel : TypeBody, hq ? CardWhite : Soft,
                TextAlignmentOptions.Center, wrap: false, style: FontStyles.Bold, rich: false);
            Place(mark.rectTransform, 0f, 0f, RoadFar, RoadFar);
        }

        // The two cities' names, each under its picture.
        float named = top + RoadHere + 6f;
        TMP_Text city = Words(card, RoadStops[0], CardPadX, named, RoadHereColumn, TypeLabel, Ink, TextAlignmentOptions.Top,
            style: FontStyles.Bold, rich: false);
        city.name = "Road name 1";
        TMP_Text nextCity = Words(card, RoadStops[1], StopX(1) - column / 2f, middle + RoadNext / 2f + 6f, column, TypeLabel, five ? Ink : Soft,
            TextAlignmentOptions.Top, style: five ? FontStyles.Bold : FontStyles.Normal, rich: false);
        nextCity.name = "Road name 2";

        // The city's five stars under its name, the earned ones gold; "New star!" under them the day one lands.
        float starsY = Bottom(city.rectTransform) + 6f + (RoadStar + 6f) / 2f, pitch = RoadStar + 6f;
        for (int i = 0; i < ReputationRules.MaxStars; i++)
            StarMark(card, hereX + (i - (ReputationRules.MaxStars - 1) / 2f) * pitch, starsY, RoadStar, i < stars, "Road star " + (i + 1));
        float bottom = starsY + pitch / 2f;
        if (rep.EarnedStarToday)
        {
            RectTransform pill = Tag(card, "New star!", 0f, 0f, GoldSoft, GoldInk, TypeLabel);
            Place(pill, hereX - pill.sizeDelta.x / 2f, bottom + 6f, pill.sizeDelta.x, pill.sizeDelta.y);
            bottom = Bottom(pill);
        }
        bottom = Mathf.Max(bottom, Bottom(nextCity.rectTransform));

        // The one line: what the stars are for, then what they did.
        float cy = Rule(card, bottom + 12f);
        TMP_Text line = Words(card, five ? FranchiseDoneLine : FranchiseLine, CardPadX, cy, ContentWidth - 2f * CardPadX, TypeBody, Ink,
            TextAlignmentOptions.Top, style: FontStyles.Bold, rich: false);
        line.name = "The goal";
        return FinishCard(card, Bottom(line.rectTransform) + 14f, y);
    }

    // A café of the picture: Ace's (the sheet's cafe_ace) or the second one, greyed with its "2" (cafe_second) until it opens at
    // five stars, when it is Ace's café in colour with a gold "2" on it. Without the sheet, the phone's own house in a box.
    RectTransform CafePicture(RectTransform parent, bool second, bool open, float x, float y, float size)
    {
        string key = second && !open ? NoteIcons.CafeSecond : NoteIcons.CafeAce;
        Sprite drawn = NoteIcons.SpriteOf(key);
        RectTransform frame;
        if (drawn != null)
        {
            Image picture = Picture(parent, drawn, Color.white, x, y, size, size);
            picture.preserveAspect = true;
            frame = picture.rectTransform;
        }
        else
        {
            frame = Box("Café", parent, x, y, size, size);
            Paint(frame, second && !open ? Track : AccentSoft, 18f);
            Picture(frame, house, second && !open ? StarToCome : Accent, size * .2f, size * .18f, size * .6f, size * .6f);
        }
        frame.name = second ? "Second café" + (open ? " (open)" : " (to come)") : "Ace's café";
        if (!second || (drawn != null && !open)) return frame;   // the sheet's second café wears its own "2"
        // The phone's own "2": a gold disc on the top right.
        Image disc = Picture(frame, circle, Gold, size - 40f, 2f, 36f, 36f);
        TMP_Text two = Words((RectTransform)disc.transform, "2", 0f, 0f, 36f, TypeTitle * .8f, Ink, TextAlignmentOptions.Center, wrap: false,
            style: FontStyles.Bold, rich: false);
        Place(two.rectTransform, 0f, 0f, 36f, 36f);
        return frame;
    }

    // ------------------------------------------------------------------ Shop

    // THE SHOP AS TILES (7 Nov 2026; his 6 Nov: "Shop... I would prefer it to look like an actual shopping screen with apps, with
    // icons. The whole premise of phone, it should be less words and more pictures"; "mostly all cool UIs are just pictures, really
    // big pictures with words. And the less explaining or the less handholding we do, the more the players like it"; his N3 a, the
    // mock he chose). A grid, three to a row: For Tomorrow (the thrift find, the sleeve of cups, the bag of beans) and Upgrades (the
    // six, in the catalogue's order). Each tile is a picture on a soft panel, a name of one to three words, one quiet line (what the
    // find sells for, how many cups or beans are left, an upgrade's levels as dots) and its price, which is the button, with the
    // keys the rows had ("thrift", "restock:cups", "restock:beans", "upgrade:<asset>"), greyed with a little shake out of reach. The
    // till is a green chip by the title. A low pack wears the Shop's "!" (as the bar's Shop tile does), so the badge points at the
    // thing to buy. Buying works as it always did: only at closing, and saved at once. Gone with the rows (about 150 words to about
    // 40: ShopWords): YOUR CAFÉ (the Café tile is on every page), the find's sentence and its line of why ("sells $110" over its
    // price says why, in numbers), the cups' and beans' rows, "Packs go on the back shelf.", the low-stock box, the upgrades'
    // sentences and "Lv.", and the pointer line.

    /// <summary>7 Nov 2026: the most words the Shop's page may show, its tiles' prices and the till's chip counted (RecapPhoneCheck
    /// counts them as drawn): "less words and more pictures" as a number. The rows had about 150. 29 Nov 2026: the header's one
    /// line for the tile pointed at (ShopSaysName, at most ShopSaysWords) is apart from it.</summary>
    public const int ShopWords = 45;
    /// <summary>An upgrade at its last level: its price says so (7 Nov 2026: in title case; it was "MAX").</summary>
    public const string MaxWord = "Max";
    /// <summary>Today's thrift find, still on the shelf (no find offered for tomorrow until it sells): its tile's line and pill.</summary>
    public const string FindWaitsLine = "on your shelf", FindWaitsPrice = "Tomorrow";

    /// <summary>7 Nov 2026: the Shop's tiles as last built, in order, by their keys ("thrift", "restock:cups", "restock:beans",
    /// "upgrade:Upgrade_MagneticDriver", ...), three to a row.</summary>
    public IReadOnlyList<string> ShopTileKeys => shopTiles;
    readonly List<string> shopTiles = new List<string>(9);

    const float ShopGap = 8f, ShopPanel = 68f /* 29 Nov 2026: 70 to 68, the header's line's room */, ShopArt = 60f, ShopPrice = 36f;
    static float ShopTileWidth => (ContentWidth - 2f * ShopGap) / 3f;   // 180: three to a row

    // One tile's makings (ShopTile draws it): what its price's key buys, its words, its picture (the sheet's, else the phone's own
    // glyph), its levels (an upgrade's dots; none for the rest, which have a line), and its badge.
    struct ShopItem
    {
        public string key, name, line, price, picture, badge, says;   // says (29 Nov 2026): what it does, for the header's line
        public Sprite glyph;
        public Color glyphTint, panel, lineInk;
        public int levels, owned;
        public bool enabled;
        public UnityAction buy;
    }

    float BuildShop(float y)
    {
        ShopInventory stock = ShopInventory.Instance;
        ShopEconomy till = ShopEconomy.Instance;
        UpgradeManager upgrades = UpgradeManager.Instance;
        shopTiles.Clear();
        shopLines.Clear();
        shopInReach.Clear();
        int money = till != null ? Mathf.Max(0, till.Money) : 0;
        y = AppHeader(y, bag, ShopSoft, Green, "Shop", "", till != null ? "$" + money : "");
        y = ShopLineRoom(y);   // 29 Nov 2026 (WHAT IT DOES): the header's line, empty until a tile is pointed at

        // For tomorrow: the thrift find first (24 Oct 2026, Days: one at a time, his p2: bought at closing, fixed the next day,
        // sold at closing), then the packs (2 Nov 2026, N056), the bag last: the pad's way up from the bar ends on the bag (a drink
        // takes a bean as it takes a cup; the beans' bag is the dearer).
        var tomorrow = new List<ShopItem>(3);
        ThriftShelf shelf = ThriftShelf.Instance;
        if (shelf != null && DayClock.Instance != null && DayClock.Instance.DayOver)
        {
            if (shelf.TomorrowsOffer(out ThriftShelf.Offer find)) tomorrow.Add(FindTile(find, money));
            else if (shelf.Find != null) tomorrow.Add(WaitingFindTile(shelf.Thing));
        }
        if (stock != null) foreach (ShopInventory.Pack pack in Packs) tomorrow.Add(PackTile(stock, pack, money));
        if (tomorrow.Count > 0)
        {
            y = Section(y, "For Tomorrow");
            y = ShopRow(y, tomorrow);
        }

        if (upgrades != null && upgrades.Catalogue != null)
        {
            var row = new List<ShopItem>(3);
            bool headed = false;
            foreach (UpgradeDefinition def in upgrades.Catalogue)
            {
                if (def == null) continue;
                if (!headed)
                {
                    y = Section(y, "Upgrades");
                    headed = true;
                }
                row.Add(UpgradeTile(upgrades, def));
                if (row.Count < 3) continue;
                y = ShopRow(y, row);
                row.Clear();
            }
            if (row.Count > 0) y = ShopRow(y, row);
        }
        WriteShopLine();   // the tiles' lines are known now: after a buy the header holds the line it held
        return y;
    }

    // WHAT IT DOES (29 Nov 2026, the phone says it; the reviewer's item 3: "The Shop's six upgrades say a name, dots and a price,
    // never what they do"; his 1 Nov N106: "I don't understand why we're doing this. And I would love for it to be explained why
    // we do certain things."). Each upgrade's asset has carried its one line since the old shop (UpgradeDefinition.description:
    // "Screws come out faster."); the tiles of 7 Nov dropped it with the rows' other words. It is back as ONE line on the page at
    // a time, in the header's subtitle, which was empty: the line of the tile the pad's ring is on, or (with the mouse) under the
    // pointer, anywhere on the tile; nothing while nothing is pointed at, and after a buy the same line in the same place (the
    // ring stays on the tile, and so does the pointer). So the page stays pictures, and the player can still ask any tile what it
    // gives before paying. A pack and the find keep the lines on their own tiles and say nothing here.
    //   * A PRICE OUT OF REACH CAN BE READ ON A PAD (GreyedCanBeRead). Until now the D-pad skipped a greyed price, so on a pad
    //     only the upgrades he could already afford could ever be pointed at, and a tile just bought (its next level out of
    //     reach) lost the ring to Close up. Now the ring goes to every price, the grid keeps its columns (up and down stay under
    //     each other), and A on a greyed one does what a click on it always did: a little shake, no sound, nothing bought.
    //   * NO ROOM TAKEN. The line sits in the gap the header's icon already left over the first heading (about 31 units; a line
    //     is about 29), and each tile's picture panel is 2 units shorter (68, was 70; three rows), so the page is no longer than
    //     it was and the last row's prices still show before any scroll.
    // Each line is six words or fewer (ShopSaysWords: the house's rule for one line), trimmed in the three assets that ran over;
    // PLACEHOLDER COPY, his sister's to write (the assets' description field; the asset names, the save's identity, are untouched).

    /// <summary>29 Nov 2026: the most words an upgrade's line in the Shop's header may have (the house's six for one line).</summary>
    public const int ShopSaysWords = WordBudget.DayNowLine;
    /// <summary>29 Nov 2026: the name of the Shop header's line, for the checks (apart from ShopWords: one line, at most ShopSaysWords).</summary>
    public const string ShopSaysName = "What it does";
    /// <summary>29 Nov 2026: what the Shop's header says now ("" while nothing is pointed at), and whose line it is (a tile's key).</summary>
    public string ShopSays => shopLine != null ? shopLine.text : "";
    public string ShopSaysKey => shopSaid;
    /// <summary>29 Nov 2026: the line the tile with this key says when it is pointed at ("" for a tile with none: a pack, the find).</summary>
    public string ShopLineOf(string key) => key != null && shopLines.TryGetValue(key, out string says) ? says : "";
    /// <summary>29 Nov 2026: the price with this key can be paid now (its pill orange; greyed and shaking otherwise). A greyed price
    /// is still a button a pad can stand on (GreyedCanBeRead), so the checks ask this, not Button.interactable.</summary>
    public bool PriceInReach(string key) => key != null && shopInReach.Contains(key);

    // A greyed price can be stood on with a pad and pointed at (its tile says what it does); A or a click shakes it. The call to
    // overrule: false, and a pad skips greyed prices as it did until 29 Nov 2026 (their lines then can't be read on a pad).
    static readonly bool GreyedCanBeRead = true;

    // The header's line, under the title: a box one line tall and as wide as the title's, whatever it says later, so nothing on
    // the page moves as the line changes. y is where the header ended; returns where the page goes on (the same, or just under
    // the line where a font's lines are taller than the gap).
    float ShopLineRoom(float y)
    {
        if (headerName == null) return y;
        RectTransform title = headerName.rectTransform;
        float x = title.anchoredPosition.x, top = Bottom(title) - 3f;
        TMP_Text line = Words(content, "Xg", x, top, 0f, TypeBody, Ink, wrap: false, rich: false);   // measured as a line with a tall and a deep letter
        line.name = ShopSaysName;
        float height = line.rectTransform.sizeDelta.y;
        Place(line.rectTransform, x, top, title.sizeDelta.x, height);
        line.text = "";
        shopLine = line;
        return Mathf.Max(y, top + height + 2f);
    }

    // Every frame the phone is up: whose line the Shop's header holds. On a pad, the tile the ring is on (its price is the
    // button); with the mouse, the tile under the pointer. A key with no line (a pack, the bar, Close up) is nothing.
    void SayShopLine()
    {
        if (shopLine == null) return;
        string key = PadInput.UsingPad ? SelectedKey() ?? "" : shopHover;
        if (key.Length > 0 && !shopLines.ContainsKey(key)) key = "";
        if (key == shopSaid) return;
        shopSaid = key;
        WriteShopLine();
    }

    void WriteShopLine()
    {
        if (shopLine == null) return;
        shopLine.text = shopSaid.Length > 0 && shopLines.TryGetValue(shopSaid, out string says) ? says : "";
    }

    // Tomorrow's thrift find: its device's picture (the tickets' item_*), "Thrift watch", what it sells for in green, and its price
    // ("$35", "Free"; "Bought" once it is). The line is why it's worth it, in numbers (it was a sentence and a line of why).
    ShopItem FindTile(ThriftShelf.Offer find, int money) => new ShopItem
    {
        key = "thrift", name = "Thrift " + find.thing, picture = NoteIcons.ForDevice(find.thing), glyph = tick, glyphTint = Green,
        panel = GoldSoft, line = "sells $" + find.sale, lineInk = GreenText,
        price = find.bought ? "Bought" : find.buy > 0 ? "$" + find.buy : "Free",
        enabled = !find.bought && money >= find.buy, buy = BuyThriftFind,
    };

    // Today's find still on the shelf (it waits for tomorrow; nothing new is offered until it sells): the same tile, saying so, its
    // pill greyed (nothing to buy).
    ShopItem WaitingFindTile(string thing) => new ShopItem
    {
        key = "thrift", name = "Thrift " + thing, picture = NoteIcons.ForDevice(thing), glyph = tick, glyphTint = Green,
        panel = GoldSoft, line = FindWaitsLine, lineInk = Soft, price = FindWaitsPrice, enabled = false,
    };

    // A pack (2 Nov 2026, N056: two things you'd buy): named by its size ("20 cups", "1 kg beans"; Bulk Restock's bigger), how many
    // the café has left (red when low), its price; the low one wears the Shop's "!".
    // 7 Nov 2026 (Round 5, Builder T; his D14 A, "the Shop says the same two numbers"; N156: "it says that we have 30 cups and 29,
    // but they still say that we're out"): what's left is the stock's two numbers, the HUD chip's own, "Machine 2" over "Shelf 27"
    // (ShopInventory.StockLines: two lines, the tile being 180 px wide), never their sum.
    ShopItem PackTile(ShopInventory stock, ShopInventory.Pack pack, int money)
    {
        bool cups = pack == ShopInventory.Pack.Cups;
        int cost = stock.PackCost(pack);
        bool low = cups ? stock.CupsLow : stock.BeansLow;
        ShopInventory.Pack bought = pack;
        return new ShopItem
        {
            key = PackKey(pack), name = stock.PackShortName(pack), picture = NoteIcons.ForPack(pack), glyph = cups ? cupBody : bean,
            glyphTint = cups ? Accent : Hex(0x6b3f1f), panel = IconBox, line = stock.StockLines(pack), lineInk = low ? RedText : Soft,
            badge = low ? "!" : "", price = "$" + cost, enabled = money >= cost, buy = () => BuyPack(bought),
        };
    }

    // An upgrade: its picture by what it does (NoteIcons.ForUpgrade), its name ("Magnetic Driver"), a dot for each level, gold
    // for those bought, and the next level's price ("Max" at the last).
    ShopItem UpgradeTile(UpgradeManager upgrades, UpgradeDefinition def)
    {
        int level = upgrades.LevelOf(def);
        UpgradeDefinition bought = def;
        return new ShopItem
        {
            key = "upgrade:" + def.name, name = def.upgradeName, picture = NoteIcons.ForUpgrade(def.type), glyph = gear, glyphTint = Green,
            panel = ShopSoft, levels = Mathf.Max(1, def.MaxLevel), owned = Mathf.Clamp(level, 0, def.MaxLevel),
            price = upgrades.IsMaxed(def) ? MaxWord : "$" + def.CostAt(level), enabled = upgrades.CanAfford(def), buy = () => BuyUpgrade(bought),
            says = (def.description ?? "").Trim(),   // 29 Nov 2026: what it does, in the header while the tile is pointed at
        };
    }

    // A row of up to three tiles, left to right: one row for the pad (left and right along its prices; up and down keep the column,
    // WireNavigation). Returns where the next goes.
    float ShopRow(float y, List<ShopItem> items)
    {
        float height = 0f, width = ShopTileWidth;
        for (int i = 0; i < items.Count; i++)
        {
            sameRow = i > 0;
            height = Mathf.Max(height, ShopTile(Pad + i * (width + ShopGap), y, items[i]));
            sameRow = false;
        }
        return y + height + CardGap;
    }

    // One thing to buy as a tile: a white card with its faint shadow, its picture on a soft panel, its name (22 px bold), one quiet
    // line or its levels as dots, and its price under them, centred: the button. A badge on its corner when it asks for something.
    // Returns its height.
    float ShopTile(float x, float y, ShopItem item)
    {
        float width = ShopTileWidth;
        RectTransform shadow = Box("Shadow", content, x, y + 1.5f, width, 10f);
        Paint(shadow, new Color(0f, 0f, 0f, .06f), 18f);
        RectTransform card = Box("Shop tile: " + item.key, content, x, y, width, 10f);
        // 29 Nov 2026: a tile with a line to say hears the pointer anywhere on it (TileHover); a drag or the wheel over it still
        // scrolls the page (the tile takes neither), and its price is still the only thing on it that can be pressed.
        bool speaks = !string.IsNullOrEmpty(item.says);
        Paint(card, CardWhite, 18f, hits: speaks);
        if (speaks)
        {
            shopLines[item.key] = item.says;
            var hover = card.gameObject.AddComponent<TileHover>();
            hover.phone = this;
            hover.key = item.key;
        }
        if (item.enabled) shopInReach.Add(item.key);
        RectTransform panel = Box("Panel", card, 8f, 8f, width - 16f, ShopPanel);
        Paint(panel, item.panel, 13f);
        ShopPicture(panel, item, (width - 16f - ShopArt) / 2f, (ShopPanel - ShopArt) / 2f);
        float cy = 8f + ShopPanel + 4f;
        TMP_Text name = Words(card, item.name, 0f, cy, 0f, TypeLabel, Ink, TextAlignmentOptions.Top, wrap: false, style: FontStyles.Bold, rich: false);
        name.name = "Name";
        Place(name.rectTransform, 0f, cy, width, name.rectTransform.sizeDelta.y);
        cy = Bottom(name.rectTransform);
        if (item.levels > 0 && string.IsNullOrEmpty(item.line)) cy = LevelDots(card, width, cy, item.levels, item.owned, name.rectTransform.sizeDelta.y);
        else
        {
            TMP_Text line = Words(card, item.line ?? "", 0f, cy, 0f, TypeLabel, item.lineInk, TextAlignmentOptions.Top, wrap: false,
                style: FontStyles.Bold, rich: false);
            line.name = "Line";
            Place(line.rectTransform, 0f, cy, width, line.rectTransform.sizeDelta.y);
            cy = Bottom(line.rectTransform);
        }
        PricePill(card, item.price, width / 2f, cy + 4f, item.key, item.buy, item.enabled);
        float height = cy + 4f + ShopPrice + 8f;
        if (!string.IsNullOrEmpty(item.badge)) CornerBadge(card, width - 12f, 10f, item.badge, Red);
        card.sizeDelta = new Vector2(width, height);
        shadow.sizeDelta = new Vector2(width, height);
        shopTiles.Add(item.key);
        return height;
    }

    // A tile's picture: the sheet's (a pack's, an upgrade's, the find's device), else the phone's own glyph in a colour.
    void ShopPicture(RectTransform panel, ShopItem item, float x, float y)
    {
        Sprite drawn = NoteIcons.SpriteOf(item.picture);
        if (drawn != null)
        {
            Image picture = Picture(panel, drawn, Color.white, x, y, ShopArt, ShopArt);
            picture.preserveAspect = true;
            picture.name = "Picture - " + item.picture;
            return;
        }
        Picture(panel, item.glyph != null ? item.glyph : bag, item.glyphTint, x + ShopArt * .2f, y + ShopArt * .2f, ShopArt * .6f, ShopArt * .6f)
            .name = "Picture - " + item.picture;
    }

    // An upgrade's levels as dots, centred under its name, in a line's height: gold with a deeper gold edge for each level bought,
    // white with a warm grey edge for each still to buy.
    float LevelDots(RectTransform card, float width, float y, int levels, int owned, float lineHeight)
    {
        const float dot = 14f, gap = 8f;
        float total = levels * dot + (levels - 1) * gap, x = (width - total) / 2f, top = y + (lineHeight - dot) / 2f;
        for (int i = 0; i < levels; i++)
        {
            bool have = i < owned;
            Image edge = Picture(card, circle, have ? GoldInk : LevelToCome, x + i * (dot + gap), top, dot, dot);
            edge.name = have ? "Level bought" : "Level to come";
            Picture((RectTransform)edge.transform, circle, have ? Gold : CardWhite, 2f, 2f, dot - 4f, dot - 4f);
        }
        return y + lineHeight;
    }

    // A tile's price as its button, centred on centreX: the price's deeper orange with white words (4.6:1), greyed out of reach
    // (OffInk on ButtonOff, 5.5:1) with a little shake when clicked. 29 Nov 2026: a pad lands on a greyed one too (so its tile can
    // say what it does: GreyedCanBeRead), and A shakes it as a click does; until then a pad never landed on one.
    Button PricePill(RectTransform parent, string label, float centreX, float top, string key, UnityAction press, bool enabled)
    {
        RectTransform rect = Box("Button: " + key, parent, 0f, top, 10f, ShopPrice);
        Image face = Paint(rect, enabled ? PriceOrange : ButtonOff, ShopPrice / 2f);
        TMP_Text words = Words(rect, label, 0f, 0f, 0f, TypeLabel, enabled ? Color.white : OffInk, TextAlignmentOptions.Center, wrap: false,
            style: FontStyles.Bold, rich: false);
        float width = Mathf.Max(Mathf.Ceil(words.rectTransform.sizeDelta.x) + 30f, 76f);
        Place(rect, centreX - width / 2f, top, width, ShopPrice);
        Place(words.rectTransform, 0f, 0f, width, ShopPrice);
        bool read = !enabled && GreyedCanBeRead;
        Button button = Pressable(rect, face, key, press, dark: false, outOfReach: read);
        if (!enabled && !read)
        {
            button.interactable = false;
            rect.gameObject.AddComponent<Nudge>().phone = this;
        }
        return button;
    }

    // A badge centred on (cx, cy) of its parent: a pill in its colour inside an ink rim (the sheet's look), its mark white: the
    // bar's tiles' and the Shop's ("!", a count, or a star).
    RectTransform CornerBadge(RectTransform parent, float cx, float cy, string mark, Color colour)
    {
        bool starred = mark == StarBadge;
        float height = BadgeSize + 2f * BadgeRim, width = starred ? height : Mathf.Max(height, 14f + 11.5f * mark.Length + 2f * BadgeRim);
        RectTransform badge = Box("Badge", parent, cx - width / 2f, cy - height / 2f, width, height);
        Paint(badge, Ink, height / 2f);
        RectTransform inner = Box("Inside", badge, BadgeRim, BadgeRim, width - 2f * BadgeRim, BadgeSize);
        Paint(inner, colour, BadgeSize / 2f);
        if (starred)
        {
            Picture(inner, star, Color.white, (width - 2f * BadgeRim - 17f) / 2f, (BadgeSize - 17f) / 2f, 17f, 17f).name = "Star";
            return badge;
        }
        TMP_Text count = Words(inner, mark, 0f, 0f, 0f, TypeBadge, Color.white, TextAlignmentOptions.Center, wrap: false,
            style: FontStyles.Bold, rich: false);
        Place(count.rectTransform, 0f, 0f, width - 2f * BadgeRim, BadgeSize);
        return badge;
    }

    // Day 1's evening and nothing bought yet: the Café tile's "!" (24 Oct 2026, Furniture: it was YOUR CAFÉ's line and the Shop's
    // badge until 2 Nov; YOUR CAFÉ left the Shop on 7 Nov 2026, the Café tile being on every page).
    static bool FirstTableWaiting()
    {
        CafeLayout layout = CafeLayout.Instance;
        DayClock clock = DayClock.Instance;
        if (layout == null || clock == null || clock.Day > 1 || ArrangeMode.Instance == null) return false;
        foreach (PlacedPiece p in layout.Pieces) if (p != null && !p.FromScene) return false;
        return true;
    }

    // 29 Nov 2026 (the phone says it). THE CAFÉ CAN GROW: after Day 1 (whose "!" is the free first table's: FirstTableWaiting), a
    // dust sheet still lies (Quests.Sheets: the side quest "Under the sheets" counts the same) and the till holds the price of
    // the cheapest piece WITH SEATS on sale tonight (CheapestPieceTonight; the lead's call that night: "the badge means the café
    // can grow, and growth is seats", so the $35 plant doesn't raise it). Until 29 Nov the tile's "!" was Day 1's alone, so from Day 2
    // nothing pointed at Arrange, however many sheets lay and whatever the till held. No rule of the game changes: the badge
    // only says what the game already knows.
    static bool CafeCanGrow()
    {
        CafeLayout layout = CafeLayout.Instance;
        DayClock clock = DayClock.Instance;
        ShopEconomy till = ShopEconomy.Instance;
        if (layout == null || clock == null || till == null || ArrangeMode.Instance == null) return false;
        if (clock.Day <= FurnitureRules.FreeTableDay) return false;   // Day 1 keeps its own rule
        Quests.Sheets(out int lying, out _);
        if (lying <= 0) return false;
        int cheapest = CheapestPieceTonight();
        return cheapest >= 0 && till.Money >= cheapest;
    }

    /// <summary>29 Nov 2026: what the cheapest piece of furniture with seats on sale tonight costs (CafeLayout.ForSale,
    /// FurnitureRules.PriceToday: the prices Arrange charges; a plant, a rug or a lamp seats nobody and isn't counted); -1 when
    /// none is on sale or there is no café layout. Public for the checks.</summary>
    public static int CheapestPieceTonight()
    {
        CafeLayout layout = CafeLayout.Instance;
        FurnitureCatalogue catalogue = layout != null ? layout.Catalogue : null;
        if (catalogue == null || catalogue.kinds == null) return -1;
        int cheapest = -1;
        foreach (FurnitureDefinition kind in catalogue.kinds)
        {
            if (kind == null || kind.seats <= 0 || !layout.ForSale(kind)) continue;   // growth is seats
            int price = FurnitureRules.PriceToday(kind);
            if (cheapest < 0 || price < cheapest) cheapest = price;
        }
        return cheapest;
    }

    // The Café's chair (the bar's tile before the sheet has it, a money tile's fallback): made with the phone's other glyphs.
    Sprite chair;

    // ---------- 2 Nov 2026 (Round 2): the packs ----------

    static readonly ShopInventory.Pack[] Packs = { ShopInventory.Pack.Cups, ShopInventory.Pack.Beans };

    /// <summary>A pack's button key: "restock:cups", "restock:beans".</summary>
    public static string PackKey(ShopInventory.Pack pack) => pack == ShopInventory.Pack.Cups ? "restock:cups" : "restock:beans";

    void BuyPack(ShopInventory.Pack pack)
    {
        if (ShopInventory.TryBuyPack(pack)) Sfx.Play2D("phone.tap");
        RebuildNow();
    }

    // 24 Oct 2026 (Days): tomorrow's thrift find (ThriftShelf), saved with the next checkpoint (Open Tomorrow).
    void BuyThriftFind()
    {
        ThriftShelf shelf = ThriftShelf.Instance;
        if (shelf != null && shelf.TryBuyTomorrow()) Sfx.Play2D("phone.tap");
        RebuildNow();
    }

    void BuyUpgrade(UpgradeDefinition def)
    {
        if (UpgradeShopUI.TryBuy(def)) Sfx.Play2D("phone.tap");
        // 29 Nov 2026: bought with the mouse on its own tile: that place holds its line through the page's rebuild (TileHover).
        string key = def != null ? "upgrade:" + def.name : "";
        shopHeld = !PadInput.UsingPad && key.Length > 0 && shopHover == key ? key : "";
        RebuildNow();
    }

    // ------------------------------------------------------------------ Notes

    float BuildNotes(float y)
    {
        // 7 Nov 2026 (N5): at night the pause phone opens here, and its first card is the task (TaskCard; nothing by day: Today has it).
        if (Kind == Mode.NightPause) y = TaskCard(y);
        y = AppHeader(y, note, NotesSoft, NotesInk, "Notes", "Press a name for everything.");
        Notebook book = Book;
        List<NotebookPerson> people = NotebookRecap.People(book);
        PeopleListed = people.Count;
        if (people.Count == 0) return MessageCard(y, "Nothing written down yet.");
        int day = Today;
        foreach (NotebookPerson person in people)
            y = person.who == OpenPerson ? PersonCard(y, person, book, day) : PersonRow(y, person, book, day);
        return y;
    }

    void TogglePerson(string who)
    {
        OpenPerson = OpenPerson == who ? "" : who ?? "";   // the row's press has tapped already (Pressed)
        unfoldedPerson = "";                               // a person opens folded: three, and today's
        RebuildNow();
    }

    // "4 more": the folded facts too (2 Nov 2026), until the person is closed.
    void Unfold(string who)
    {
        unfoldedPerson = who ?? "";   // its press has tapped already (Pressed)
        RebuildNow();
    }

    /// <summary>2 Nov 2026 (N155): one line of a person's facts as Notes shows it: the fact (a twin's surer half), whether it is
    /// new today (either twin learned today), and whether it is folded behind "N more".</summary>
    public sealed class NoteLine
    {
        public NotebookFactData fact;
        public bool fresh, folded;
    }

    /// <summary>At most this many of a person's facts show when Notes opens on them; today's always do (his D6: "three facts shown").</summary>
    public const int NotesShown = 3;
    /// <summary>A fact learned today, after its line in Notes (7 Nov 2026: in title case; it was "NEW").</summary>
    public const string NewWord = "New";

    // The kinds in the order a person's facts are grouped (the plan's "where, when, what they own, what they said", then who they
    // are to someone and Ace's own secrets); a fact with no kind (an old save's) is what was said, as its chip says (NoteIcons).
    static readonly string[] KindOrder =
    {
        Notebook.Kinds.Address, Notebook.Kinds.Schedule, Notebook.Kinds.Possession, Notebook.Kinds.Claim,
        Notebook.Kinds.Relationship, Notebook.Kinds.Secret
    };

    static int KindRank(string kind)
    {
        int at = Array.IndexOf(KindOrder, kind ?? "");
        return at >= 0 ? at : Array.IndexOf(KindOrder, Notebook.Kinds.Claim);
    }

    /// <summary>
    /// 2 Nov 2026 (his N155, "this is just word vomit... I'm not reading all this as a player"; his D6, "Notes grouped and folded,
    /// three facts shown"): <paramref name="person"/>'s facts as Notes shows them on <paramref name="day"/>. A fact that has
    /// lapsed is left out ("Family reunion tomorrow" once her photo is back: NotebookEntries.Lapsed); a fact said twice shows
    /// once, the surer of the two (NotebookEntries.Twin and Keep); the rest by kind (KindOrder: where they live first), newest
    /// first within a kind. The first NotesShown are shown, and today's wherever they fall; the rest are folded. Public for the
    /// checks; <paramref name="book"/> answers which facts the notebook knows (for a lapse's ending).
    /// </summary>
    public static List<NoteLine> NotesOf(NotebookPerson person, Notebook book, int day)
    {
        var lines = new List<NoteLine>();
        if (person == null) return lines;
        Func<string, bool> knows = book != null ? (Func<string, bool>)book.Knows : null;
        var order = new Dictionary<NotebookFactData, int>();   // the order Ace learned them in (the notebook's), for ties
        if (book != null)
            for (int i = 0; i < book.Facts.Count; i++)
                if (book.Facts[i] != null) order[book.Facts[i]] = i;
        var kept = new List<NoteLine>();
        foreach (NotebookFactData fact in person.facts)
        {
            if (fact == null || NotebookEntries.Lapsed(fact, day, knows)) continue;
            string twin = NotebookEntries.Twin(fact.id);
            NoteLine pair = twin.Length > 0 ? kept.Find(l => l.fact.id == twin) : null;
            if (pair != null)
            {
                pair.fresh |= fact.day == day;
                pair.fact = NotebookEntries.Keep(pair.fact, fact);
                continue;
            }
            kept.Add(new NoteLine { fact = fact, fresh = fact.day == day });
        }
        int Learned(NotebookFactData f) => order.TryGetValue(f, out int at) ? at : 0;
        kept.Sort((a, b) =>
        {
            int byKind = KindRank(a.fact.kind).CompareTo(KindRank(b.fact.kind));
            if (byKind != 0) return byKind;
            int byDay = b.fact.day.CompareTo(a.fact.day);   // newest first
            return byDay != 0 ? byDay : Learned(b.fact).CompareTo(Learned(a.fact));
        });
        for (int i = 0; i < kept.Count; i++) kept[i].folded = i >= NotesShown && !kept[i].fresh;
        lines.AddRange(kept);
        return lines;
    }

    /// <summary>2 Nov 2026: the one fact on a person's row in Notes: their newest of today's, else their newest, of the facts Notes
    /// would show (nothing lapsed, a twin once); null for none.</summary>
    public static NotebookFactData NotesRowFact(NotebookPerson person, Notebook book, int day)
    {
        NotebookFactData latest = null, today = null;
        foreach (NoteLine line in NotesOf(person, book, day))
        {
            NotebookFactData fact = line.fact;
            if (latest == null || fact.day > latest.day) latest = fact;
            if (line.fresh && (today == null || fact.day > today.day)) today = fact;
        }
        return today ?? latest;
    }

    // One person, one line: the avatar, the name and how much is new, the latest thing known (today's if there is one),
    // in his hand for his pages. The whole row is the button that opens them.
    float PersonRow(float y, NotebookPerson person, Notebook book, int day)
    {
        RectTransform card = CardBox("Person", y);
        // Who it is, as a picture (23 Oct 2026, the notebook's pictures, NotePhotos): Grace, the Officer, the man at the bins;
        // other regulars keep their lettered disc.
        string pictureKey = NoteSubjects.KeyOfPerson(person.who);
        if (pictureKey != NoteSubjects.Someone) NotePhotos.Thumb(card, pictureKey, CardPadX, 12f, 36f);
        else Avatar(card, CardPadX, 12f, 36f, person.name);
        float x = CardPadX + 48f, width = ContentWidth - x - CardPadX - 18f;
        TMP_Text name = Words(card, person.name, x, 11f, 0f, TypeBody, Ink, wrap: false, style: FontStyles.Bold, rich: false);
        int fresh = FreshLines(person, book, day);
        if (fresh > 0) Tag(card, fresh + " new", x + name.rectTransform.sizeDelta.x + 8f, 11f + name.rectTransform.sizeDelta.y / 2f, AccentSoft, Accent);
        float bottom = Bottom(name.rectTransform);
        NotebookFactData fact = NotesRowFact(person, book, day);
        if (fact != null)
        {
            bool his = fact.source == Notebook.Sources.Inherited;
            bottom = Bottom(Words(card, "<noparse>" + NotebookRecap.Sentence(fact.text) + "</noparse>", x, bottom + 1f, width, TypeBody, Soft,
                style: his ? FontStyles.Italic : FontStyles.Normal).rectTransform);
        }
        float height = Mathf.Max(12f + 36f, bottom) + 12f;
        TMP_Text chevron = Words(card, "›", 0f, 0f, 0f, 24f, Soft, wrap: false, rich: false);
        Place(chevron.rectTransform, ContentWidth - CardPadX - chevron.rectTransform.sizeDelta.x + 2f, height / 2f - chevron.rectTransform.sizeDelta.y / 2f,
            chevron.rectTransform.sizeDelta.x, chevron.rectTransform.sizeDelta.y);
        string who = person.who;
        Pressable(card, card.GetComponent<Image>(), "person:" + who, () => TogglePerson(who), dark: false);
        return FinishCard(card, height, y);
    }

    // How many of a person's lines are new today, as Notes shows them (a twin heard again today is one line).
    static int FreshLines(NotebookPerson person, Notebook book, int day)
    {
        int n = 0;
        foreach (NoteLine line in NotesOf(person, book, day)) if (line.fresh) n++;
        return n;
    }

    // One person, open (2 Nov 2026): an avatar, the name (and how much is new today), then their facts as NotesOf orders them,
    // each with its kind's chip (the night page's mark: where, when, what they own, what was said, who to, a secret; his pages on
    // his paper), today's marked NEW; three shown, and "N more" for the rest (its own button: the rest, in their places). The
    // card is the button that closes it again.
    float PersonCard(float y, NotebookPerson person, Notebook book, int day)
    {
        RectTransform card = CardBox("Person", y);
        string pictureKey = NoteSubjects.KeyOfPerson(person.who);   // as on the row (23 Oct 2026)
        if (pictureKey != NoteSubjects.Someone) NotePhotos.Thumb(card, pictureKey, CardPadX, 14f, 40f);
        else Avatar(card, CardPadX, 14f, 40f, person.name);
        float x = CardPadX + 52f;
        TMP_Text name = Words(card, person.name, x, 0f, 0f, TypeBody, Ink, wrap: false, style: FontStyles.Bold, rich: false);
        Vector2 nameSize = name.rectTransform.sizeDelta;
        Place(name.rectTransform, x, 34f - nameSize.y / 2f, nameSize.x, nameSize.y);
        List<NoteLine> lines = NotesOf(person, book, day);
        int fresh = 0, folded = 0;
        foreach (NoteLine line in lines)
        {
            if (line.fresh) fresh++;
            if (line.folded) folded++;
        }
        if (fresh > 0) Tag(card, fresh + " new", x + nameSize.x + 8f, 34f, AccentSoft, Accent);
        TMP_Text chevron = Words(card, "×", 0f, 0f, 0f, 22f, Soft, wrap: false, rich: false);
        Place(chevron.rectTransform, ContentWidth - CardPadX - chevron.rectTransform.sizeDelta.x + 2f, 34f - chevron.rectTransform.sizeDelta.y / 2f + 4f,
            chevron.rectTransform.sizeDelta.x, chevron.rectTransform.sizeDelta.y);
        float cy = 14f + 40f + 4f;
        bool unfolded = unfoldedPerson == person.who;
        const float chipSize = 28f;
        float textX = CardPadX + chipSize + 10f, width = ContentWidth - textX - CardPadX;
        int drawn = 0;
        foreach (NoteLine entry in lines)
        {
            if (entry.folded && !unfolded) continue;
            NotebookFactData fact = entry.fact;
            if (drawn++ > 0) cy = Rule(card, cy - 3f) - 3f;
            string text = "<noparse>" + NotebookRecap.Sentence(fact.text) + "</noparse>";
            string sure = NotebookRecap.Sureness(fact, day);
            if (sure.Length > 0) text += $" <color={FaintHex}>({sure})</color>";
            // 7 Nov 2026: "New" in title case, at 22 px (92% of 24: the round's floor; it was "NEW" at 85%, 20 px).
            if (entry.fresh) text += $"  <color={AccentHex}><size=92%><b>{NewWord}</b></size></color>";
            TMP_Text line = Words(card, text, textX, cy, width, TypeBody, Ink,
                style: fact.source == Notebook.Sources.Inherited ? FontStyles.Italic : FontStyles.Normal);
            line.name = "Fact";
            KindChip(card, fact, CardPadX, cy, chipSize);
            cy = Mathf.Max(Bottom(line.rectTransform), cy + chipSize) + 10f;
        }
        string who = person.who;
        Pressable(card, card.GetComponent<Image>(), "person:" + who, () => TogglePerson(who), dark: false);
        if (folded > 0 && !unfolded)
        {
            // The rest, behind one press: "4 more" (words that say what the press does), the pad's next stop after the card.
            RectTransform more = Box("Button: fold:" + who, card, CardPadX, cy - 2f, ContentWidth - 2f * CardPadX, 46f);
            Image face = Paint(more, ButtonOff, 14f);
            TMP_Text words = Words(more, $"{folded} more", 0f, 0f, 0f, TypeBody, Soft, TextAlignmentOptions.Center, wrap: false,
                style: FontStyles.Bold, rich: false);
            Place(words.rectTransform, 0f, 0f, ContentWidth - 2f * CardPadX, 46f);
            Pressable(more, face, "fold:" + who, () => Unfold(who), dark: false);
            cy += 46f + 10f;
        }
        return FinishCard(card, cy + 2f, y);
    }

    // A fact's kind chip, the night page's (NoteIcons.ForFact: where, owns, when, said, who, secret; his pages on his paper), as
    // the line's bullet; without the sheet, the accent's dot where the chip would be.
    void KindChip(RectTransform card, NotebookFactData fact, float x, float y, float size)
    {
        string chip = NoteIcons.ForFact(fact);
        Sprite drawn = NoteIcons.SpriteOf(chip);
        if (drawn != null)
        {
            Image picture = Picture(card, drawn, Color.white, x, y, size, size);
            picture.preserveAspect = true;
            picture.name = "Kind - " + chip;
        }
        else Picture(card, circle, Accent, x + (size - 7f) / 2f, y + 10.5f, 7f, 7f).name = "Kind - " + chip;
    }

    // ------------------------------------------------------------------ Start is the task (7 Nov 2026, N5)

    // START IS THE TASK (7 Nov 2026; his N5 on Night 1: "The notebook itself should be like an objective. Every game, just so you
    // don't feel lost, gives you an objective... I'm gonna press start to see on the objective what my current task is"; his pick a,
    // "Start's first card is the task, by day and at night"). The pause phone's first card says the Now line's task, big, with its
    // icon: the same words and the same chip the line showed the moment Start was pressed (PausePhone reads them, since the line
    // hides while the phone is up), by day before the money and at night over Notes. In the Now line's look: the dark plate, a gold
    // bar down its left, the line's words in bold; "Now" over them in gold, so the card says what it is. Nothing when the line said
    // nothing (no made-up task).
    float TaskCard(float y)
    {
        if (taskWords.Length == 0) return y;
        RectTransform card = Box("Task", content, Pad, y, ContentWidth, 10f);
        Paint(card, Ink, 18f);
        float x = CardPadX + 10f;
        TMP_Text kicker = Words(card, TaskKicker, x, 13f, ContentWidth - x - CardPadX, TypeLabel, Gold, style: FontStyles.Bold, rich: false);
        float top = Bottom(kicker.rectTransform) + 4f;
        Sprite chip = NoteIcons.SpriteOf(taskIcon);
        const float chipSize = 48f;
        float wordsX = x;
        if (chip != null)
        {
            Image picture = Picture(card, chip, Color.white, x, top, chipSize, chipSize);
            picture.preserveAspect = true;
            picture.name = "Task chip - " + taskIcon;
            wordsX = x + chipSize + 12f;
        }
        // Rich text on: the line's button icons draw as the line drew them (a sprite tag each).
        TMP_Text words = Words(card, taskWords, wordsX, top, ContentWidth - wordsX - CardPadX, TypeTask, DarkText, style: FontStyles.Bold);
        words.name = "Task words";
        float bottom = Mathf.Max(Bottom(words.rectTransform), chip != null ? top + chipSize : 0f);
        // A single line beside the chip sits on its middle.
        if (chip != null && words.rectTransform.sizeDelta.y < chipSize)
            Lower(words.rectTransform, (chipSize - words.rectTransform.sizeDelta.y) / 2f);
        RectTransform edge = Box("Edge", card, 9f, 14f, 5f, bottom - 14f + 4f);
        Paint(edge, Gold, 2.5f);
        card.sizeDelta = new Vector2(ContentWidth, bottom + 16f);
        return y + card.sizeDelta.y + CardGap;
    }

    /// <summary>7 Nov 2026 (N5): the word over the task on the pause phone's first card (what the Now line is to the HUD).</summary>
    public const string TaskKicker = "Now";

    // Moves a placed box down its parent (Place's y grows downward; its anchored y the other way).
    static void Lower(RectTransform rect, float by) => rect.anchoredPosition -= new Vector2(0f, by);

    // ------------------------------------------------------------------ Today (the phone by day)

    // Today so far: the dark card; then, once there are any, the reviews' bars and every review as it came in, newest
    // first. Before the first one the dark card says so in one line (it used to be said three times, with five empty bars).
    float BuildToday(float y)
    {
        y = TaskCard(y);   // 7 Nov 2026 (N5): Start's first card is the task, before the money
        y = LiveCard(y);
        // 10 Nov 2026 (the spine): on the cart the day so far is the money and the quest (nobody reviews a cart).
        if (Spine.OnCart)
        {
            ReviewCardsShown = 0;
            QuestCardsShown = 0;
            return QuestCard(y, Quests.Main);
        }
        ReputationLedger rep = Ledger;
        IReadOnlyList<ReviewCard> cards = rep != null ? rep.TodayCards : null;
        ReviewCardsShown = 0;
        if (cards == null || cards.Count == 0) return y;
        // (16 Nov 2026, hole B6: the dark card above says "N reviews so far · +R reputation" once there are any.)
        y = SummaryCard(y, rep, countSaidAbove: rep.ReviewCount > 0);
        for (int i = cards.Count - 1; i >= 0; i--)
        {
            y = ReviewCardView(y, cards[i]);
            ReviewCardsShown++;
        }
        return y;
    }

    // 2 Nov 2026 (Round 2, builder W's request; the plan's "one money object with one meaning": the jar read $201 at night and $0
    // the next morning, F0858 / F1060): the phone by day says the money as the HUD's jar does, the till big and "today +$X" under
    // it, with no second till row. These are W's words, PausePhone.TillFigure and PausePhone.TodayLine (HudMoney.TodayWords) on
    // r2-W, written out here the same so this branch compiles without W's; after the merge each can read W's (one line apiece).
    // W's PauseCheck holds the card to W's words.
    // Merged 2 Nov: the pause phone's words for the one money object (W), so the HUD and the phone can't drift apart.
    static string LiveTill => PausePhone.TillFigure;
    static string LiveToday => PausePhone.TodayLine;

    // The day so far on the dark card: the till big with today's line under it (the HUD's jar's words, since 2 Nov 2026; until then
    // today's takings big and the till in a row of its own), the café's stars as they stand, what Ace's work earned apart from the
    // guests, and the reviews so far (the time is the status bar's).
    float LiveCard(float y)
    {
        DayClock clock = DayClock.Instance;
        ReputationLedger rep = Ledger;
        RectTransform card = Box("Today so far", content, Pad, y, ContentWidth, 10f);
        Paint(card, Ink, 18f);
        float right = ContentWidth - CardPadX, width = ContentWidth - 2f * CardPadX;
        string when = clock != null ? Kicker(clock.Day) : "Today";   // the time is the status bar's, just above
        TMP_Text kicker = Words(card, when, CardPadX, 14f, width, TypeLabel, DarkFaint, style: FontStyles.Bold, rich: false);
        float top = Bottom(kicker.rectTransform) + 6f;
        TMP_Text money = Words(card, LiveTill, CardPadX, top, 0f, 40f, DarkText, wrap: false, style: FontStyles.Bold, rich: false);
        TMP_Text label = Words(card, LiveToday, CardPadX, Bottom(money.rectTransform) - 2f, 300f, TypeBody, DarkFaint, rich: false);

        // 10 Nov 2026 (the spine): the cart's card is the till and today's line: no stars and no reviews there.
        if (Spine.OnCart)
        {
            card.sizeDelta = new Vector2(ContentWidth, Bottom(label.rectTransform) + 14f);
            return y + card.sizeDelta.y + CardGap;
        }
        const float starSize = 20f, starGap = 3f;
        float starsWidth = 5f * starSize + 4f * starGap;
        int stars = rep != null ? Mathf.Clamp(rep.StarsEarned, 0, ReputationRules.MaxStars) : 0;
        Stars(card, right - starsWidth, top + 8f, starSize, starGap, stars, dark: true);
        TMP_Text count = Words(card, LiveStarsLine(rep), 0f, 0f, 0f, TypeBody, DarkFaint, wrap: false, rich: false);
        Vector2 countSize = count.rectTransform.sizeDelta;
        Place(count.rectTransform, right - countSize.x, top + 8f + starSize + 7f, countSize.x, countSize.y);

        float cy = Mathf.Max(Bottom(label.rectTransform), Bottom(count.rectTransform)) + 12f;
        // What the player's own work earned, apart from the café's guests (they pay at the tables without a pop now).
        string split = clock != null ? TakingsSplit(clock.Earned, clock.PatronIncome) : "";
        if (split.Length > 0) cy = Bottom(Words(card, split, CardPadX, cy - 6f, width, TypeBody, DarkFaint, rich: false).rectTransform) + 12f;
        Paint(Box("Rule", card, CardPadX, cy, width, 1f), DarkLine, 0f);
        cy += 10f;
        // (2 Nov 2026: no "In the till" row: the till is the big figure now.)
        int n = rep != null ? rep.ReviewCount : 0;
        string reviews = n == 0 ? "No reviews yet: they come in as people leave."
            : $"{n} review{(n == 1 ? "" : "s")} so far  ·  {ReputationRecap.Signed(rep.TodayChange)} reputation";
        cy = Bottom(Words(card, reviews, CardPadX, cy, width, TypeBody, DarkFaint, rich: false).rectTransform);
        card.sizeDelta = new Vector2(ContentWidth, cy + 14f);
        return y + card.sizeDelta.y + CardGap;
    }

    // ------------------------------------------------------------------ Settings (the phone by day and at night)

    // Sound, controls, the display, accessibility and the game, each kept as it changes (GameSettings); back to defaults; then Quit.
    // 16 NOV 2026 (his note of 15 Nov: "the settings tab should show and work settings that most games tend to have"; the review of
    // twelve hits on PCGamingWiki in claude/six-answers-2026-11-16.md): the usual groups, the most used first. The sound and the
    // controls are what a player reaches for in the middle of a day; the display is set once; then accessibility and the game's own.
    // "Picture" became Display (the window, its size, the frame rate and the field of view joined the quality and the UI size),
    // "Reading" Accessibility, "Mornings" Game. PLACEHOLDER COPY throughout (his sister's words come later).
    float BuildSettings(float y)
    {
        y = AppHeader(y, gear, SettingsSoft, SettingsInk, "Settings", "Kept for next time.");

        y = Section(y, "Sound");   // 7 Nov 2026: the sections in title case (no label in capitals)
        RectTransform sound = CardBox("Sound", y);
        float cy = 12f;
        cy = SliderRow(sound, cy, "Everything", GameSettings.Master, 0f, 1f, Percent, v => GameSettings.Master = v, "master");
        cy = Rule(sound, cy);
        cy = SliderRow(sound, cy, "Music", GameSettings.Music, 0f, 1f, Percent, v => GameSettings.Music = v, "music");
        cy = Rule(sound, cy);
        cy = SliderRow(sound, cy, "Effects", GameSettings.Effects, 0f, 1f, Percent, v => GameSettings.Effects = v, "effects");
        // 16 Nov 2026: the beds under everything (the café's room, the street, the night) on their own slider, and what the game does
        // while another window is in front (on: it waits, silent, as 7 of 11 hits fall silent; Stardew Valley's own switch).
        cy = Rule(sound, cy);
        cy = SliderRow(sound, cy, "Ambience", GameSettings.Ambience, 0f, 1f, Percent, v => GameSettings.Ambience = v, "ambience");
        cy = Rule(sound, cy);
        cy = SwitchRow(sound, cy, "Pause in the background", "When you click away, the game waits, quiet, until you're back.",
            GameSettings.PauseInBackground, () => Flip(() => GameSettings.PauseInBackground = !GameSettings.PauseInBackground), "pauseaway");
        y = FinishCard(sound, cy + 2f, y);

        y = Section(y, "Controls");
        RectTransform controls = CardBox("Controls", y);
        cy = 12f;
        cy = SliderRow(controls, cy, "Look sensitivity", GameSettings.LookScale, GameSettings.LookMin, GameSettings.LookMax, Times,
            v => GameSettings.LookScale = v, "look");
        cy = Rule(controls, cy);
        cy = SliderRow(controls, cy, "Pad look speed", GameSettings.PadLookScale, GameSettings.PadLookMin, GameSettings.PadLookMax, Times,
            v => GameSettings.PadLookScale = v, "padlook");
        cy = Rule(controls, cy);
        cy = SwitchRow(controls, cy, "Invert Y", "Looking up and down, turned over.", GameSettings.InvertY,
            () => Flip(() => GameSettings.InvertY = !GameSettings.InvertY), "invert");
        cy = Rule(controls, cy);
        // Light, Strong or Off (23 Oct 2026, his note: "helpful, but not so overpowering that it's like fighting me"): Light is the
        // default and what "on" was before; Strong the 7 Oct numbers without the fighting (AimAssist). PLACEHOLDER COPY.
        cy = ChoiceRow(controls, cy, "Aim help", "On a pad: the view slows and settles on things. Strong pulls harder.",
            AimHelpWords, GameSettings.AimLevel.ToString(), "aimhelp", word => GameSettings.AimLevel = AimLevelOf(word));
        cy = Rule(controls, cy);
        cy = SwitchRow(controls, cy, "Movement help", "On a pad: walking straightens along the café.", GameSettings.MovementHelp,
            () => Flip(() => GameSettings.MovementHelp = !GameSettings.MovementHelp), "movehelp");
        // At the bench only (12 Oct, his 1b: "i want the rotating and just the controls overall to be simple"), for players who
        // expect the right stick to turn things; off by default, since the right stick aims everywhere else. PLACEHOLDER COPY.
        cy = Rule(controls, cy);
        cy = SwitchRow(controls, cy, "Swap the sticks at the bench", "Left stick moves your hand, right stick turns the device.",
            GameSettings.SwapBenchSticks, () => Flip(() => GameSettings.SwapBenchSticks = !GameSettings.SwapBenchSticks), "swapsticks");
        // Pad rumble at the bench (14 Oct, Systems' decision 13: "feel the impact"); on by default. Since 23 Oct the phone's presses
        // rumble too (Pressed), and its line says so (the integrator's yes to builder J's question). PLACEHOLDER COPY.
        cy = Rule(controls, cy);
        cy = SwitchRow(controls, cy, "Vibration", "On a pad: the bench's tools and the phone's buttons rumble.", GameSettings.Vibration,
            () => Flip(() => GameSettings.Vibration = !GameSettings.Vibration), "vibration");
        y = FinishCard(controls, cy + 2f, y);

        // 16 Nov 2026: the display, as most PC games have it (the review: a window in 12 of 12, borderless in 9, a resolution in 12, a
        // V-sync choice in 7 and 3 more always on, a field of view in all 3 first-person ones). The window and its size act in a
        // built game only; in the editor their line says so. Then the quality and the HUD's size as before (15 Nov 2026: Stardew
        // Valley's UI scale is the pattern; Large is the size it was), and the walking view's field of view.
        y = Section(y, "Display");
        RectTransform display = CardBox("Display", y);
        string editorOnly = Application.isEditor ? "In the built game: the editor keeps its own window." : null;
        cy = ChoiceRow(display, 12f, "Window", editorOnly ?? "The whole screen, or a window beside your others.", WindowWords,
            WindowWordOf(GameSettings.Window), "window", word => GameSettings.Window = WindowOf(word));
        cy = Rule(display, cy);
        Vector2Int[] sizes = GameSettings.ResolutionChoices();
        int sizeAt = Array.IndexOf(sizes, GameSettings.Resolution);
        cy = StepperRow(display, cy, "Resolution", editorOnly ?? "Your screen's own is the sharpest.", GameSettings.SizeWords(GameSettings.Resolution),
            "resolution", sizeAt <= 0, sizeAt < 0 || sizeAt >= sizes.Length - 1, StepResolution);
        cy = Rule(display, cy);
        int rateAt = Array.IndexOf(FrameRates, GameSettings.FrameRate);
        cy = StepperRow(display, cy, "Frame rate", "V-sync keeps to your screen. A lower cap runs cooler on a laptop.",
            GameSettings.FrameRateWords(GameSettings.FrameRate), "framerate", rateAt <= 0, rateAt >= FrameRates.Length - 1, StepFrameRate);
        cy = Rule(display, cy);
        cy = QualityRow(display, cy);
        cy = Rule(display, cy);
        cy = ChoiceRow(display, cy, "UI size", "The clock, the money, tickets and what people say. Large is the size it was.",
            UiSizeWords, GameSettings.UiSize.ToString(), "uisize", word => GameSettings.UiSize = UiSizeOf(word));
        cy = Rule(display, cy);
        cy = SliderRow(display, cy, "Field of view", GameSettings.FieldOfView, GameSettings.FieldOfViewMin, GameSettings.FieldOfViewMax,
            GameSettings.Degrees, v => GameSettings.FieldOfView = v, "fov");
        y = FinishCard(display, cy + 2f, y);

        // 7 Nov 2026 (Round 5, his D8 A: "a dyslexia-friendly text toggle in Settings (font and spacing)", Overcooked! All You Can Eat's
        // own): the dialogue in the reading set (UiSkin.Reading). 16 Nov 2026: under Accessibility, the name games give it, its line
        // saying who it is for (he had not known why it was there).
        y = Section(y, "Accessibility");
        RectTransform access = CardBox("Accessibility", y);
        cy = SwitchRow(access, 12f, "Dyslexia-friendly text",
            "For dyslexic readers: what people say in a plainer font, with more room between letters, words and lines.",
            GameSettings.DyslexiaText, () => Flip(() => GameSettings.DyslexiaText = !GameSettings.DyslexiaText), "dyslexia");
        y = FinishCard(access, cy + 2f, y);

        // The morning's few seconds of the café waking up (12 Oct, his 6: every day, skippable, with Short and Off here). 16 Nov 2026:
        // under Game, the game's own rhythm.
        y = Section(y, "Game");
        RectTransform game = CardBox("Game", y);
        cy = ChoiceRow(game, 12f, "The morning", "A few seconds of the café waking up, every day. Short: just the title.",
            MorningWords, GameSettings.DayIntro.ToString(), "morning", word => GameSettings.DayIntro = MorningOf(word));
        y = FinishCard(game, cy + 2f, y);

        // 16 Nov 2026: every setting on the page as the game came, the first press asking again (as Quit does).
        y = DefaultsCard(y);

        // 7 Nov 2026 (his N005 at the title: "why can I quit from the settings?"): over the start screen there is no Leaving card;
        // the title's own Quit is a row under Credits (SettingsOnly). By day and at night it stays the phone's last row.
        if (SettingsOnly && Kind != Mode.Recap) return y;
        y = Section(y, "Leaving");
        return QuitCard(y);
    }

    // 16 Nov 2026: the window's two choices in the row's order, and their words on the pills.
    static readonly WindowChoice[] Windows = { WindowChoice.FullScreen, WindowChoice.Windowed };
    static readonly string[] WindowWords = { "Full screen", "Windowed" };

    static string WindowWordOf(WindowChoice choice) => WindowWords[Mathf.Max(0, Array.IndexOf(Windows, choice))];

    static WindowChoice WindowOf(string word)
    {
        int at = Array.IndexOf(WindowWords, word);
        return at >= 0 ? Windows[at] : WindowChoice.FullScreen;
    }

    // 16 Nov 2026: the frame rates in the stepper's order: V-sync (the default) first, then the caps, then none.
    static readonly FrameRateChoice[] FrameRates =
        { FrameRateChoice.VSync, FrameRateChoice.Thirty, FrameRateChoice.Sixty, FrameRateChoice.OneTwenty, FrameRateChoice.Unlimited };

    void StepResolution(int by)
    {
        Vector2Int[] sizes = GameSettings.ResolutionChoices();
        if (sizes.Length == 0) return;
        int at = Array.IndexOf(sizes, GameSettings.Resolution);
        int next = Mathf.Clamp((at < 0 ? sizes.Length - 1 : at) + by, 0, sizes.Length - 1);
        if (next != at) GameSettings.Resolution = sizes[next];
    }

    void StepFrameRate(int by)
    {
        int at = Mathf.Max(0, Array.IndexOf(FrameRates, GameSettings.FrameRate));
        int next = Mathf.Clamp(at + by, 0, FrameRates.Length - 1);
        if (next != at) GameSettings.FrameRate = FrameRates[next];
    }

    // The morning's three ways in the row's order (the setting's own), and their words on the pills: Full, Short, Off.
    static readonly DayIntroMode[] Mornings = { DayIntroMode.Full, DayIntroMode.Short, DayIntroMode.Off };
    static readonly string[] MorningWords = Array.ConvertAll(Mornings, mode => mode.ToString());

    static DayIntroMode MorningOf(string word)
    {
        int at = Array.IndexOf(MorningWords, word);
        return at >= 0 ? Mornings[at] : DayIntroMode.Full;
    }

    // The HUD's three sizes in the row's order (15 Nov 2026), and their words on the pills: Small, Medium, Large.
    static readonly UiSizeMode[] UiSizes = { UiSizeMode.Small, UiSizeMode.Medium, UiSizeMode.Large };
    static readonly string[] UiSizeWords = Array.ConvertAll(UiSizes, size => size.ToString());

    static UiSizeMode UiSizeOf(string word)
    {
        int at = Array.IndexOf(UiSizeWords, word);
        return at >= 0 ? UiSizes[at] : UiSizeMode.Medium;
    }

    // The aim help's three settings in the row's order (23 Oct 2026), and their words on the pills: Light, Strong, Off.
    static readonly AimHelpLevel[] AimLevels = { AimHelpLevel.Light, AimHelpLevel.Strong, AimHelpLevel.Off };
    static readonly string[] AimHelpWords = Array.ConvertAll(AimLevels, level => level.ToString());

    static AimHelpLevel AimLevelOf(string word)
    {
        int at = Array.IndexOf(AimHelpWords, word);
        return at >= 0 ? AimLevels[at] : AimHelpLevel.Light;
    }

    static string Percent(float v) => Mathf.RoundToInt(v * 100f) + "%";
    static string Times(float v) => v.ToString("0.0") + "x";

    void Flip(Action change)
    {
        change();
        quitArmed = resetArmed = false;   // the press has tapped already (Pressed)
        RebuildNow();
    }

    // A name and its value on one line, the slider under them: drag it, click along it, or with a pad select it and
    // press the D-pad left and right (a tenth of the way a press).
    float SliderRow(RectTransform card, float cy, string label, float value, float min, float max, Func<float, string> format,
                    Action<float> set, string key)
    {
        float width = ContentWidth - 2f * CardPadX;
        TMP_Text name = Words(card, label, CardPadX, cy, width * .7f, TypeBody, Ink, style: FontStyles.Bold, rich: false);
        TMP_Text shown = Words(card, format(value), CardPadX, cy, width, TypeBody, Soft, TextAlignmentOptions.TopRight, rich: false);
        float top = Bottom(name.rectTransform) + 6f;

        const float height = 30f, knob = 26f, trackHeight = 8f;
        RectTransform rect = Box("Slider: " + key, card, CardPadX, top, width, height);
        Paint(rect, new Color(1f, 1f, 1f, 0f), 0f, hits: true);   // the whole strip takes the pointer
        Paint(Box("Track", rect, 0f, (height - trackHeight) / 2f, width, trackHeight), Track, trackHeight / 2f);
        RectTransform fillArea = Box("Fill area", rect, 0f, (height - trackHeight) / 2f, width, trackHeight);
        RectTransform fill = Box("Fill", fillArea, 0f, 0f, 0f, trackHeight);
        Paint(fill, Green, trackHeight / 2f);
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = new Vector2(0f, 1f);
        fill.pivot = new Vector2(.5f, .5f);
        fill.offsetMin = fill.offsetMax = Vector2.zero;
        // The Slider stretches its handle over the handle area's height (it sets the handle's anchors to (v, 0)-(v, 1)), so
        // the area is a line along the track's middle and the knob's own size is all of its height: a round knob, not a
        // tall one reaching up into the label.
        RectTransform handleArea = Box("Handle area", rect, knob / 2f, height / 2f, width - knob, 0f);
        RectTransform handle = Box("Handle", handleArea, 0f, 0f, knob, knob);
        handle.anchorMin = new Vector2(0f, 0f);
        handle.anchorMax = new Vector2(0f, 1f);
        handle.pivot = new Vector2(.5f, .5f);
        handle.anchoredPosition = Vector2.zero;
        handle.sizeDelta = new Vector2(knob, knob);
        Image face = handle.gameObject.AddComponent<Image>();
        face.sprite = circle;
        face.color = Color.white;
        var lift = handle.gameObject.AddComponent<Shadow>();
        lift.effectColor = new Color(0f, 0f, 0f, .28f);
        lift.effectDistance = new Vector2(0f, -2f);
        var edge = handle.gameObject.AddComponent<Outline>();
        edge.effectColor = new Color(0f, 0f, 0f, .12f);
        edge.effectDistance = new Vector2(1f, -1f);

        var slider = rect.gameObject.AddComponent<Slider>();
        slider.fillRect = fill;
        slider.handleRect = handle;
        slider.targetGraphic = face;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = min;
        slider.maxValue = max;
        slider.wholeNumbers = false;
        slider.SetValueWithoutNotify(Mathf.Clamp(value, min, max));
        ColorBlock colours = slider.colors;
        colours.normalColor = Color.white;
        colours.highlightedColor = new Color(.94f, .94f, .94f, 1f);
        colours.pressedColor = new Color(.86f, .86f, .86f, 1f);
        colours.selectedColor = Color.white;   // the gold ring shows a pad's selection
        colours.disabledColor = Color.white;   // as the buttons': the knob doesn't grey as the phone drops away (PutAway, 23 Oct)
        colours.colorMultiplier = 1f;
        colours.fadeDuration = .06f;
        slider.colors = colours;
        slider.navigation = new Navigation { mode = Navigation.Mode.None };   // wired after each build
        slider.onValueChanged.AddListener(v =>
        {
            set(v);
            quitArmed = resetArmed = false;
            shown.text = format(v);
            KnobFollows(slider);   // the knob glides after the value (23 Oct): a D-pad step, a click along it; not a mouse drag
        });
        sliderKeys[slider] = key;
        knobs.Add(new Knob { slider = slider, handle = handle, fill = fill, drag = rect.gameObject.AddComponent<KnobDrag>(),
                             shown = slider.normalizedValue });
        AddNav(slider);
        return top + height + 10f;
    }

    // A name (and a line saying what it does) with a switch on the right: green and knob right when on.
    float SwitchRow(RectTransform card, float cy, string label, string detail, bool on, UnityAction flip, string key)
    {
        float width = ContentWidth - 2f * CardPadX, textWidth = width - 70f;
        TMP_Text name = Words(card, label, CardPadX, cy, textWidth, TypeBody, Ink, style: FontStyles.Bold, rich: false);
        float bottom = Bottom(name.rectTransform);
        if (!string.IsNullOrEmpty(detail))
            bottom = Bottom(Words(card, detail, CardPadX, bottom + 1f, textWidth, TypeBody, Soft, rich: false).rectTransform);
        const float w = 52f, h = 30f;
        float mid = (cy + bottom) / 2f;
        RectTransform toggle = Box("Button: " + key, card, CardPadX + width - w, mid - h / 2f, w, h);
        Image track = Paint(toggle, on ? Green : ButtonOff, h / 2f);
        RectTransform knob = Box("Knob", toggle, on ? w - h + 3f : 3f, 3f, h - 6f, h - 6f);
        Image dot = Paint(knob, Color.white, (h - 6f) / 2f);
        var lift = dot.gameObject.AddComponent<Shadow>();
        lift.effectColor = new Color(0f, 0f, 0f, .25f);
        lift.effectDistance = new Vector2(0f, -1.5f);
        Pressable(toggle, track, key, flip, dark: on);
        // Just flipped (23 Oct): the knob slides across from the side it was on as the track's colour turns (the press's tap is the
        // click). Timed from the press, so a second build straight after carries on where it was.
        if (key == pressKey && Now() - pressAt < KnobSeconds)
        {
            float there = on ? w - h + 3f : 3f, was = on ? 3f : w - h + 3f;
            motions.MoveX(knob, was, there, pressAt, KnobSeconds, UiTween.Ease.OutBack);
            motions.Colour(track, on ? ButtonOff : Green, on ? Green : ButtonOff, pressAt, KnobSeconds, UiTween.Ease.OutCubic);
        }
        return Mathf.Max(bottom, mid + h / 2f) + 10f;
    }

    // Low, Medium and High side by side; the one in force in green.
    float QualityRow(RectTransform card, float cy) =>
        ChoiceRow(card, cy, "Quality", "Lower runs smoother on a laptop.", QualityPreset.Names, GameSettings.Quality, "quality",
            level => GameSettings.Quality = level);

    // A name, a line saying what it does, and its choices side by side as pills, the one in force in green: one row for the
    // D-pad (left and right along it; up and down to the rows above and under, like any row), so a pad reaches the morning
    // the way it reaches the picture. A press sets it and builds the app again (Flip), the pad keeping its place. Each pill's
    // key is "<key>:<choice>" ("quality:Medium", "morning:Short").
    float ChoiceRow(RectTransform card, float cy, string label, string detail, string[] choices, string current, string key,
                    Action<string> choose)
    {
        float width = ContentWidth - 2f * CardPadX;
        TMP_Text name = Words(card, label, CardPadX, cy, width, TypeBody, Ink, style: FontStyles.Bold, rich: false);
        float top = Bottom(name.rectTransform) + 2f;
        top = Bottom(Words(card, detail, CardPadX, top, width, TypeBody, Soft, rich: false).rectTransform) + 9f;
        const float gap = 8f, height = 46f;   // 26 Oct 2026 (Readability): 38 to 46, for its 24 px words
        float each = (width - (choices.Length - 1) * gap) / choices.Length;
        for (int i = 0; i < choices.Length; i++)
        {
            string choice = choices[i];
            bool on = current == choice;
            RectTransform pill = Box("Button: " + key + ":" + choice, card, CardPadX + i * (each + gap), top, each, height);
            Image face = Paint(pill, on ? Green : ButtonOff, height / 2f);
            TMP_Text words = Words(pill, choice, 0f, 0f, each, TypeBody, on ? Color.white : Soft, TextAlignmentOptions.Center, wrap: false,
                style: FontStyles.Bold, rich: false);
            Place(words.rectTransform, 0f, 0f, each, height);
            sameRow = i > 0;
            Pressable(pill, face, key + ":" + choice, () => Flip(() => choose(choice)), dark: on);
            sameRow = false;
        }
        return top + height + 12f;
    }

    // 16 Nov 2026: a name, a line saying what it does, and its value between two arrows, for a list too long for pills side by side
    // (the screen's sizes, the frame rates). ‹ steps back and › on, each a pill a pad reaches as it reaches a choice's (keys
    // "<key>:back" and "<key>:on"; left and right along the row, up and down to the rows above and under); a press steps and builds
    // the app again (Flip), the pad keeping its place. At either end its arrow is faint and its press does nothing.
    float StepperRow(RectTransform card, float cy, string label, string detail, string value, string key, bool atFirst, bool atLast,
                     Action<int> step)
    {
        float width = ContentWidth - 2f * CardPadX;
        TMP_Text name = Words(card, label, CardPadX, cy, width, TypeBody, Ink, style: FontStyles.Bold, rich: false);
        float top = Bottom(name.rectTransform) + 2f;
        top = Bottom(Words(card, detail, CardPadX, top, width, TypeBody, Soft, rich: false).rectTransform) + 9f;
        const float height = 46f, arrow = 64f, gap = 8f;
        float middle = width - 2f * (arrow + gap);
        StepArrow(card, CardPadX, top, arrow, height, "‹", key + ":back", atFirst, () => step(-1));
        RectTransform box = Box("Value: " + key, card, CardPadX + arrow + gap, top, middle, height);
        Paint(box, Track, height / 2f);
        TMP_Text shown = Words(box, value, 0f, 0f, middle, TypeBody, Ink, TextAlignmentOptions.Center, wrap: false, style: FontStyles.Bold,
            rich: false);
        Place(shown.rectTransform, 0f, 0f, middle, height);
        sameRow = true;
        StepArrow(card, CardPadX + width - arrow, top, arrow, height, "›", key + ":on", atLast, () => step(1));
        sameRow = false;
        return top + height + 12f;
    }

    void StepArrow(RectTransform card, float x, float top, float w, float h, string glyph, string key, bool atEnd, Action step)
    {
        RectTransform pill = Box("Button: " + key, card, x, top, w, h);
        Image face = Paint(pill, ButtonOff, h / 2f);
        TMP_Text words = Words(pill, glyph, 0f, 0f, w, TypeTitle, atEnd ? Faint : Ink, TextAlignmentOptions.Center, wrap: false,
            style: FontStyles.Bold, rich: false);
        Place(words.rectTransform, 0f, 0f, w, h);
        Pressable(pill, face, key, () => Flip(() => { if (!atEnd) step(); }), dark: false);
    }

    // 16 Nov 2026: Back to defaults. Every setting on the page as the game came (GameSettings.ResetAll). The first press asks again
    // (in red, as Quit does); the second puts them back; anything else pressed or opened takes the question back.
    // Round 1b, the same day (the pause lab's first run of "a fact said twice"): the button said "Back to defaults" under a title
    // that says "Back to defaults". It says what it does, "Put them back", as Quit's says "Quit" under "Quit the game"; asked
    // again it is "Press again to put them back", as before.
    float DefaultsCard(float y)
    {
        RectTransform card = CardBox("Defaults", y);
        float width = ContentWidth - 2f * CardPadX;
        TMP_Text title = Words(card, "Back to defaults", CardPadX, 14f, width, TypeBody, Ink, style: FontStyles.Bold, rich: false);
        TMP_Text words = Words(card, "Every setting on this page, as the game came.", CardPadX, Bottom(title.rectTransform) + 2f, width,
            TypeBody, resetArmed ? Red : Soft, rich: false);
        float top = Bottom(words.rectTransform) + 12f;
        RectTransform rect = Box("Button: defaults", card, CardPadX, top, width, 52f);
        Image face = Paint(rect, resetArmed ? Red : ButtonOff, 16f);
        TMP_Text label = Words(rect, resetArmed ? "Press again to put them back" : "Put them back", 0f, 0f, width, TypeBody,
            resetArmed ? Color.white : Ink, TextAlignmentOptions.Center, wrap: false, style: FontStyles.Bold, rich: false);
        Place(label.rectTransform, 0f, 0f, width, 52f);
        Pressable(rect, face, "defaults", PressDefaults, dark: resetArmed);
        return FinishCard(card, top + 52f + 14f, y);
    }

    void PressDefaults()
    {
        // The press has tapped already (Pressed).
        quitArmed = false;
        if (!resetArmed)
        {
            resetArmed = true;
            RebuildNow();
            return;
        }
        resetArmed = false;
        GameSettings.ResetAll();
        RebuildNow();
    }

    // Quit, saying plainly what isn't kept. The first press asks again (in red); the second quits (PausePhone).
    float QuitCard(float y)
    {
        RectTransform card = CardBox("Quit", y);
        float width = ContentWidth - 2f * CardPadX;
        TMP_Text title = Words(card, "Quit the game", CardPadX, 14f, width, TypeBody, Ink, style: FontStyles.Bold, rich: false);
        string note = Kind == Mode.NightPause
            ? "Today and tonight aren't kept: the game saves when you open tomorrow."
            : "The day so far isn't kept: the game saves when you open tomorrow.";
        TMP_Text words = Words(card, note, CardPadX, Bottom(title.rectTransform) + 2f, width, TypeBody, quitArmed ? Red : Soft, rich: false);
        float top = Bottom(words.rectTransform) + 12f;
        RectTransform rect = Box("Button: quit", card, CardPadX, top, width, 52f);   // 26 Oct 2026 (Readability): 44 to 52
        Image face = Paint(rect, quitArmed ? Red : UiSkin.RedSoft, 16f);
        TMP_Text label = Words(rect, quitArmed ? "Press again to quit" : "Quit", 0f, 0f, width, TypeBody, quitArmed ? Color.white : Red,
            TextAlignmentOptions.Center, wrap: false, style: FontStyles.Bold, rich: false);
        Place(label.rectTransform, 0f, 0f, width, 52f);
        Pressable(rect, face, "quit", PressQuit, dark: quitArmed);
        return FinishCard(card, top + 52f + 14f, y);
    }

    void PressQuit()
    {
        // The press has tapped already (Pressed).
        resetArmed = false;   // 16 Nov 2026: Back to defaults' question is taken back by any other press
        if (!quitArmed)
        {
            quitArmed = true;
            RebuildNow();
            return;
        }
        quitArmed = resetArmed = false;
        QuitPressed?.Invoke();
    }

    // ------------------------------------------------------------------ parts every app uses

    // An app's icon, its name and a line under it. 7 Nov 2026 (the Shop as tiles): a chip at the header's right when given, the
    // Shop's till ("$199", in the money's green), in the place "In the till: $199" took under the title.
    float AppHeader(float y, Sprite icon, Color box, Color tint, string title, string subtitle, string chip = "")
    {
        y += 4f;
        RectTransform square = Box("App icon", content, Pad + 2f, y + 2f, 42f, 42f);
        Paint(square, box, 11f);
        Picture(square, icon, tint, 9f, 9f, 24f, 24f);
        float x = Pad + 2f + 42f + 12f, width = ContentWidth - (x - Pad);
        TMP_Text name = Words(content, title, x, y - 3f, width, TypeTitle, Ink, style: FontStyles.Bold, rich: false);
        headerName = name;   // 29 Nov 2026: the Shop puts its own line under it (ShopLineRoom)
        float bottom = Bottom(name.rectTransform);
        if (!string.IsNullOrEmpty(chip))
        {
            RectTransform tag = Tag(content, chip, 0f, y + 23f, GreenSoft, Green, TypeLabel);
            Place(tag, Pad + ContentWidth - 2f - tag.sizeDelta.x, y + 23f - tag.sizeDelta.y / 2f, tag.sizeDelta.x, tag.sizeDelta.y);
            tag.name = "Till";
        }
        if (!string.IsNullOrEmpty(subtitle)) bottom = Bottom(Words(content, subtitle, x, bottom - 3f, width, TypeBody, Soft, rich: false).rectTransform);
        return Mathf.Max(bottom, y + 46f) + 12f;
    }

    // A section's heading (7 Nov 2026: in title case, "For Tomorrow", "Sound", so no capitals' letter spacing).
    float Section(float y, string title)
    {
        TMP_Text words = Words(content, title, Pad + 4f, y + 6f, ContentWidth - 8f, TypeLabel, Soft, style: FontStyles.Bold, rich: false);
        return Bottom(words.rectTransform) + 8f;
    }

    float MessageCard(float y, string text)
    {
        RectTransform card = CardBox("Message", y);
        TMP_Text words = Words(card, text, CardPadX, 15f, ContentWidth - 2f * CardPadX, TypeBody, Soft, rich: false);
        return FinishCard(card, Bottom(words.rectTransform) + 15f, y);
    }

    float HintBox(float y, string text, string name = "Hint")
    {
        RectTransform box = Box(name, content, Pad, y, ContentWidth, 10f);
        Paint(box, AccentSoft, 12f);
        TMP_Text words = Words(box, text, 12f, 9f, ContentWidth - 24f, TypeBody, AccentText, rich: false);
        box.sizeDelta = new Vector2(ContentWidth, Bottom(words.rectTransform) + 9f);
        return y + box.sizeDelta.y + CardGap;
    }

    // A thin line across a card; returns where the next row starts.
    float Rule(RectTransform card, float y)
    {
        Paint(Box("Rule", card, CardPadX, y, ContentWidth - 2f * CardPadX, 1f), Line, 0f);
        return y + 11f;
    }

    RectTransform CardBox(string name, float y)
    {
        RectTransform card = Box(name, content, Pad, y, ContentWidth, 10f);
        Paint(card, CardWhite, 18f);
        return card;
    }

    // Sizes a white card to what's on it, with a faint shadow under it; returns where the next card goes.
    float FinishCard(RectTransform card, float height, float y)
    {
        card.sizeDelta = new Vector2(ContentWidth, height);
        RectTransform shadow = Box("Shadow", content, Pad, y + 1.5f, ContentWidth, height);
        Paint(shadow, new Color(0f, 0f, 0f, .06f), 18f);
        shadow.SetSiblingIndex(card.GetSiblingIndex());
        return y + height + CardGap;
    }

    // Five stars, the first filled in gold. On the dark cards an empty star is a faint outline of light, not the
    // light cards' grey (which reads as five white stars on the dark: "no stars yet" under five stars).
    void Stars(RectTransform parent, float x, float y, float size, float gap, int filled, bool dark = false)
    {
        for (int i = 0; i < 5; i++) Picture(parent, star, i < filled ? Gold : dark ? StarOffDark : StarOff, x + i * (size + gap), y, size, size);
    }

    // ONE PERSON, ONE PICTURE (1 Nov 2026, N104; the header). The picture for a person named on the phone: theirs when they have
    // one (NotePhotos, by NoteSubjects' key), else the lettered disc. Every line about a person draws it through here.
    void Face(RectTransform parent, float x, float y, float size, string name)
    {
        string key = NotePhotos.PersonKey(name);   // 16 Nov 2026: the one answer the ticket, the talk box and the counter's chip ask
        if (key != NoteSubjects.Someone) NotePhotos.Thumb(parent, key, x, y, size);
        else Avatar(parent, x, y, size, name);
    }

    /// <summary>
    /// The picture key for a notebook line's person (profile id <paramref name="who"/>, shown as <paramref name="name"/>): by the
    /// id first, as the Notes list finds a person's picture (NoteSubjects.KeyOfPerson: his pages are his), else by the name as
    /// signed (PictureKeyOf); NoteSubjects.Someone for the lettered disc. Public for the checks.
    /// </summary>
    public static string NotebookFaceKey(string name, string who)
    {
        string key = NoteSubjects.KeyOfPerson(who);
        return key != NoteSubjects.Someone ? key : PictureKeyOf(name);
    }

    /// <summary>
    /// The picture key of the person <paramref name="name"/> names, as a review signs it ("Grace", "Officer") or a subject titles
    /// it ("The man at the bins"): one of NoteSubjects' people with a picture of their own, else NoteSubjects.Someone (a walk-in,
    /// "a customer", a regular with no picture yet: the lettered disc). Public for the checks.
    /// </summary>
    public static string PictureKeyOf(string name)
    {
        string said = (name ?? "").Trim();
        if (said.Length == 0) return NoteSubjects.Someone;
        foreach (NoteSubject s in NoteSubjects.All)
        {
            if (s.kind != NoteKind.Person || s.key == NoteSubjects.Someone || s.key == NoteSubjects.Neighbours) continue;
            string title = s.title.StartsWith("The ", StringComparison.Ordinal) ? s.title.Substring(4) : s.title;
            if (string.Equals(said, s.title, StringComparison.OrdinalIgnoreCase) || string.Equals(said, title, StringComparison.OrdinalIgnoreCase)
                || s.profile.Length > 0 && string.Equals(said, s.profile, StringComparison.OrdinalIgnoreCase))
                return s.key;
        }
        return NoteSubjects.Someone;
    }

    void Avatar(RectTransform parent, float x, float y, float size, string name)
    {
        Image disc = Picture(parent, circle, AvatarColour(name), x, y, size, size);
        TMP_Text letter = Words((RectTransform)disc.transform, Initial(name), 0f, 0f, size, Mathf.Max(TypeTab, size * .5f), Color.white,
            TextAlignmentOptions.Center, wrap: false, style: FontStyles.Bold, rich: false);
        Place(letter.rectTransform, 0f, 0f, size, size);
    }

    // "Grace" G; "a walk-in" W; "a customer" C.
    static string Initial(string name)
    {
        string said = (name ?? "").Trim();
        if (said.StartsWith("a ", StringComparison.OrdinalIgnoreCase)) said = said.Substring(2).Trim();
        return said.Length > 0 ? char.ToUpperInvariant(said[0]).ToString() : "?";
    }

    // The same colour for the same name, every evening (a stable hash, not string.GetHashCode).
    static Color AvatarColour(string name)
    {
        uint hash = 2166136261;
        foreach (char c in name ?? "") hash = (hash ^ c) * 16777619;
        return AvatarColours[hash % (uint)AvatarColours.Length];
    }

    // A small rounded label ("regular", "Lv.1", "+2 reputation"), centred on centreY.
    RectTransform Tag(RectTransform parent, string text, float x, float centreY, Color back, Color ink, float size = TypeLabel)
    {
        float height = Mathf.Round(size + 9f);
        RectTransform pill = Box("Tag", parent, x, centreY - height / 2f, 10f, height);
        Paint(pill, back, height / 2f);
        TMP_Text words = Words(pill, text, 0f, 0f, 0f, size, TextOn(ink), TextAlignmentOptions.Center, wrap: false, style: FontStyles.Bold, rich: false);
        float width = Mathf.Ceil(words.rectTransform.sizeDelta.x) + 2f * TagPad;
        pill.sizeDelta = new Vector2(width, height);
        Place(words.rectTransform, 0f, 0f, width, height);
        return pill;
    }

    // (Pill, a rounded button with its right edge at a point, went on 7 Nov 2026: its rows, YOUR CAFÉ's button and Details' went
    // with the Shop's tiles and the money card's pictures. A Shop tile's price is PricePill; a greyed price keeps OffInk, 5.5:1.)

    // 29 Nov 2026: outOfReach is a price that can't be paid now but can be stood on and pointed at (PricePill): it keeps its own
    // greyed colours under the pointer and the press, and its press is the little shake alone (Refuse: no squish, no tap, no
    // rumble, and what it would buy is never called).
    Button Pressable(RectTransform rect, Image face, string key, UnityAction press, bool dark, bool outOfReach = false)
    {
        face.raycastTarget = true;
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = face;
        ColorBlock colours = button.colors;
        colours.normalColor = Color.white;
        // A dark button lightens under the pointer; a light one darkens.
        colours.highlightedColor = outOfReach ? Color.white : dark ? new Color(1.45f, 1.45f, 1.45f, 1f) : new Color(.92f, .92f, .92f, 1f);
        colours.pressedColor = outOfReach ? Color.white : dark ? new Color(1.9f, 1.9f, 1.9f, 1f) : new Color(.8f, .8f, .8f, 1f);
        colours.selectedColor = Color.white;   // the gold ring shows a pad's selection
        colours.disabledColor = Color.white;   // greyed by its own colours instead
        colours.colorMultiplier = 1f;
        colours.fadeDuration = .06f;
        button.colors = colours;
        button.navigation = new Navigation { mode = Navigation.Mode.None };   // wired after each build
        // First, before what the button does (23 Oct): whatever was moving finishes, the button squishes and springs back, the tap,
        // and on a pad a light rumble (Pressed). Close up's own listeners (RecapUI's, PausePhone's) come after this one.
        if (outOfReach) button.onClick.AddListener(() => Refuse(rect));
        else
        {
            button.onClick.AddListener(() => Pressed(button));
            if (press != null) button.onClick.AddListener(press);
        }
        if (key != null)
        {
            contentButtons.Add(button);
            buttonKeys[button] = key;
            AddNav(button);
        }
        return button;
    }

    // Text at (x, y) in its parent: wrapped to width and as tall as it needs, or on one line as wide as it needs.
    TMP_Text Words(RectTransform parent, string text, float x, float y, float width, float size, Color colour,
                   TextAlignmentOptions align = TextAlignmentOptions.TopLeft, bool wrap = true,
                   FontStyles style = FontStyles.Normal, bool rich = true, float spacing = 0f)
    {
        RectTransform rect = Box("Text", parent, x, y, Mathf.Max(1f, width), 10f);
        var words = rect.gameObject.AddComponent<TextMeshProUGUI>();
        Style(words, size, colour, align, wrap, style, rich);
        words.characterSpacing = spacing != 0f ? spacing : (style & FontStyles.Bold) != 0 ? BoldTightening : 0f;
        words.text = text ?? "";
        Vector2 needs = wrap ? words.GetPreferredValues(Mathf.Max(1f, width), Unbounded) : words.GetPreferredValues(Unbounded, Unbounded);
        rect.sizeDelta = new Vector2(wrap ? Mathf.Max(1f, width) : Mathf.Ceil(needs.x) + 1f, Mathf.Ceil(needs.y));
        return words;
    }

    void Style(TMP_Text words, float size, Color colour, TextAlignmentOptions align, bool wrap, FontStyles style, bool rich)
    {
        if (font != null) words.font = font;
        words.fontSize = size;
        words.fontStyle = style;
        words.color = colour;
        words.alignment = align;
        words.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        words.overflowMode = TextOverflowModes.Overflow;
        words.richText = rich;
        words.raycastTarget = false;
        words.margin = Vector4.zero;
    }

    Image Paint(RectTransform rect, Color colour, float radius, bool hits = false)
    {
        var image = rect.gameObject.AddComponent<Image>();
        if (radius > 0f)
        {
            image.sprite = rounded;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = RoundRadius / radius;
        }
        image.color = colour;
        image.raycastTarget = hits;
        return image;
    }

    Image Picture(RectTransform parent, Sprite sprite, Color colour, float x, float y, float width, float height)
    {
        RectTransform rect = Box(sprite != null ? sprite.name : "Picture", parent, x, y, width, height);
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.color = colour;
        image.raycastTarget = false;
        return image;
    }

    // A box at (x, y) from its parent's top-left corner, y going down.
    static RectTransform Box(string name, Transform parent, float x, float y, float width, float height)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        Place(rect, x, y, width, height);
        return rect;
    }

    // (x, y) is the box's top-left corner, whatever its pivot: a box that squishes or pops (23 Oct) turns about its middle, and
    // Place still puts its corner where it says. For the usual top-left pivot this is the box's anchored position, as it always was.
    static void Place(RectTransform rect, float x, float y, float width, float height)
    {
        Vector2 pivot = rect.pivot;
        rect.anchoredPosition = new Vector2(x + pivot.x * width, -y - (1f - pivot.y) * height);
        rect.sizeDelta = new Vector2(width, height);
    }

    static float Bottom(RectTransform rect) => -rect.anchoredPosition.y + rect.pivot.y * rect.sizeDelta.y;

    // Turns a box about its middle from now on, without moving it (a squish or a pop shrinks toward its middle, not its corner).
    static void CentrePivot(RectTransform rect)
    {
        Vector2 middle = new Vector2(.5f, .5f), was = rect.pivot;
        if (was == middle) return;
        Vector2 size = rect.rect.size;
        rect.pivot = middle;
        rect.anchoredPosition += Vector2.Scale(middle - was, size);
    }

    static RectTransform Anchored(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    static RectTransform Stretch(string name, Transform parent)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }

    // The game's lettering: the UI skin's (its swap point, else the HUD's own, else TextMesh Pro's default).
    static TMP_FontAsset HudFont() => UiSkin.Font;

    // ------------------------------------------------------------------ the pictures, drawn in code

    void MakeSprites()
    {
        rounded = MakeSprite(RoundedTexture("Rounded", 0f), RoundRadius);
        ring = MakeSprite(RoundedTexture("Ring", 7f), RoundRadius);
        focusRingSprite = MakeSprite(FocusRingTexture(), RoundRadius);
        circle = MakeSprite(CircleTexture(128), 0f);
        // 8 Nov 2026 (Round 6; his "the icons of the apps" among the placeholders he will redraw; his call 7, icons as files):
        // the phone's own glyphs are files first in the icons' folder (app/app-glyph-*.png), found by name through IconLibrary,
        // and drawn here when there is no file (GlyphPictures' painters, exactly as before). The registry keeps them for the
        // session, so they are no longer the phone's to destroy (made holds only the plates and rings above).
        star = IconLibrary.Get(GlyphStar);
        house = IconLibrary.Get(GlyphHouse);
        bag = IconLibrary.Get(GlyphBag);
        note = IconLibrary.Get(GlyphNote);
        tick = IconLibrary.Get(GlyphTick);
        cupBody = IconLibrary.Get(GlyphCup);
        cupLid = IconLibrary.Get(GlyphCupLid);
        bean = IconLibrary.Get(GlyphBean);
        beanCrease = IconLibrary.Get(GlyphBeanCrease);
        moon = IconLibrary.Get(GlyphMoon);
        gear = IconLibrary.Get(GlyphGear);
        sun = IconLibrary.Get(GlyphSun);
        bubble = IconLibrary.Get(GlyphBubble);
        chair = IconLibrary.Get(GlyphChair);
    }

    // ---------- 8 Nov 2026 (Round 6): the glyphs as files, each painter as it was in MakeSprites ----------

    static IconLibrary.Entry Glyph(string name, int size, Func<Texture2D> draw) =>
        new IconLibrary.Entry(name, size, size, () => Unowned(draw()));

    public static readonly IconLibrary.Entry GlyphStar = Glyph("app-glyph-star", 96, PaintStar);
    public static readonly IconLibrary.Entry GlyphHouse = Glyph("app-glyph-house", 64, PaintHouse);
    public static readonly IconLibrary.Entry GlyphBag = Glyph("app-glyph-bag", 64, PaintBag);
    public static readonly IconLibrary.Entry GlyphNote = Glyph("app-glyph-note", 64, PaintNote);
    public static readonly IconLibrary.Entry GlyphTick = Glyph("app-glyph-tick", 64, PaintTick);
    public static readonly IconLibrary.Entry GlyphCup = Glyph("app-glyph-cup", 64, PaintCup);
    public static readonly IconLibrary.Entry GlyphCupLid = Glyph("app-glyph-cup-lid", 64, PaintCupLid);
    public static readonly IconLibrary.Entry GlyphBean = Glyph("app-glyph-bean", 64, PaintBean);
    public static readonly IconLibrary.Entry GlyphBeanCrease = Glyph("app-glyph-bean-crease", 64, PaintBeanCrease);
    public static readonly IconLibrary.Entry GlyphMoon = Glyph("app-glyph-moon", 64, PaintMoon);
    public static readonly IconLibrary.Entry GlyphGear = Glyph("app-glyph-gear", 64, PaintGear);
    public static readonly IconLibrary.Entry GlyphSun = Glyph("app-glyph-sun", 64, PaintSun);
    public static readonly IconLibrary.Entry GlyphBubble = Glyph("app-glyph-bubble", 64, PaintBubble);
    public static readonly IconLibrary.Entry GlyphChair = Glyph("app-glyph-chair", 64, PaintChair);

    /// <summary>The phone's own glyphs (the icons' registry; the plates and rings stay drawn: they are its skin, not pictures).</summary>
    public static IconLibrary.Entry[] Pictures => new[]
    {
        GlyphStar, GlyphHouse, GlyphBag, GlyphNote, GlyphTick, GlyphCup, GlyphCupLid, GlyphBean, GlyphBeanCrease, GlyphMoon,
        GlyphGear, GlyphSun, GlyphBubble, GlyphChair,
    };

    // A glyph's sprite, as MakeSprite made it (the whole texture, its middle the pivot, 100 pixels a unit, no border), but the
    // registry's: kept for the session, never in made.
    static Sprite Unowned(Texture2D texture)
    {
        Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(.5f, .5f), 100f, 0,
            SpriteMeshType.FullRect, Vector4.zero);
        sprite.name = texture.name;
        sprite.hideFlags = HideFlags.DontSave;
        return sprite;
    }

    static Texture2D PaintStar() => Drawn("Star", 96, new[]
    {
        V(12f, 2f), V(14.9f, 8.6f), V(22f, 9.2f), V(16.6f, 13.9f), V(18.2f, 20.9f),
        V(12f, 17.3f), V(5.8f, 20.9f), V(7.4f, 13.9f), V(2f, 9.2f), V(9.1f, 8.6f)
    });

    static Texture2D PaintHouse() => Drawn("House", 64, new[]
    {
        V(4f, 21f), V(4f, 8f), V(12f, 3f), V(20f, 8f), V(20f, 21f), V(15f, 21f), V(15f, 15f), V(9f, 15f), V(9f, 21f)
    });

    static Texture2D PaintBag()
    {
        var bagOutside = new List<Vector2> { V(6f, 7f), V(6f, 6f) };
        bagOutside.AddRange(Arc(12f, 6f, 6f, 180f, 360f, 16));
        bagOutside.AddRange(new[] { V(18f, 7f), V(21f, 7f), V(19.5f, 21f), V(4.5f, 21f), V(3f, 7f) });
        var bagHandle = new List<Vector2> { V(8f, 7f), V(16f, 7f), V(16f, 6f) };
        bagHandle.AddRange(Arc(12f, 6f, 4f, 360f, 180f, 16));
        return Drawn("Bag", 64, bagOutside.ToArray(), bagHandle.ToArray());
    }

    static Texture2D PaintNote()
    {
        var page = new List<Vector2> { V(5f, 2f), V(17f, 2f) };
        page.AddRange(Arc(17f, 4f, 2f, 270f, 360f, 6));
        page.Add(V(19f, 20f));
        page.AddRange(Arc(17f, 20f, 2f, 0f, 90f, 6));
        page.Add(V(5f, 22f));
        return Drawn("Note", 64, page.ToArray(), Rectangle(8f, 7f, 16f, 9f), Rectangle(8f, 11f, 16f, 13f), Rectangle(8f, 15f, 13f, 17f));
    }

    static Texture2D PaintTick() => Drawn("Tick", 64, new[] { V(3.4f, 12.8f), V(5.6f, 10.6f), V(10f, 15f), V(18.4f, 6.6f), V(20.6f, 8.8f), V(10f, 19.4f) });

    static Texture2D PaintCup() => Drawn("Cup", 64, new[] { V(5f, 6f), V(19f, 6f), V(17f, 21f), V(7f, 21f) });

    static Texture2D PaintCupLid() => Drawn("Cup lid", 64, Rectangle(4f, 3f, 20f, 6.2f));

    static Texture2D PaintBean() => Drawn("Bean", 64, Ellipse(12f, 12f, 7f, 9.5f, 30f));

    static Texture2D PaintBeanCrease() => Drawn("Bean crease", 64, Band(V(8f, 17f), V(11f, 14f), V(13f, 10f), V(15f, 6f), .9f));

    // A crescent (Tonight): the night side of a disc, its inner edge another disc's.
    static Texture2D PaintMoon()
    {
        var crescent = new List<Vector2>();
        crescent.AddRange(Arc(11f, 12f, 9f, 62.34f, 297.66f, 28));
        crescent.AddRange(Arc(14.5f, 12f, 8f, 274.87f, 85.13f, 24));
        return Drawn("Moon", 64, crescent.ToArray());
    }

    // A gear (Settings): eight teeth round a ring, a hole in the middle (even-odd).
    static Texture2D PaintGear()
    {
        var teeth = new List<Vector2>();
        for (int t = 0; t < 8; t++)
        {
            float a = t * 45f;
            foreach (float d in new[] { -15f, -9f, 9f, 15f })
            {
                float r = Mathf.Abs(d) < 10f ? 10.5f : 8.2f;
                float rad = (a + d) * Mathf.Deg2Rad;
                teeth.Add(V(12f + r * Mathf.Cos(rad), 12f + r * Mathf.Sin(rad)));
            }
        }
        var hole = new List<Vector2>(Arc(12f, 12f, 3.6f, 0f, 360f, 28));
        return Drawn("Gear", 64, teeth.ToArray(), hole.ToArray());
    }

    // 7 Nov 2026: a sun (the pause phone's Today tile, before the sheet has its app_today): a disc and eight short rays.
    static Texture2D PaintSun()
    {
        var sunShapes = new List<Vector2[]> { new List<Vector2>(Arc(12f, 12f, 5.2f, 0f, 360f, 28)).ToArray() };
        for (int r = 0; r < 8; r++)
        {
            float a = (r * 45f + 22.5f) * Mathf.Deg2Rad;
            Vector2 along = new Vector2(Mathf.Cos(a), Mathf.Sin(a)), across = new Vector2(-along.y, along.x) * .9f;
            Vector2 near = V(12f, 12f) + along * 7.2f, far = V(12f, 12f) + along * 10.6f;
            sunShapes.Add(new[] { near + across, far + across, far - across, near - across });
        }
        return Drawn("Sun", 64, sunShapes.ToArray());
    }

    // 2 Nov 2026: a speech bubble (Reviews: what people said; stars are the café's), its tail at the bottom left.
    static Texture2D PaintBubble()
    {
        var speech = new List<Vector2>();
        speech.AddRange(Arc(7f, 7.5f, 4f, 180f, 270f, 6));
        speech.AddRange(Arc(17f, 7.5f, 4f, 270f, 360f, 6));
        speech.AddRange(Arc(17f, 13.5f, 4f, 0f, 90f, 6));
        speech.AddRange(new[] { V(11.5f, 17.5f), V(6.5f, 21.5f), V(7.8f, 17.5f) });
        speech.AddRange(Arc(7f, 13.5f, 4f, 90f, 180f, 6));
        return Drawn("Bubble", 64, speech.ToArray());
    }

    // The Café's chair (made with the phone's other glyphs; YOUR CAFÉ's card drew it first).
    static Texture2D PaintChair() => Drawn("Chair", 64, Rectangle(6f, 3f, 9.5f, 21f), Rectangle(6f, 11.5f, 18f, 14.5f), Rectangle(14.5f, 14.5f, 18f, 21f));

    Sprite MakeSprite(Texture2D texture, float border)
    {
        made.Add(texture);
        Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(.5f, .5f), 100f, 0,
            SpriteMeshType.FullRect, new Vector4(border, border, border, border));
        sprite.name = texture.name;
        made.Add(sprite);
        return sprite;
    }

    static Texture2D NewTexture(string name, int size) => new Texture2D(size, size, TextureFormat.RGBA32, false)
    {
        name = "Recap phone - " + name,
        wrapMode = TextureWrapMode.Clamp,
        filterMode = FilterMode.Bilinear,
        hideFlags = HideFlags.DontSave,
    };

    // A white square with round corners (or just their outline, ring pixels thick), edges smoothed.
    static Texture2D RoundedTexture(string name, float ringWidth)
    {
        Texture2D texture = NewTexture(name, RoundPixels);
        var pixels = new Color32[RoundPixels * RoundPixels];
        for (int y = 0; y < RoundPixels; y++)
            for (int x = 0; x < RoundPixels; x++)
            {
                float cx = x + .5f, cy = y + .5f;
                float dx = Mathf.Max(RoundRadius - cx, cx - (RoundPixels - RoundRadius), 0f);
                float dy = Mathf.Max(RoundRadius - cy, cy - (RoundPixels - RoundRadius), 0f);
                float outside = Mathf.Sqrt(dx * dx + dy * dy) - RoundRadius;   // < 0 inside; exact near every edge
                float alpha = Mathf.Clamp01(.5f - outside);
                if (ringWidth > 0f) alpha *= Mathf.Clamp01(outside + ringWidth + .5f);
                pixels[y * RoundPixels + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
            }
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return texture;
    }

    // The pad's focus ring: a gold stroke with a dark (ink) edge either side, in one texture, so it reads on a light button
    // and on an orange one alike. 12 px wide at the texture's scale (about 4.5 px as drawn): 2.5 px of ink, 7 of gold, 2.5 of ink.
    static Texture2D FocusRingTexture()
    {
        const float width = 12f, edge = 2.5f;
        Texture2D texture = NewTexture("Focus ring", RoundPixels);
        var pixels = new Color32[RoundPixels * RoundPixels];
        Color32 gold = Gold, ink = Ink;
        for (int y = 0; y < RoundPixels; y++)
            for (int x = 0; x < RoundPixels; x++)
            {
                float cx = x + .5f, cy = y + .5f;
                float dx = Mathf.Max(RoundRadius - cx, cx - (RoundPixels - RoundRadius), 0f);
                float dy = Mathf.Max(RoundRadius - cy, cy - (RoundPixels - RoundRadius), 0f);
                float outside = Mathf.Sqrt(dx * dx + dy * dy) - RoundRadius;   // < 0 inside the box's edge
                float alpha = Mathf.Clamp01(.5f - outside) * Mathf.Clamp01(outside + width + .5f);
                float depth = -outside;   // 0 at the outer edge, width at the inner
                bool edgePixel = depth < edge || depth > width - edge;
                Color32 c = edgePixel ? ink : gold;
                c.a = (byte)Mathf.RoundToInt(alpha * 255f);
                pixels[y * RoundPixels + x] = c;
            }
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return texture;
    }

    // A white disc, its edge smoothed.
    static Texture2D CircleTexture(int size)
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
        return texture;
    }

    // Filled shapes drawn on a 24 x 24 grid (y down, like the mock-up's icons), even-odd, so a shape
    // inside another is a hole. 4 x 4 samples a pixel for smooth edges. Drawn once, when the phone is made.
    static Texture2D Drawn(string name, int size, params Vector2[][] shapes)
    {
        Texture2D texture = NewTexture(name, size);
        var pixels = new Color32[size * size];
        var bounds = new Rect[shapes.Length];
        for (int s = 0; s < shapes.Length; s++)
        {
            Vector2 low = shapes[s][0], high = shapes[s][0];
            foreach (Vector2 p in shapes[s]) { low = Vector2.Min(low, p); high = Vector2.Max(high, p); }
            bounds[s] = Rect.MinMaxRect(low.x, low.y, high.x, high.y);
        }
        const int samples = 4;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int inside = 0;
                for (int sy = 0; sy < samples; sy++)
                    for (int sx = 0; sx < samples; sx++)
                    {
                        float gx = (x + (sx + .5f) / samples) * 24f / size;
                        float gy = 24f - (y + (sy + .5f) / samples) * 24f / size;   // texture rows go up
                        if (Inside(shapes, bounds, gx, gy)) inside++;
                    }
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(inside * 255f / (samples * samples)));
            }
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return texture;
    }

    static bool Inside(Vector2[][] shapes, Rect[] bounds, float x, float y)
    {
        bool inside = false;
        for (int s = 0; s < shapes.Length; s++)
        {
            if (x < bounds[s].xMin || x > bounds[s].xMax || y < bounds[s].yMin || y > bounds[s].yMax) continue;
            Vector2[] shape = shapes[s];
            for (int i = 0, j = shape.Length - 1; i < shape.Length; j = i++)
                if ((shape[i].y > y) != (shape[j].y > y)
                    && x < (shape[j].x - shape[i].x) * (y - shape[i].y) / (shape[j].y - shape[i].y) + shape[i].x)
                    inside = !inside;
        }
        return inside;
    }

    static Vector2 V(float x, float y) => new Vector2(x, y);

    static Vector2[] Rectangle(float left, float top, float right, float bottom) =>
        new[] { V(left, top), V(right, top), V(right, bottom), V(left, bottom) };

    // Points along a circle's edge, from one angle to another (degrees; 270 is straight up, y being down).
    static IEnumerable<Vector2> Arc(float cx, float cy, float radius, float from, float to, int steps)
    {
        for (int i = 1; i <= steps; i++)
        {
            float a = Mathf.Lerp(from, to, i / (float)steps) * Mathf.Deg2Rad;
            yield return V(cx + radius * Mathf.Cos(a), cy + radius * Mathf.Sin(a));
        }
    }

    static Vector2[] Ellipse(float cx, float cy, float rx, float ry, float turn)
    {
        var points = new Vector2[48];
        float c = Mathf.Cos(turn * Mathf.Deg2Rad), s = Mathf.Sin(turn * Mathf.Deg2Rad);
        for (int i = 0; i < points.Length; i++)
        {
            float a = i * Mathf.PI * 2f / points.Length;
            float x = rx * Mathf.Cos(a), y = ry * Mathf.Sin(a);
            points[i] = V(cx + x * c - y * s, cy + x * s + y * c);
        }
        return points;
    }

    // A curved stroke (a cubic curve, half this thick either side) as a filled shape.
    static Vector2[] Band(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float half)
    {
        const int steps = 14;
        var left = new List<Vector2>();
        var right = new List<Vector2>();
        for (int i = 0; i <= steps; i++)
        {
            float t = i / (float)steps, u = 1f - t;
            Vector2 at = u * u * u * p0 + 3f * u * u * t * p1 + 3f * u * t * t * p2 + t * t * t * p3;
            Vector2 along = (3f * u * u * (p1 - p0) + 6f * u * t * (p2 - p1) + 3f * t * t * (p3 - p2)).normalized;
            var across = new Vector2(-along.y, along.x) * half;
            left.Add(at + across);
            right.Add(at - across);
        }
        right.Reverse();
        left.AddRange(right);
        return left.ToArray();
    }

    // Switched off, its Update (which stops a press's rumble on time) no longer runs: the rumble stops now (23 Oct).
    void OnDisable()
    {
        StopBuzz(true);
        CafeAlbum.Changed -= AlbumChanged;   // 29 Nov 2026: the album's word is heard only while the phone lives (OnEnable)
    }

    void OnDestroy()
    {
        StopBuzz(true);   // a press's rumble never outlives the phone
        motions.Clear();
        foreach (Object thing in made) if (thing != null) Destroy(thing);
        made.Clear();
    }
}
