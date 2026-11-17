using System;
using UnityEngine;

// ---------------------------------------------------------------------------
// THE HILL STREETS' MARKER (16 Nov 2026, Round 2 part two, the ledger's hole 14). No logic.
//
// Sits on the root of "15 - POLYGON City streets/Hill/Hill streets (houses, trees and lamps up the two hill streets)", made by
// Fixit Fidget > Cafe redesign > Hill 1 1 (HillStreetSteps). It names what that step stood up, so its check and the Night 0 lab
// (NightZeroCheck.HillStreets.cs) find them without searching by name:
//   houses  the twelve houses, in the step's table order (house 1 first); each root is "Hill house N - ...", its modules
//           "Ground - ...", "Floor 1 - ...", "Floor 2 - ...", "Roof - ..." and its "Foundation";
//   parts   every renderer of the houses that belongs to a POLYGON City SM_Bld_ prefab (the night lights their windows:
//           NightWalk.buildingRenderers);
//   lamps   the four night-only lamp heads (a spot light and a bulb each; NightWalk.nightOnly, their lights in lampLights);
//   trees   the four street trees.
// ---------------------------------------------------------------------------
[DisallowMultipleComponent]
public sealed class HillStreets : MonoBehaviour
{
    public Transform[] houses = Array.Empty<Transform>();
    public Renderer[] parts = Array.Empty<Renderer>();
    public GameObject[] lamps = Array.Empty<GameObject>();
    public Transform[] trees = Array.Empty<Transform>();

    static HillStreets instance;

    /// <summary>The scene's marker, found on demand (Edit Mode and Play); null when the step hasn't run in this scene.</summary>
    public static HillStreets Instance
    {
        get
        {
            if (instance == null) instance = FindAnyObjectByType<HillStreets>();
            return instance;
        }
    }
}
