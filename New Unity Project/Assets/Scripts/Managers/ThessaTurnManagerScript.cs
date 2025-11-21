// ==============================================
// ThessaTurnManagerScript — Phase Controller
// ----------------------------------------------
// Drives phase progression, logs each phase, and wires basic actions.
// ==============================================

using UnityEngine;
using System.Collections.Generic;
using Eloredeen.Dice;

public class ThessaTurnManagerScript : MonoBehaviour
{
    public enum Phase
    {
        A0_DiceInstantiated,
        A1_FirstRoll_P1,
        A2_1_Select_P1,
        A2_2_Proceed_P1,
        B1_FirstRoll_P2,
        B2_1_Select_P2,
        B2_2_Proceed_P2,
        C1_SecondRoll_P2,
        C2_SecondRoll_P1,
        D1_BuildBattleLists,
        D2_ResolutionReady
    }

    [Header("Current Phase (debug)")]
    public Phase currentPhase = Phase.A0_DiceInstantiated;

    [Header("Refs")]
    [SerializeField] private DoniUIMasterScript ui;
    [SerializeField] private DerekDiceManagerScript derek;
    [SerializeField] private KarenHRManagerScript karen;
    [SerializeField] private DiceSelectionManager selection;

    // Track dice rolled in second roll to auto-finalize upon stillness
    private struct RollingWatch
    {
        public GameObject die;
        public Rigidbody rb;
        public PlayerId player;
        public DieType dieType;
    }
    private readonly List<RollingWatch> rolling = new List<RollingWatch>();

    // Track whether each player's second roll step has been completed
    private bool secondRollP2Done = false;
    private bool secondRollP1Done = false;

    [Header("Second-roll auto-finalize timing")]
    [SerializeField] private float secondRollAutoFinalizeDelay = 2f; // seconds
    private float lastSecondRollClickTimeP1 = -999f;
    private float lastSecondRollClickTimeP2 = -999f;

    private void Awake()
    {
        // Auto-wire common refs if not set
        if (ui == null) ui = FindObjectOfType<DoniUIMasterScript>();
        if (derek == null) derek = FindObjectOfType<DerekDiceManagerScript>();
        if (karen == null) karen = FindObjectOfType<KarenHRManagerScript>();
        if (selection == null) selection = FindObjectOfType<DiceSelectionManager>();
    }

    private void Start()
    {
        LogPhase(currentPhase);
        SetButtonsForPhase(currentPhase);

        // Wire buttons if provided
        if (ui != null)
        {
            if (ui.firstRollP1) ui.firstRollP1.onClick.AddListener(() => OnFirstRollP1());
            if (ui.firstRollP2) ui.firstRollP2.onClick.AddListener(() => OnFirstRollP2());
            if (ui.proceedP1) ui.proceedP1.onClick.AddListener(() => OnProceedP1());
            if (ui.proceedP2) ui.proceedP2.onClick.AddListener(() => OnProceedP2());
            if (ui.secondRollP2) ui.secondRollP2.onClick.AddListener(() => OnSecondRollP2());
            if (ui.secondRollP1) ui.secondRollP1.onClick.AddListener(() => OnSecondRollP1());
            if (ui.toDiceResolutionPhase) ui.toDiceResolutionPhase.onClick.AddListener(() => OnToResolution());
        }
    }

    private void Transition(Phase next)
    {
        currentPhase = next;
        LogPhase(currentPhase);
        SetButtonsForPhase(currentPhase);
        UpdateResolutionReadiness(true);
    }

    private void LogPhase(Phase p)
    {
        Debug.Log($"[Thessa] Phase: {p}");
    }

    private void SetButtonsForPhase(Phase p)
    {
        if (ui == null) return;
        ui.DisableAllButtons();
        switch (p)
        {
            case Phase.A0_DiceInstantiated:
                ui.EnableOnly(ui.firstRollP1);
                break;
            case Phase.A1_FirstRoll_P1:
                // After roll, enable selection
                selection?.EnableSelection(PlayerId.PlayerOne);
                ui.EnableOnly(ui.proceedP1);
                break;
            case Phase.A2_1_Select_P1:
            case Phase.A2_2_Proceed_P1:
                ui.EnableOnly(ui.firstRollP2);
                break;
            case Phase.B1_FirstRoll_P2:
                selection?.EnableSelection(PlayerId.PlayerTwo);
                ui.EnableOnly(ui.proceedP2);
                break;
            case Phase.B2_1_Select_P2:
            case Phase.B2_2_Proceed_P2:
                ui.EnableOnly(ui.secondRollP2);
                break;
            case Phase.C1_SecondRoll_P2:
                ui.EnableOnly(ui.secondRollP1);
                break;
            case Phase.C2_SecondRoll_P1:
                // Only enable the resolution button when both players have 12 total final faces
                ui.DisableAllButtons();
                ui.SetInteractable(ui.toDiceResolutionPhase, IsResolutionReady());
                break;
            case Phase.D1_BuildBattleLists:
                // no buttons; proceed to D2 after building
                break;
            case Phase.D2_ResolutionReady:
                // Final state – could enable a NextTurn or similar later
                break;
        }
    }

