// ==============================================
// DoniUIMasterScript — UI Slots (PC)
// ----------------------------------------------
// Exposes button references for wiring in the Inspector.
// Provides simple helpers to enable/disable buttons per phase.
// ==============================================

using UnityEngine;
using UnityEngine.UI;

public class DoniUIMasterScript : MonoBehaviour
{
    [Header("Phase Buttons (assign in Inspector)")]
    public Button firstRollP1;
    public Button firstRollP2;
    public Button proceedP1;
    public Button proceedP2;
    public Button secondRollP1;
    public Button secondRollP2; // PlayerTwo
    public Button toDiceResolutionPhase;

    public void DisableAllButtons()
    {
        SetInteractable(firstRollP1, false);
        SetInteractable(firstRollP2, false);
        SetInteractable(proceedP1, false);
        SetInteractable(proceedP2, false);
        SetInteractable(secondRollP1, false);
        SetInteractable(secondRollP2, false);
        SetInteractable(toDiceResolutionPhase, false);
    }

    public void EnableOnly(Button b)
    {
        DisableAllButtons();
        SetInteractable(b, true);
    }

    public void SetInteractable(Button b, bool on)
    {
        if (b != null) b.interactable = on;
    }
}
