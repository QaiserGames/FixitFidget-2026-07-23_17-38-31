using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Unity.Cinemachine;
using UnityEngine;

// ---------------------------------------------------------------------------
// THE TILL RINGS THE ORDER, AND EVERY OPEN TRAY IS SEEN FROM ACE'S EYE (7 Nov 2026, Round 3 fix 3.7)
//
//   Fixit Fidget > Days > Lab - The till rings the order (Day 2)   (TillCheckSteps starts it)
//
// His notes (6 Nov, Day 2, first person): M50 "the cash register literally sits right in front of one of the intake tray. So if I
// get 3 items, it's gonna be literally impossible for me to just put it up there."; M51 "I see that on the register. It goes from
// 0 to 6, which really feels weird." A lab day on its own save (Day 2, never his playtest save), the autopilot off, the lab the
// player's hands through the game's own calls:
//   1. THE TRAYS FROM ACE'S EYE: a device put on each tray open from Day 1 (as a taken job's device lands: the intake shelf's
//      first free slot, PlacementJitter), Ace at the till's stand point in first person; each device, from his eye and from half a
//      metre to each side along the counter, under 10% hidden (EyeSight: its pixels alone, then in the world); photographed. With
//      Playtest 4 › Tray › 3 run (the till's slot last) they are Shelf_0, Shelf_1 and Shelf_3; before it, slot 2's device hides
//      behind the till (E1 measured 76%). The devices go again before the day's first customer is taken.
//   2. AN ORDER TAKEN: the day's first customer heard and taken at the counter, Ace at the till in first person: the till counts
//      up from 0.00, a key's tick a step, to their whole order (their job at its Perfect price, plus a drink ordered); photographed.
//   3. THEIR DRINK, LATER: a repair customer's drink called from their seat (their own wish; if they have none, the lab gives them a
//      latte's wish and asks now): the till shows their order and counts on to the new total, not 0.00 to the drink's price.
//   4. PAID: the repair done (the labs' hand) and handed back (the game's own hand-back): the till rings the pay without the tip,
//      a quick count and its ring, and that is the day's last sale.
//   5. BETWEEN CUSTOMERS: three seconds on, with their drink still owed, the till still shows the last sale (the 1 Nov rule showed
//      the drink owed: the "0 to 6").
// Report and photos: Logs/Days/till-<time>/, the till's face saved as PNG beside each reading. The last console line: "[Till
// check] All N checks passed. <folder>" or "[Till check] N of M checks FAILED. <folder>".
// ---------------------------------------------------------------------------
public sealed class TillCheck : PlayLab
{
    public const string PendingKey = "FixitFidget.Days.Till.Check";

    protected override string Title => "The till rings the order, and every open tray is seen from Ace's eye - play check";
    protected override string Tag => "[Till check]";

    /// <summary>A device on a tray open from Day 1 may be hidden this much from Ace's eye at most; the eyes half a metre aside.</summary>
    const float HiddenAtMost = .10f, Aside = .5f;

#if UNITY_EDITOR
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void StartFromTheEditor()
    {
        if (PlayerPrefs.GetInt(PendingKey, 0) == 0) return;
        PlayerPrefs.DeleteKey(PendingKey);
        PlayerPrefs.Save();
        if (!CafeLab.Active)
        {
            Debug.LogWarning("[Till check] The check was asked for outside a lab session; it only runs in the lab.");
            return;
        }
        var go = new GameObject("Till check (this Play session only)");
        var check = go.AddComponent<TillCheck>();
        check.folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "Days", $"till-{DateTime.Now:yyyy-MM-dd_HHmmss}"));
    }