    // -------------- Button Handlers --------------
    public void OnFirstRollP1()
    {
        Debug.Log("[Thessa] First Roll P1");
        derek?.RollDiceForPlayer(PlayerId.PlayerOne, karen.PlayerOneInstantiatedList);
        Transition(Phase.A1_FirstRoll_P1);
    }

    public void OnProceedP1()
    {
        Debug.Log("[Thessa] Proceed P1");
        selection?.Proceed(PlayerId.PlayerOne);
        selection?.DisableSelection();
        Transition(Phase.A2_2_Proceed_P1);
    }

    public void OnFirstRollP2()
    {
        Debug.Log("[Thessa] First Roll P2");
        derek?.RollDiceForPlayer(PlayerId.PlayerTwo, karen.PlayerTwoInstantiatedList);
        Transition(Phase.B1_FirstRoll_P2);
    }

    public void OnProceedP2()
    {
        Debug.Log("[Thessa] Proceed P2");
        selection?.Proceed(PlayerId.PlayerTwo);
        selection?.DisableSelection();
        Transition(Phase.B2_2_Proceed_P2);
    }

    public void OnSecondRollP2()
    {
        Debug.Log("[Thessa] Second Roll P2");
        if (selection != null && !selection.skipSecondRollP2)
        {
            var toRoll = GetNonFinalizedDice(PlayerId.PlayerTwo);
            derek?.RollDiceForPlayer(PlayerId.PlayerTwo, toRoll);
            RegisterRolling(PlayerId.PlayerTwo, toRoll);
            Debug.Log($"[Thessa] Tracking {toRoll.Count} dice for auto-finalize (P2).");
            lastSecondRollClickTimeP2 = Time.time;
        }
        // Mark P2 second roll step as done regardless of skip
        secondRollP2Done = true;
        Transition(Phase.C1_SecondRoll_P2);
    }

    public void OnSecondRollP1()
    {
        Debug.Log("[Thessa] Second Roll P1");
        if (selection != null && !selection.skipSecondRollP1)
        {
            var toRoll = GetNonFinalizedDice(PlayerId.PlayerOne);
            derek?.RollDiceForPlayer(PlayerId.PlayerOne, toRoll);
            RegisterRolling(PlayerId.PlayerOne, toRoll);
            Debug.Log($"[Thessa] Tracking {toRoll.Count} dice for auto-finalize (P1).");
            lastSecondRollClickTimeP1 = Time.time;
        }
        // Mark P1 second roll step as done regardless of skip
        secondRollP1Done = true;
        Transition(Phase.C2_SecondRoll_P1);
    }

    public void OnToResolution()
    {
        Debug.Log("[Thessa] To Dice Resolution Phase");
        Transition(Phase.D1_BuildBattleLists);

        // Authoritative recompute of final faces from placed, finalized dice (after both players finished)
        RecomputeAllFinalFacesFromBoard();

        karen.BuildFinalBattleLists();

    // Log final faces each player rolled this turn (as recorded in FinalFacesList) — after click
    string p1Summary = FacesSummary(karen.PlayerOneFinalFacesList);
    string p2Summary = FacesSummary(karen.PlayerTwoFinalFacesList);
    Debug.Log($"PlayerOne : {p1Summary}\nPlayerTwo : {p2Summary}");
    // Reorder existing dice on their chosen rows by fv (Spell at 9th), no destroy/spawn
    karen.ReorderChosenRowByFinalBattleLists();

        Debug.Log("[Thessa] Dice Resolution Phase is ready to execute.");
        Transition(Phase.D2_ResolutionReady);
    }

    private string FacesSummary(System.Collections.Generic.IList<DieFaceResult> faces)
    {
        if (faces == null || faces.Count == 0) return "-";
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        for (int i = 0; i < faces.Count; i++)
        {
            var f = faces[i];
            string name = string.IsNullOrEmpty(f.faceName) ? f.dieType.ToString() : f.faceName;
            sb.Append(name).Append("(").Append(f.fv).Append(")");
            if (i < faces.Count - 1) sb.Append(", ");
        }
        return sb.ToString();
    }

    private List<GameObject> GetNonFinalizedDice(PlayerId player)
    {
        var list = player == PlayerId.PlayerOne ? karen.PlayerOneInstantiatedList : karen.PlayerTwoInstantiatedList;
        var result = new List<GameObject>();
        foreach (var die in list)
        {
            if (die == null) continue;
            if (!die.TryGetComponent<DieRuntime>(out var rt)) continue;
            if (rt.isFinalized) continue;
            result.Add(die);
        }
        return result;
    }

    private void RegisterRolling(PlayerId player, IList<GameObject> dice)
    {
        foreach (var die in dice)
        {
            if (die == null) continue;
            if (!die.TryGetComponent<Rigidbody>(out var rb)) continue;
            if (!die.TryGetComponent<DieRuntime>(out var rt)) continue;
            rolling.Add(new RollingWatch { die = die, rb = rb, player = player, dieType = rt.dieType });
        }
    }

