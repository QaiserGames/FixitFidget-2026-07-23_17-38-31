#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

// ---------------------------------------------------------------------------
// THE SPINE: ITS MENUS (10 Nov 2026; Spine, Quests, CartChapter, SpineLab)
//
// TO PLAY IT BY HAND, in a lab session on the lab's own save (your playtest save is never used):
//   Fixit Fidget > Spine > Play the cart from the start (lab session)
//     No save: a new game, which starts on the cart. One morning across the street from the shop: push the barrow to its
//     pitch, open up, six people, the scout, the keys at dusk, then the café's Day 1. Stop Play whenever you like (a cart's
//     morning saves nothing until the keys).
//   Fixit Fidget > Spine > Carry on where the cart's lab session left off (lab session)
//     The same lab save, as it was last saved (the café after the keys).
//   Fixit Fidget > Spine > Play the café at five stars with the lease's money (lab session)
//     A made-up Day 3 recap with five stars and $2,000: the phone's Quests page offers "Sign · $1500".
// (The real new game is the same thing: Fixit Fidget > Playtest > Fresh game 1, then Play. Fresh game 2 brings your save back.)
//
// THE LABS, which drive themselves (SpineLab says what each checks):
//   Fixit Fidget > Spine > Lab 1 - The cart to the keys, from the roof view (lab, drives itself)       about eight minutes
//   Fixit Fidget > Spine > Lab 1b - The cart to the keys, in first person (lab, drives itself)         about eight minutes
//   Fixit Fidget > Spine > Lab 1c - The cart, the first customer turned away (lab, drives itself)      about five minutes
//   Fixit Fidget > Spine > Lab 2 - The café's quests and the lease (lab, drives itself)   about one minute
//   Fixit Fidget > Spine > Lab 3 - The start screen - New Game lands on the cart (lab, drives itself)   about a minute and a half
//
// Nothing in the scene changes. Keep the Game view in front while a lab drives itself (a virtual pad's presses arrive only then).
// ---------------------------------------------------------------------------
static class SpineLabMenu
{
    const string Menu = "Fixit Fidget/Spine/";
    const string PlayCart = Menu + "Play the cart from the start (lab session)";
    const string CarryOn = Menu + "Carry on where the cart's lab session left off (lab session)";
    const string PlayLease = Menu + "Play the café at five stars with the lease's money (lab session)";
    const string LabCart = Menu + "Lab 1 - The cart to the keys, from the roof view (lab, drives itself)";
    const string LabCartFirstPerson = Menu + "Lab 1b - The cart to the keys, in first person (lab, drives itself)";
    const string LabCartTurnedAway = Menu + "Lab 1c - The cart, the first customer turned away (lab, drives itself)";
    const string LabLadder = Menu + "Lab 2 - The café's quests and the lease (lab, drives itself)";
    const string LabTitle = Menu + "Lab 3 - The start screen - New Game lands on the cart (lab, drives itself)";
    const string Tag = "[Spine] ";

    static string LabSave => Path.Combine(Application.persistentDataPath, CafeLab.SaveFileName);

    [MenuItem(PlayCart, false, 10)]
    static void PlayTheCart() => StartTheCart(0);

    [MenuItem(LabCart, false, 30)]
    static void LabTheCart() => StartTheCart(SpineLab.CartMode);

    [MenuItem(LabCartFirstPerson, false, 31)]
    static void LabTheCartInFirstPerson() => StartTheCart(SpineLab.CartFirstPersonMode);

    [MenuItem(LabCartTurnedAway, false, 32)]
    static void LabTheCartTurnedAway() => StartTheCart(SpineLab.CartTurnedAwayMode);

    // The real game's way in: the start screen in a lab session of its own (TitleScreen.LabKey), no save, the cart's new game.
    [MenuItem(LabTitle, false, 34)]
    static void LabTheTitle()
    {
        if (!Ready()) return;
        try
        {
            if (File.Exists(LabSave)) File.Delete(LabSave);
        }
        catch (Exception e)
        {
            Debug.LogError(Tag + "The lab's save couldn't be taken away (" + e.Message + "): the first start needs no save.");
            return;
        }
        Begin(SpineLab.TitleMode, true);
        PlayerPrefs.SetInt(TitleScreen.LabKey, 1);
        PlayerPrefs.Save();
        Debug.Log(Tag + "Lab 3: the start screen with no save; New Game lands on the cart; then a cart save, and Continue carries on (about a " +
                  $"minute and a half). Keep the Game view in front and leave the mouse, keyboard and pad alone. Lab save {LabSave}; your playtest save is not used.");
        EditorApplication.EnterPlaymode();
    }

    [MenuItem(CarryOn, false, 11)]
    static void CarryOnTheCart()
    {
        if (!Ready()) return;
        if (!File.Exists(LabSave))
        {
            Debug.LogWarning(Tag + "There is no lab save to carry on from: use \"Play the cart from the start\" first.");
            return;
        }
        SaveData saved;
        try { saved = SaveCheckpointStorage.Read(LabSave); }
        catch (Exception e)
        {
            Debug.LogError(Tag + "The lab save couldn't be read (" + e.Message + "): use \"Play the cart from the start\".");
            return;
        }
        Begin(0, false);
        Debug.Log(Tag + $"Carrying on from the lab save: {(saved.chapter == Spine.Cart ? "the cart" : saved.chapter == Spine.Cafe ? "the café" : "chapter " + saved.chapter)}, " +
                  $"day {saved.day}{(saved.dayCompleted ? " (its evening)" : "")}, ${saved.money}. {LabSave}; your playtest save is not used.");
        EditorApplication.EnterPlaymode();
    }

