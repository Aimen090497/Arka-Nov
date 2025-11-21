// ==============================================
// DiceSelectionManager — First-roll selection logic (PC)
// ----------------------------------------------
// Raycast clicks to toggle selection; move dice to chosen slots and back.
// Enforces cap = 6. Records face results in PrimaryChosenList. 
// If player reaches 6 selections after first roll, we flag skip of second roll.
// ==============================================

using System.Linq;
using UnityEngine;
using Eloredeen.Dice;

public class DiceSelectionManager : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private Camera selectionCamera; // defaults to Camera.main
    [SerializeField] private KarenHRManagerScript karen;
    [SerializeField] private DerekDiceManagerScript derek;

    [Header("Selection Settings")] 
    [SerializeField] private LayerMask selectableLayer = ~0; // all by default
    [SerializeField] private int selectionCap = 6; // per spec

    [Header("State (debug)")]
    public bool selectionEnabled = false;
    public PlayerId activePlayer = PlayerId.PlayerOne;
    public bool skipSecondRollP1 = false;
    public bool skipSecondRollP2 = false;

    private void Awake()
    {
        if (selectionCamera == null) selectionCamera = Camera.main;
    }

    private void Update()
    {
        if (!selectionEnabled) return;
        if (Input.GetMouseButtonDown(0))
        {
            TryToggleSelectionAtCursor();
        }
    }

    public void EnableSelection(PlayerId player)
    {
        activePlayer = player;
        selectionEnabled = true;
    }

    public void DisableSelection()
    {
        selectionEnabled = false;
    }

    private void TryToggleSelectionAtCursor()
    {
        if (selectionCamera == null) return;
        Ray ray = selectionCamera.ScreenPointToRay(Input.mousePosition);
        if (Physics.Raycast(ray, out RaycastHit hit, 1000f, selectableLayer))
        {
            var die = hit.collider.attachedRigidbody ? hit.collider.attachedRigidbody.gameObject : hit.collider.gameObject;
            if (die == null) return;
            if (!die.TryGetComponent<DieRuntime>(out var runtime)) return; // only dice with runtime metadata are selectable
            if (runtime.owner != activePlayer) return; // cannot select opponent's dice in this pass
            if (runtime.isFinalized) return; // finalized dice cannot be toggled

            // Determine current count for cap enforcement
            int current = activePlayer == PlayerId.PlayerOne ? karen.PlayerOnePrimaryChosenList.Count : karen.PlayerTwoPrimaryChosenList.Count;

            if (!runtime.isSelected)
            {
                // Enforce cap
                if (current >= selectionCap) return;
                SelectDie(die, runtime);
                current++;
                if (current >= selectionCap)
                {
                    if (activePlayer == PlayerId.PlayerOne) skipSecondRollP1 = true; else skipSecondRollP2 = true;
                }
            }
            else
            {
                DeselectDie(die, runtime);
                if (runtime.owner == PlayerId.PlayerOne) skipSecondRollP1 = karen.PlayerOnePrimaryChosenList.Count >= selectionCap;
                else skipSecondRollP2 = karen.PlayerTwoPrimaryChosenList.Count >= selectionCap;
            }
        }
    }

    private void SelectDie(GameObject die, DieRuntime runtime)
    {
        runtime.CacheCurrentPlacement();
        // Move to chosen slot using centralized helper (Spell -> slot 9, War -> first free 1..8)
        Transform slot = karen.GetChosenSlotFor(runtime.owner, runtime.dieType);
        die.transform.SetParent(slot);
        die.transform.position = slot.position;
        // Set world Y rotation to 0 degrees
        var e = die.transform.eulerAngles;
        die.transform.rotation = Quaternion.Euler(e.x, 0f, e.z);
        // Mark + record face result from current orientation
        runtime.isSelected = true;
        var result = derek.ResolveFaceByChildren(die, runtime.dieType);
        if (runtime.owner == PlayerId.PlayerOne)
            karen.PlayerOnePrimaryChosenList.Add(result);
        else
            karen.PlayerTwoPrimaryChosenList.Add(result);
    }

    private void DeselectDie(GameObject die, DieRuntime runtime)
    {
        runtime.isSelected = false;
        // Remove from chosen list: remove the one whose source == die
        if (runtime.owner == PlayerId.PlayerOne)
        {
            int idx = karen.PlayerOnePrimaryChosenList.FindIndex(r => r.source == die);
            if (idx >= 0) karen.PlayerOnePrimaryChosenList.RemoveAt(idx);
        }
        else
        {
            int idx = karen.PlayerTwoPrimaryChosenList.FindIndex(r => r.source == die);
            if (idx >= 0) karen.PlayerTwoPrimaryChosenList.RemoveAt(idx);
        }
        // Return to the hole (where the die landed after the roll)
        runtime.RestorePlacement();
    }

    // Move chosen to FinalFacesList and clear primary list
    public void Proceed(PlayerId player)
    {
        if (player == PlayerId.PlayerOne)
        {
            // Lock selected dice (finalize) and keep them at chosen positions
            FinalizeSelectedDice(karen.PlayerOnePrimaryChosenList);
            // Return unselected dice to their original instantiated positions
            ReturnUnselectedToSpawn(karen.PlayerOneInstantiatedList, karen.PlayerOnePrimaryChosenList);
            karen.PlayerOneFinalFacesList.AddRange(karen.PlayerOnePrimaryChosenList);
            karen.PlayerOnePrimaryChosenList.Clear();
        }
        else
        {
            FinalizeSelectedDice(karen.PlayerTwoPrimaryChosenList);
            ReturnUnselectedToSpawn(karen.PlayerTwoInstantiatedList, karen.PlayerTwoPrimaryChosenList);
            karen.PlayerTwoFinalFacesList.AddRange(karen.PlayerTwoPrimaryChosenList);
            karen.PlayerTwoPrimaryChosenList.Clear();
        }
    }

    // Centralized chosen-slot selection now provided by KarenHRManagerScript.GetChosenSlotFor

    private void FinalizeSelectedDice(System.Collections.Generic.List<Eloredeen.Dice.DieFaceResult> primaryList)
    {
        foreach (var res in primaryList)
        {
            if (res.source == null) continue;
            if (res.source.TryGetComponent<DieRuntime>(out var rt))
            {
                rt.isFinalized = true;
                rt.SetKinematic(true);
            }
        }
    }

    private void ReturnUnselectedToSpawn(System.Collections.Generic.List<GameObject> allDice, System.Collections.Generic.List<Eloredeen.Dice.DieFaceResult> selected)
    {
        // Build a lookup of selected sources
        var selectedSet = new System.Collections.Generic.HashSet<GameObject>();
        foreach (var r in selected) if (r.source != null) selectedSet.Add(r.source);

        foreach (var die in allDice)
        {
            if (die == null) continue;
            if (!die.TryGetComponent<DieRuntime>(out var rt)) continue;
            if (rt.isFinalized) continue; // skip finalized
            if (selectedSet.Contains(die)) continue; // selected are handled elsewhere

            // After Proceed: unselected dice go back to hand (spawn anchor) for the second roll
            rt.RestoreToSpawn();
            rt.SetKinematic(false);
        }
    }
}
