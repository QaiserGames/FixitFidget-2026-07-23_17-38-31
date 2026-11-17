using UnityEngine;

// ---------------------------------------------------------------------------
// TAKING IT BACK OFF ACE'S SHELF, FOR HIM (6 Oct 2026; Fixit Fidget > Night > Bins 1 adds it to the shelf)
//
// A place (a trigger) in front of Ace's trophy shelf, behind the counter. When the man at the bins is still waiting
// for a thing that is on Ace's shelf (the night ended with it in Ace's hand, so it went on the shelf; or a save from
// before he existed), "Take Barnaby off the shelf": it's in Ace's hand again (NightCarry), to bring to the bins (the cones,
// a smaller copy on the shelf, at their own size again: StreetSize).
// ---------------------------------------------------------------------------
[DisallowMultipleComponent]
public sealed class NightShelfTake : NightInteractable
{
    [Tooltip("The shelf whose copy of the thing Ace takes in hand.")]
    public TrophyShelf shelf;

    public override bool IsZone => true;

    string Wanted
    {
        get
        {
            NightLedger ledger = SaveManager.Instance != null ? SaveManager.Instance.Night : null;
            string errand = LodgerStory.Errand(ledger);
            return errand.Length > 0 && ledger.OnShelf(errand) ? errand : "";
        }
    }

    protected override bool AvailableTonight => shelf != null && Wanted.Length > 0
        && (NightCarry.Current == null || !NightCarry.Current.Holding);

    // The interactor reads the prompt every frame while Ace is near: made again only when the name changes.
    string promptFor, prompt = "";

    public override string Prompt
    {
        get
        {
            string name = NameOf(Wanted);
            if (!ReferenceEquals(name, promptFor)) { promptFor = name; prompt = $"Take {name} off the shelf"; }
            return prompt;
        }
    }

    // Barnaby, or "the garden gnome" while Ace doesn't know his name.
    static string NameOf(string id)
    {
        NightThing thing = NightThings.Find(id);
        Notebook notebook = SaveManager.Instance != null ? SaveManager.Instance.Notebook : null;
        return thing == null ? "it" : notebook != null && notebook.Knows(thing.id) ? thing.name : thing.unknownName;
    }

    // 16 Nov 2026 (Night 3, the cones): a thing whose place on the shelf is a smaller copy (two road cones would stand taller than
    // the shelf's wall allows) is carried at the size it is in the street, as Ace first took it: its trophy's own size over the
    // copy's. The gnome and the cups stand on the shelf at their own size, so they are held as before (1).
    static float StreetSize(string id, GameObject copy)
    {
        foreach (NightTrophy trophy in FindObjectsByType<NightTrophy>(FindObjectsInactive.Include))
        {
            if (trophy.thingId != id || trophy.visual == null) continue;
            float street = trophy.visual.transform.lossyScale.x, shelved = copy.transform.lossyScale.x;
            return shelved > 1e-4f && street > shelved * 1.1f ? street / shelved : 1f;
        }
        return 1f;
    }

    public override void Interact(PlayerInteractor player)
    {
        if (!IsAvailable) return;
        string wanted = Wanted;
        GameObject copy = shelf.CopyOf(wanted);
        NightCarry carry = NightCarry.Ensure();
        if (copy == null || carry == null) return;
        carry.Hold(copy, wanted, StreetSize(wanted, copy));
        Sfx.Play("night.take", transform.position);
        // The Now line says where to take it (NightCycle: "Bring ... to the man at the bins"); no note repeats it (16 Nov 2026).
    }
}