    [MenuItem(PlayLease, false, 12)]
    static void PlayTheLease() => StartTheLadder(false);

    [MenuItem(LabLadder, false, 33)]
    static void LabTheLadder() => StartTheLadder(true);

    [MenuItem(PlayCart, true)]
    [MenuItem(CarryOn, true)]
    [MenuItem(PlayLease, true)]
    [MenuItem(LabCart, true)]
    [MenuItem(LabCartFirstPerson, true)]
    [MenuItem(LabCartTurnedAway, true)]
    [MenuItem(LabLadder, true)]
    [MenuItem(LabTitle, true)]
    static bool CanPlay() => !EditorApplication.isPlayingOrWillChangePlaymode;

    static bool Ready()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return false;
        if (SceneManager.GetActiveScene().path != AcesCafeLayoutSetup.ScenePath)
        {
            Debug.LogError(Tag + "Open the café scene (" + AcesCafeLayoutSetup.ScenePath + ") first.");
            return false;
        }
        return true;
    }

    // A lab session with no save file at all: a new game, and this lab's new game starts on the cart (Spine.LabCartKey).
    // lab: 0 to play it by hand, or which of the cart's labs drives it.
    static void StartTheCart(int lab)
    {
        if (!Ready()) return;
        try
        {
            // The lab's own save (every lab menu writes over it): taken away, so the session is a new game.
            if (File.Exists(LabSave)) File.Delete(LabSave);
        }
        catch (Exception e)
        {
            Debug.LogError(Tag + "The lab's save couldn't be taken away (" + e.Message + "): the cart needs a new game.");
            return;
        }
        Begin(lab, true);
        string what = lab == SpineLab.CartMode
            ? "Lab 1: a new game on the cart, its one morning played from the roof view by a virtual pad (and, for two coffees of the rush, the lab's own hand) " +
              "to the scout, the keys and the café's Day 1 (about eight minutes)."
            : lab == SpineLab.CartFirstPersonMode
            ? "Lab 1b: a new game on the cart, its one morning played in first person by a virtual pad (and, for two coffees of the rush, the lab's own hand) " +
              "to the scout, the keys and the café's Day 1 (about eight minutes)."
            : lab == SpineLab.CartTurnedAwayMode
            ? "Lab 1c: a new game on the cart; the Officer's coffee is turned away by pad, and the morning must still reach the scout, the keys and the " +
              "café's Day 1 (about five minutes)."
            : "A new game on the cart (a lab session). Push the barrow to its pitch, open up, serve the morning's six, talk to the scout, cross to your " +
              "shop at dusk. Nothing is saved until the keys. To carry on in the café another time: Fixit Fidget > Spine > Carry on where the cart's lab session left off.";
        Debug.Log(Tag + what + (lab != 0 ? " Keep the Game view in front and leave the mouse, keyboard and pad alone until it reports." : "")
                  + $" Lab save {LabSave}; your playtest save is not used.");
        EditorApplication.EnterPlaymode();
    }

    // A made-up Day 3 recap (the recap phone's own sample) with the five stars in and the lease's money in the till.
    static void StartTheLadder(bool check)
    {
        if (!Ready()) return;
        SaveData save;
        try
        {
            save = RecapPhoneSteps.SampleDayThree();
            save.reputation = ReputationRules.StarThresholds[ReputationRules.MaxStars - 1] + 5;
            save.starsEarned = ReputationRules.MaxStars;
            save.money = SpineLab.LadderMoney;
            if (save.recap != null) save.recap.closingTill = SpineLab.LadderMoney;
            SaveCheckpointStorage.Write(LabSave, save);
        }
        catch (Exception e)
        {
            Debug.LogError(Tag + "The lab's save couldn't be made: " + e.Message);
            return;
        }
        Begin(check ? SpineLab.LadderMode : 0, false);
        Debug.Log(Tag + (check
            ? "Lab 2: a made-up Day 3 evening with five stars and the lease's money; the lab signs the lease, reads the phone and the save, and " +
              "opens the next morning for the checkpoint (about one minute). Keep the Game view in front and leave the mouse, keyboard and pad alone."
            : $"A made-up Day 3 evening with five stars and ${SpineLab.LadderMoney}: open Quests on the phone, and \"Sign · ${Spine.Lease}\".")
            + $" Lab save {LabSave}; your playtest save is not used.");
        EditorApplication.EnterPlaymode();
    }

    static void Begin(int lab, bool newGameOnTheCart)
    {
        PlayerPrefs.SetInt(CafeLab.PendingKey, 1);
        PlayerPrefs.SetInt(CafeLab.AutopilotKey, 0);
        if (newGameOnTheCart) PlayerPrefs.SetInt(Spine.LabCartKey, 1);
        else PlayerPrefs.DeleteKey(Spine.LabCartKey);
        if (lab != 0) PlayerPrefs.SetInt(SpineLab.PendingKey, lab);
        else PlayerPrefs.DeleteKey(SpineLab.PendingKey);
        PlayerPrefs.Save();
    }

    // A lab asked for that never became a Play session must not run in the next lab session, nor put its new game on the cart.
    [InitializeOnLoadMethod]
    static void ClearStaleRequests()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        bool any = false;
        if (PlayerPrefs.HasKey(SpineLab.PendingKey)) { PlayerPrefs.DeleteKey(SpineLab.PendingKey); any = true; }
        if (PlayerPrefs.HasKey(Spine.LabCartKey)) { PlayerPrefs.DeleteKey(Spine.LabCartKey); any = true; }
        if (any) PlayerPrefs.Save();
    }
}
#endif