    private void Update()
    {
        if (rolling.Count == 0) return;
        // Iterate backwards to allow removal while iterating
        for (int i = rolling.Count - 1; i >= 0; i--)
        {
            var item = rolling[i];
            if (item.die == null || item.rb == null)
            {
                rolling.RemoveAt(i);
                continue;
            }
            // Apply post-click delay before we start auto-finalizing
            float clickTime = item.player == PlayerId.PlayerOne ? lastSecondRollClickTimeP1 : lastSecondRollClickTimeP2;
            if (Time.time - clickTime < secondRollAutoFinalizeDelay) continue;

            if (!derek.IsDieSettled(item.rb)) continue;

            // Resolve face and finalize immediately
            var res = derek.ResolveFaceByChildren(item.die, item.dieType);
            if (item.player == PlayerId.PlayerOne)
            {
                karen.PlayerOneFinalFacesList.Add(res);
            }
            else
            {
                karen.PlayerTwoFinalFacesList.Add(res);
            }

            // Place onto chosen row using centralized helper (Spell -> slot 9, War -> first free 1..8)
            var slot = karen.GetChosenSlotFor(item.player, item.dieType);
            if (slot != null)
            {
                item.die.transform.SetParent(slot);
                item.die.transform.position = slot.position;
                var e = item.die.transform.eulerAngles;
                item.die.transform.rotation = Quaternion.Euler(e.x, 0f, e.z);
            }

            // Lock the die
            if (item.die.TryGetComponent<DieRuntime>(out var rt))
            {
                rt.isFinalized = true;
                rt.SetKinematic(true);
            }

            Debug.Log($"[Thessa] Auto-finalized die for {item.player}: {res.faceName} (fv={res.fv}).");
            rolling.RemoveAt(i);
        }

        // After processing, re-evaluate readiness once per frame if in the appropriate phase
        UpdateResolutionReadiness(false);
    }

    // -------------------- Resolution Readiness Gating --------------------
    private bool lastResolutionReady = false;
    private bool IsResolutionReady()
    {
        // New rule: ready only after both second-roll steps are done, no dice are still rolling, and all dice are finalized/placed
        bool bothSecondRollsDone = secondRollP1Done && secondRollP2Done;
        bool noneRolling = rolling.Count == 0;
        bool allFinalizedPlaced = CountNonFinalizedDice() == 0;
        return bothSecondRollsDone && noneRolling && allFinalizedPlaced;
    }

    private void UpdateResolutionReadiness(bool onPhaseChange)
    {
        if (ui == null) return;
        if (currentPhase != Phase.C2_SecondRoll_P1) return; // gate only at this phase

        bool ready = IsResolutionReady();
        if (ready != lastResolutionReady)
        {
            ui.SetInteractable(ui.toDiceResolutionPhase, ready);
            if (ready)
            {
                Debug.Log("[Thessa] Resolution ready: both second rolls complete and all dice placed. You can proceed.");
            }
            else if (onPhaseChange)
            {
                Debug.Log("[Thessa] Resolution not ready yet: waiting for both second rolls to finish and all dice to be placed.");
            }
            lastResolutionReady = ready;
        }
    }

    // -------------------- Detection & Recompute Helpers --------------------
    private int CountNonFinalizedDice()
    {
        int count = 0;
        // P1
        foreach (var die in karen.PlayerOneInstantiatedList)
        {
            if (die == null) continue;
            if (!die.TryGetComponent<DieRuntime>(out var rt)) continue;
            if (!rt.isFinalized) count++;
        }
        // P2
        foreach (var die in karen.PlayerTwoInstantiatedList)
        {
            if (die == null) continue;
            if (!die.TryGetComponent<DieRuntime>(out var rt)) continue;
            if (!rt.isFinalized) count++;
        }
        return count;
    }

    // Scan all finalized dice currently placed on the chosen rows and rebuild the FinalFaces lists
    private void RecomputeAllFinalFacesFromBoard()
    {
        karen.PlayerOneFinalFacesList.Clear();
        karen.PlayerTwoFinalFacesList.Clear();

        // Player One
        foreach (var die in karen.PlayerOneInstantiatedList)
        {
            if (die == null) continue;
            if (!die.TryGetComponent<DieRuntime>(out var rt)) continue;
            if (!rt.isFinalized) continue;

            var res = derek.ResolveFaceByChildren(die, rt.dieType);
            karen.PlayerOneFinalFacesList.Add(res);
        }

        // Player Two
        foreach (var die in karen.PlayerTwoInstantiatedList)
        {
            if (die == null) continue;
            if (!die.TryGetComponent<DieRuntime>(out var rt)) continue;
            if (!rt.isFinalized) continue;

            var res = derek.ResolveFaceByChildren(die, rt.dieType);
            karen.PlayerTwoFinalFacesList.Add(res);
        }
    }
}
