// ==============================================
// DevHarness — Single-user testing hotkeys (PC)
// ----------------------------------------------
// Quickly instantiate 5 War + 1 Spell per player, roll, and test selection.
// This does not implement full turn logic; it helps validate independent pieces.
// ==============================================

using System.Collections.Generic;
using UnityEngine;
using Eloredeen.Dice;

public class DevHarness : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private KarenHRManagerScript karen;
    [SerializeField] private DerekDiceManagerScript derek;
    [SerializeField] private DiceSelectionManager selection;

    [Header("Hotkeys")]
    [SerializeField] private KeyCode instantiateKey = KeyCode.I; // create both players' dice
    [SerializeField] private KeyCode rollP1Key = KeyCode.R;      // roll P1 dice (first roll)
    [SerializeField] private KeyCode rollP2Key = KeyCode.T;      // roll P2 dice (first roll)
    [SerializeField] private KeyCode selectP1Key = KeyCode.Alpha1; // enable selection P1
    [SerializeField] private KeyCode selectP2Key = KeyCode.Alpha2; // enable selection P2
    [SerializeField] private KeyCode proceedP1Key = KeyCode.P;   // move P1 primary -> final
    [SerializeField] private KeyCode proceedP2Key = KeyCode.O;   // move P2 primary -> final
    [SerializeField] private KeyCode secondRollP2Key = KeyCode.Y; // second roll P2
    [SerializeField] private KeyCode secondRollP1Key = KeyCode.U; // second roll P1

    private void Update()
    {
        if (Input.GetKeyDown(instantiateKey))
        {
            InstantiateAll();
        }
        if (Input.GetKeyDown(rollP1Key))
        {
            derek.RollDiceForPlayer(PlayerId.PlayerOne, karen.PlayerOneInstantiatedList);
        }
        if (Input.GetKeyDown(rollP2Key))
        {
            derek.RollDiceForPlayer(PlayerId.PlayerTwo, karen.PlayerTwoInstantiatedList);
        }
        if (Input.GetKeyDown(selectP1Key))
        {
            selection.EnableSelection(PlayerId.PlayerOne);
        }
        if (Input.GetKeyDown(selectP2Key))
        {
            selection.EnableSelection(PlayerId.PlayerTwo);
        }
        if (Input.GetKeyDown(proceedP1Key))
        {
            selection.Proceed(PlayerId.PlayerOne);
            selection.DisableSelection();
        }
        if (Input.GetKeyDown(proceedP2Key))
        {
            selection.Proceed(PlayerId.PlayerTwo);
            selection.DisableSelection();
        }
        if (Input.GetKeyDown(secondRollP2Key))
        {
            if (!selection.skipSecondRollP2)
                derek.RollDiceForPlayer(PlayerId.PlayerTwo, karen.PlayerTwoInstantiatedList);
        }
        if (Input.GetKeyDown(secondRollP1Key))
        {
            if (!selection.skipSecondRollP1)
                derek.RollDiceForPlayer(PlayerId.PlayerOne, karen.PlayerOneInstantiatedList);
        }
    }

    private void InstantiateAll()
    {
        karen.ClearAllLists();
        // Instantiate 5 War + 1 Spell per your clarification
        derek.InstantiateStartingDice(PlayerId.PlayerOne, 5, true);
        derek.InstantiateStartingDice(PlayerId.PlayerTwo, 5, true);
    }
}