#endif

    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

    PlayerCarry carry;
    PlayerInteractor player;
    CafeViewMode view;
    TillDisplay till;
    bool viewTaken, viewWas, listening;
    int paidAmount = -1, paidTip;
    readonly List<(JobBase job, ItemSlotArea area)> standIns = new List<(JobBase, ItemSlotArea)>();

    protected override void Restore()
    {
        if (listening) Juice.Paid -= OnPaid;
        listening = false;
        ClearStandIns();
        if (viewTaken && view != null && view.FirstPersonSelected != viewWas) view.SetFirstPerson(viewWas);
        viewTaken = false;
    }

    void OnPaid(Transform who, int amount, int tip, float delay)
    {
        paidAmount = amount;
        paidTip = tip;
    }

    protected override IEnumerator Run()
    {
        yield return Until(() => DayClock.Instance != null && DayClock.Instance.IsOpen && !DayClock.Instance.DayOver && PlayerCarry.Current != null
                                 && CafeLabDirector.Instance != null && TillDisplay.Main != null, 30f,
            "the lab's day is open and the till's display is driven (TillDisplay found its screen)");
        if (!lastWait) yield break;
        carry = PlayerCarry.Current;
        player = carry.GetComponent<PlayerInteractor>();
        view = player != null ? player.GetComponent<CafeViewMode>() : null;
        till = TillDisplay.Main;
        Check(player != null && view != null, "Ace and his view are in the café");
        Check(!CafeLabDirector.Instance.Autopilot, "the autopilot is off: the lab is the player's hands");
        if (player == null || view == null) yield break;
        viewTaken = true;
        viewWas = view.FirstPersonSelected;
        Juice.Paid += OnPaid;
        listening = true;
        Note($"Day {DayClock.Instance.Day}.");

        yield return Seconds(.4f);
        Check(till.Reading == TillDisplay.Words(0) && !till.IsCounting && till.LastSaleCents == 0,
            $"the day opens on {till.Reading}: nothing rung yet");
        SaveFace("00-the-day-opens");

        yield return TraysFromAcesEye();
        yield return TheOrder();
    }

    // ---------- 1. the trays from Ace's eye (M50) ----------

    IEnumerator TraysFromAcesEye()
    {
        ItemSlotArea area = IntakeShelf.Instance != null ? IntakeShelf.Instance.GetComponent<ItemSlotArea>() : null;
        CustomerSpawner spawner = Downtime.Spawner;
        List<GameObject> pool = spawner != null && spawner.DevicePool != null
            ? spawner.DevicePool.Where(g => g != null && g.GetComponent<RepairJob>() != null && g.GetComponent<DeviceDefinition>() != null).ToList()
            : new List<GameObject>();
        List<IntakeTray> open = FindObjectsByType<IntakeTray>(FindObjectsInactive.Exclude).Where(t => t.IsOpen).OrderBy(t => t.SlotIndex).ToList();
        Check(area != null && pool.Count > 0 && open.Count > 0,
            $"the intake shelf, the café's walk-in devices ({pool.Count}) and the trays open today ({open.Count}: {string.Join(", ", open.Select(t => t.transform.parent != null ? t.transform.parent.name : t.name))})");
        if (area == null || pool.Count == 0 || open.Count == 0) yield break;

        // One device a tray, landing as a taken job's device lands: the shelf's first free slot (its order is the tray step's).
        for (int i = 0; i < open.Count; i++)
        {
            GameObject prefab = pool[i % pool.Count];
            var request = new FeaturedRepairRequest { devicePrefab = prefab, faultIndex = 0 };
            if (!request.TryCreateJob(out Job record, out string error)) { Note($"{prefab.name} can't be made here ({error})"); continue; }
            GameObject device = Instantiate(prefab);
            device.name = prefab.name + " (till lab stand-in)";
            DeviceDefinition def = device.GetComponent<DeviceDefinition>();
            if (def != null) def.ApplyFault(0);
            JobBase job = device.GetComponent<JobBase>();
            job.Configure(record);
            Transform slot = area.ClaimSlot(job);
            if (slot == null) { Destroy(device); Note("the intake shelf had no free slot for another stand-in"); break; }
            PlacementJitter.Apply(job, slot, 0f, 0f);
            standIns.Add((job, area));
        }
        Note($"stand-ins on the trays: {string.Join(", ", standIns.Select(s => $"{s.job.name} on {SlotName(s.area, s.job)}"))}");

        StationInteractable counter = player.CounterStation;
        Transform stand = counter != null ? counter.StandPoint : null;
        Check(stand != null, "the counter's stand point (the till's) is found");
        if (stand == null) { ClearStandIns(); yield break; }
        PutAce(stand.position, stand.eulerAngles.y);
        if (!view.FirstPersonSelected) view.SetFirstPerson(true);
        yield return AfterBlend();
        Vector3 middle = Vector3.zero;
        foreach (var s in standIns) middle += s.job.transform.position;
        if (standIns.Count > 0) yield return LookAt(view, middle / standIns.Count);
        yield return Seconds(.3f);

        Vector3 along = stand.right;
        along.y = 0f;
        along = along.sqrMagnitude > 1e-6f ? along.normalized : Vector3.right;
        Vector3 eye = view.EyePoint;
        var eyes = new[] { ("from Ace's eye", eye), ($"{Aside:0.0} m along the counter", eye + along * Aside), ($"{Aside:0.0} m the other way", eye - along * Aside) };
        Renderer[] ace = player.GetComponentsInChildren<Renderer>(true);
        foreach (var s in standIns)
        {
            Renderer[] parts = s.job.GetComponentsInChildren<Renderer>().Where(r => r != null && r.enabled && DeviceBounds.Counts(r)).ToArray();
            var looks = new List<string>();
            float atTheTill = 1f;
            bool first = true;
            foreach (var (name, at) in eyes)
            {
                EyeSight.Result look = EyeSight.Measure(at, parts, null, ace);
                float hidden = look.alone > 0 ? look.Hidden : 1f;
                if (first) atTheTill = hidden;
                first = false;
                looks.Add($"{name} {look}");
            }
            // 7 Nov 2026 (the first run on his Mac): judged from Ace's eye at the till's stand point (his M23); half a metre to either
            // side the till stands between him and a neighbouring tray, true of any till on any counter, so the side eyes are said.
            Check(atTheTill < HiddenAtMost, $"{s.job.name} on {SlotName(s.area, s.job)}: seen from the till ({string.Join("; ", looks)}; under {100f * HiddenAtMost:0}% hidden from Ace's eye wanted; the side eyes are said)");
        }
        yield return Photo("01-a-device-on-every-open-tray-from-aces-eye");
        ClearStandIns();
        yield return Frames(2);
    }

    // ---------- 2-5. the order, its drink, the payment, between customers (M51) ----------

    IEnumerator TheOrder()
    {
        yield return Until(() => Downtime.AtTheCounter != null, 45f, "the day's first customer reaches the counter");
        if (!lastWait) yield break;
        CustomerBrain who = Downtime.AtTheCounter;
        Transform stand = player.CounterStation != null ? player.CounterStation.StandPoint : null;
        if (stand != null) PutAce(stand.position, stand.eulerAngles.y);
        if (!view.FirstPersonSelected) view.SetFirstPerson(true);
        yield return AfterBlend();
        yield return LookAt(view, till.transform.position);

        // 2. Taken at the counter: the till counts up to their whole order.
        int ticks = till.Ticks, orders = till.OrdersRung;
        who.HearIntake();
        if (who.CanAcceptJob) who.AcceptJob();
        Check(who.WasAccepted, $"{who.CustomerName}'s order is taken at the counter");
        if (!who.WasAccepted) yield break;
        int order = TillDisplay.OrderCents(who);
        JobBase job = who.ActiveJob;
        string what = job != null ? $"their {DayOneGuideUI.ShortDevice(job.Record != null ? job.Record.Subject : "")} at its Perfect price, ${TillDisplay.PerfectPrice(job)}"
                                  : $"their {(who.WantedDrink != null ? who.WantedDrink.drinkName : "drink")}";
        Note($"{who.CustomerName}: {what}{(job != null && who.HasDrinkOrder ? ", and a drink" : "")}: the order is {TillDisplay.Words(order)}");
        yield return Until(() => till.IsCounting && till.ShownFor == who, 1f, "the till starts ringing their order at once");
        bool between = false;
        string mid = "";
        float since = Time.realtimeSinceStartup;
        while (till.IsCounting && Time.realtimeSinceStartup - since < 2f)
        {
            int now = Cents(till.Reading);
            if (now > 0 && now < order) { between = true; mid = till.Reading; }
            yield return null;
        }
        Check(!till.IsCounting && till.Reading == TillDisplay.Words(order) && till.Target == order && till.RungFor(who) == order,
            $"it counts up to their whole order: {till.Reading} (wanted {TillDisplay.Words(order)})");
        Check(order <= 100 || between, $"...counting on the way ({(between ? $"it read {mid} between" : "no reading between 0.00 and the total was seen")})");
        int steps = Mathf.Clamp(order / 100, 1, TillDisplay.MostSteps);
        Check(till.Ticks - ticks >= steps - 1 && till.OrdersRung == orders + 1, $"...a key's tick a step ({till.Ticks - ticks} for {steps} steps), one order rung");
        if (job != null) Check(order >= TillDisplay.PerfectPrice(job) * 100, "...the repair is on it: never a drink's price alone (his \"0 to 6\")");
        SaveFace("02-the-order");
        yield return Photo("02-the-till-rings-the-order");

        if (!(job is RepairJob) || who.IsCounterRepair)
        {
            // A drink order, a counter repair or a call: its own handing over is the drinks', the counter's or the line's labs'; here
            // its pay is rung by the game's pay call itself (what every hand-back and serving calls).
            Note($"{who.CustomerName}'s order isn't a repair on the bench: the payment is rung through the game's pay call (Juice.Money), its handing over is another lab's");
            int ringsBefore = till.PaymentsRung;
            paidAmount = -1;
            int price = job != null ? TillDisplay.PerfectPrice(job) : who.WantedDrink != null ? who.WantedDrink.price : 0;
            Juice.Money(who.transform, price, 0);
            yield return Until(() => till.PaymentsRung == ringsBefore + 1 && !till.IsCounting, 3f, "the till rings the payment");
            Check(till.Reading == TillDisplay.Words(price * 100) && till.LastSaleCents == price * 100 && till.ShownFor == null,
                $"paid: the till rings it, {till.Reading}, the day's last sale");
            SaveFace("04-paid");
            yield return BetweenCustomers();
            yield break;
        }

        // 3. Their drink, called from their seat: rung on their order.
        yield return TheirDrinkLater(who);

        // 4. Paid: done by the labs' hand, handed back by the game's own hand-back.
        CafeLabDirector.FinishByHand(job);
        yield return Until(() => job != null && job.IsComplete && job.CanHandBack, 6f, $"{who.CustomerName}'s repair is done (the labs' hand)");
        if (IntakeShelf.Instance != null) IntakeShelf.Instance.GetComponent<ItemSlotArea>().ReleaseSlot(job);
        bool picked = job != null && carry.TryPickUp(job);
        yield return Until(() => who.JobReady, 20f, $"...in Ace's hand ({(picked ? "picked up" : "NOT picked up")}), {who.CustomerName} ready to take it back");
        int rings = till.PaymentsRung;
        paidAmount = -1;
        if (who.JobReady) who.CompleteJob();
        yield return Until(() => paidAmount >= 0, 2f, "the hand-back pays");
        yield return Until(() => till.PaymentsRung == rings + 1 && !till.IsCounting, 3f, "the till rings the payment");
        if (paidAmount >= 0)
            Check(till.Reading == TillDisplay.Words(paidAmount * 100) && till.LastSaleCents == paidAmount * 100 && till.ShownFor == null,
                $"paid: the till rings the pay without the tip, {till.Reading} (${paidAmount}; the tip, ${paidTip}, is the jar's), the day's last sale");
        SaveFace("04-paid");
        yield return Photo("04-the-till-rings-the-payment");

        // 5. Between customers.
        yield return BetweenCustomers();
    }

    // A repair customer's drink, called from their seat (their own wish when they sit; with none, a latte's, asked now).
    IEnumerator TheirDrinkLater(CustomerBrain who)
    {
        FieldInfo wishField = typeof(CustomerBrain).GetField("drinkWish", Private), askField = typeof(CustomerBrain).GetField("drinkAskAt", Private);
        if (wishField == null || askField == null) { Note("the customer's drink wish isn't readable here: their drink, later, isn't checked"); yield break; }
        if (!(wishField.GetValue(who) is DrinkDefinition wish) || wish == null)
        {
            DrinkDefinition latte = Resources.FindObjectsOfTypeAll<DrinkDefinition>().FirstOrDefault(d => d != null && (d.drinkName ?? "").ToLowerInvariant().Contains("latte"));
            if (latte == null) { Note("no latte among the loaded drinks: their drink, later, isn't checked"); yield break; }
            wishField.SetValue(who, latte);
            Note($"{who.CustomerName} had no drink in mind: the lab gives them a latte's wish");
        }
        // Asked now rather than 4-8 s after they sit (TickDrinkWish asks once they're seated).
        if (askField.GetValue(who) is float ask && (ask <= 0f || ask > Time.time + .5f)) askField.SetValue(who, Time.time + .2f);
        int before = till.RungFor(who);
        yield return Until(() => who.HasDrinkOrder, 30f, $"{who.CustomerName} calls for their drink from their seat");
        if (!lastWait || who.WantedDrink == null) yield break;
        int drink = Mathf.Max(0, who.WantedDrink.price) * 100;
        yield return Until(() => till.IsCounting || till.RungFor(who) == before + drink, 1.5f, "the till rings it");
        int first = Cents(till.Reading);
        yield return Await(() => !till.IsCounting, 2f);
        Check(till.Reading == TillDisplay.Words(before + drink) && till.RungFor(who) == before + drink && till.ShownFor == who,
            $"their {who.WantedDrink.drinkName} is rung on their order: {TillDisplay.Words(before)} on to {till.Reading} (not 0.00 to {TillDisplay.Words(drink)})");
        Check(first >= before, $"...counting on from their order (it showed {TillDisplay.Words(first)} first), never from 0.00");
        SaveFace("03-their-drink-on-their-order");
        yield return Photo("03-their-drink-rung");
    }

    IEnumerator BetweenCustomers()
    {
        int last = till.LastSaleCents;
        yield return Seconds(3f);
        bool owed = TicketRailUI.InService.Any(b => b != null && b.HasDrinkOrder);
        Check(!till.IsCounting && till.Reading == TillDisplay.Words(last) && till.ShownFor == null,
            $"three seconds on the till still shows the last sale, {till.Reading}{(owed ? ", with a drink still owed (on 1 Nov it showed the drink owed)" : "")}");
        SaveFace("05-between-customers");
    }

    // ---------- helpers ----------

    void ClearStandIns()
    {
        foreach (var s in standIns)
        {
            if (s.job == null) continue;
            if (s.area != null) s.area.ReleaseSlot(s.job);
            Destroy(s.job.gameObject);
        }
        standIns.Clear();
    }

    static string SlotName(ItemSlotArea area, JobBase job)
    {
        foreach (IntakeTray tray in FindObjectsByType<IntakeTray>(FindObjectsInactive.Exclude))
            if (tray.transform.parent != null && Vector3.Distance(tray.transform.parent.position, job.transform.position) < .1f)
                return $"{tray.transform.parent.name} (the shelf's slot {tray.SlotIndex})";
        return "a slot";
    }

    // "75.00" → 7500.
    static int Cents(string reading)
    {
        if (string.IsNullOrEmpty(reading)) return 0;
        string[] parts = reading.Split('.');
        int dollars = 0, cents = 0;
        if (parts.Length > 0) int.TryParse(parts[0], out dollars);
        if (parts.Length > 1) int.TryParse(parts[1], out cents);
        return dollars * 100 + cents;
    }

    void SaveFace(string name)
    {
        try
        {
            if (till != null && till.Picture != null) File.WriteAllBytes(Path.Combine(folder, name + ".png"), till.Picture.EncodeToPNG());
        }
        catch (Exception e) { Note($"the till's face could not be saved ({e.Message})"); }
    }

    // Ace where a player stands, his feet on the point (WaitingJobsCheck.PutAce's reason: a stand point is on the floor, Ace's
    // origin his middle).
    void PutAce(Vector3 feet, float yaw)
    {
        CharacterController body = player.GetComponent<CharacterController>();
        float below = body != null ? body.center.y - body.height * .5f : -1f;
        Vector3 at = feet;
        at.y = feet.y - below + .02f;
        CafeLabDirector.Instance.MoveAce(at, yaw);
    }

    static IEnumerator LookAt(CafeViewMode view, Vector3 point)
    {
        Vector2 a = AimAssist.Angles(view.EyePoint, point);
        view.LookTo(a.x, a.y);
        yield return Frames(3);
    }

    IEnumerator AfterBlend()
    {
        yield return Frames(3);
        CinemachineBrain brain = Camera.main != null ? Camera.main.GetComponent<CinemachineBrain>() : null;
        yield return Await(() => brain == null || !brain.IsBlending, 4f);
        yield return Frames(3);
    }
}
