// This file is a backup dump of the current Dice Phase scripts.
// It is intentionally excluded from compilation via `#if false`.
// You can copy/paste any section out of it when needed.
// Date: 2025-11-03

#if false

// ==================== File: Assets/Scripts/Runtime/DieRuntime.cs ====================
// BEGIN
// ==============================================
// DieRuntime — Per-die metadata & placement cache
// ----------------------------------------------
// Attached to each instantiated die to track owner, type,
// selection state, and last known placement for returning.
// ==============================================

using UnityEngine;
using Eloredeen.Dice;

[DisallowMultipleComponent]
public class DieRuntime : MonoBehaviour
{
    [Header("Ownership & Type")]
    public PlayerId owner = PlayerId.PlayerOne;
    public DieType dieType = DieType.War;

    [Header("Selection State")]
    public bool isSelected = false;
    public bool isFinalized = false; // When true, die is locked (in FinalFacesList)

    [Header("Placement Cache (for deselect return)")]
    public Transform lastParent;         // original parent (slot) before move
    public Vector3 lastPosition;         // original position
    public Quaternion lastRotation;      // original rotation

    [Header("Spawn Anchor (hand) — persistent")]
    public Transform spawnParent;        // spawn slot parent (hand)
    public Vector3 spawnPosition;        // spawn position
    public Quaternion spawnRotation;     // spawn rotation

    public void CacheCurrentPlacement()
    {
        lastParent = transform.parent;
        lastPosition = transform.position;
        lastRotation = transform.rotation;
    }

    public void RestorePlacement()
    {
        transform.SetParent(lastParent);
        transform.SetPositionAndRotation(lastPosition, lastRotation);
    }

    // Call once at instantiation to persist the hand position
    public void SetSpawnAnchorFromCurrent()
    {
        spawnParent = transform.parent;
        spawnPosition = transform.position;
        spawnRotation = transform.rotation;
    }

    public void RestoreToSpawn()
    {
        transform.SetParent(spawnParent);
        transform.SetPositionAndRotation(spawnPosition, spawnRotation);
    }

    public void SetKinematic(bool on)
    {
        if (TryGetComponent<Rigidbody>(out var rb))
        {
            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.isKinematic = on;
        }
    }
}
// END

// ==================== File: Assets/Scripts/Managers/DerekDiceManagerScript.cs ====================
// BEGIN
// ==============================================
// DerekDiceManagerScript — Dice Prefabs & Rolling
// ----------------------------------------------
// Handles instantiation, naming, registration, and physics-based toss.
// Face resolution is a placeholder for now (independent structure focus).
// ==============================================

using System.Collections.Generic;
using UnityEngine;
using Eloredeen.Dice;

public class DerekDiceManagerScript : MonoBehaviour
{
    [Header("Prefab References")] 
    [Tooltip("War die prefab (cube with Rigidbody + Collider). Placeholder acceptable.")]
    [SerializeField] private GameObject warDiePrefab;
    [Tooltip("Spell die prefab (cube with Rigidbody + Collider). Placeholder acceptable.")]
    [SerializeField] private GameObject spellDiePrefab;

    [Header("Managers")]
    [SerializeField] private KarenHRManagerScript karen;
    [Tooltip("Optional: Auto-assign owner/type on spawned dice (adds DieRuntime component).")]
    [SerializeField] private bool attachDieRuntime = true;

    [Header("Startup (Awake) Instantiation")]
    [Tooltip("If true, instantiate starting dice for both players in Awake().")]
    [SerializeField] private bool instantiateOnAwake = true;
    [Tooltip("If PlayerInfoScript refs are assigned in the scene, their values will be used; otherwise these defaults apply.")]
    [SerializeField] private int defaultWarDicePerPlayer = 5;
    [SerializeField] private bool defaultIncludeSpellDie = true;
    [SerializeField] private PlayerInfoScript playerOneInfo; // optional
    [SerializeField] private PlayerInfoScript playerTwoInfo; // optional

    [Header("Toss Power (Inspector Tunables)")]
    [Tooltip("Linear toss amounts applied as impulse: forward Z component and upward Y component.")]
    [SerializeField] private float tossZ = 2f;   // Z impulse
    [SerializeField] private float tossY = 1f;   // Y impulse (up)
    [Tooltip("Angular torque magnitude (impulse). No randomness.")]
    [SerializeField] private float torqueMagnitude = 3f;

    [Header("Settle Detection (Placeholder)")]
    [SerializeField] private float linearEpsilon = 0.1f;
    [SerializeField] private float angularEpsilon = 0.1f;

    private void Awake()
    {
        if (karen == null) karen = FindObjectOfType<KarenHRManagerScript>();

        if (playerOneInfo == null || playerTwoInfo == null)
        {
            var infos = FindObjectsOfType<PlayerInfoScript>();
            foreach (var info in infos)
            {
                var n = info.gameObject.name.ToLowerInvariant();
                if (playerOneInfo == null && n.Contains("playerone")) playerOneInfo = info;
                else if (playerTwoInfo == null && n.Contains("playertwo")) playerTwoInfo = info;
            }
        }

        if (instantiateOnAwake && karen != null)
        {
            int p1War = playerOneInfo ? Mathf.Max(0, playerOneInfo.startingWarDice) : defaultWarDicePerPlayer;
            bool p1Spell = playerOneInfo ? playerOneInfo.hasSpellDie : defaultIncludeSpellDie;
            int p2War = playerTwoInfo ? Mathf.Max(0, playerTwoInfo.startingWarDice) : defaultWarDicePerPlayer;
            bool p2Spell = playerTwoInfo ? playerTwoInfo.hasSpellDie : defaultIncludeSpellDie;

            InstantiateStartingDice(PlayerId.PlayerOne, p1War, p1Spell);
            InstantiateStartingDice(PlayerId.PlayerTwo, p2War, p2Spell);
        }
    }

    public List<GameObject> InstantiateStartingDice(PlayerId player, int warDiceCount, bool includeSpellDie)
    {
        var created = new List<GameObject>(warDiceCount + (includeSpellDie ? 1 : 0));

        for (int i = 0; i < warDiceCount; i++)
        {
            var slot = karen.GetNextSpawnPosition(player, DieType.War);
            var die = InstantiateSafe(warDiePrefab, slot.position, Quaternion.identity, slot);
            die.name = $"{player}WarDie-{i+1}";
            EnsureRigidbody(die);
            EnsureDieRuntime(die, player, DieType.War);
            karen.RegisterInstantiatedDie(player, die);
            created.Add(die);
        }

        if (includeSpellDie)
        {
            var slot = karen.GetNextSpawnPosition(player, DieType.Spell);
            var die = InstantiateSafe(spellDiePrefab, slot.position, Quaternion.identity, slot);
            die.name = $"{player}SpellDie";
            EnsureRigidbody(die);
            EnsureDieRuntime(die, player, DieType.Spell);
            karen.RegisterInstantiatedDie(player, die);
            created.Add(die);
        }

        return created;
    }

    private GameObject InstantiateSafe(GameObject prefab, Vector3 pos, Quaternion rot, Transform parent)
    {
        if (prefab == null)
        {
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.transform.SetPositionAndRotation(pos, rot);
            cube.transform.SetParent(parent);
            return cube;
        }
        return Instantiate(prefab, pos, rot, parent);
    }

    private void EnsureRigidbody(GameObject go)
    {
        if (!go.TryGetComponent<Rigidbody>(out var rb))
        {
            rb = go.AddComponent<Rigidbody>();
            rb.mass = 1f;
        }
    }

    private void EnsureDieRuntime(GameObject go, PlayerId owner, DieType type)
    {
        if (!attachDieRuntime) return;
        if (!go.TryGetComponent<DieRuntime>(out var dr))
        {
            dr = go.AddComponent<DieRuntime>();
        }
        dr.owner = owner;
        dr.dieType = type;
        dr.CacheCurrentPlacement();
        dr.SetSpawnAnchorFromCurrent();
    }

    public void RollDiceForPlayer(PlayerId player, IList<GameObject> dice)
    {
        Vector3 forward = player == PlayerId.PlayerOne ? Vector3.back : Vector3.forward;
        foreach (var die in dice)
        {
            if (die == null) continue;
            if (!die.TryGetComponent<Rigidbody>(out var rb)) continue;

            die.transform.SetParent(null);

            Vector3 force = forward * tossZ + Vector3.up * tossY;

            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.AddForce(force, ForceMode.Impulse);
            Vector3 torqueAxis = new Vector3(1f, 1f, 1f).normalized;
            rb.AddTorque(torqueAxis * torqueMagnitude, ForceMode.Impulse);
        }
    }

    public bool IsDieSettled(Rigidbody rb)
    {
        return rb.velocity.magnitude < linearEpsilon && rb.angularVelocity.magnitude < angularEpsilon;
    }

    public DieFaceResult SampleFaceUpPlaceholder(GameObject die, DieType dieType)
    {
        if (dieType == DieType.War)
        {
            var face = (WarFace)Random.Range(1, 7);
            return DieFaceUtils.FromWarFace(face, die);
        }
        else
        {
            var values = System.Enum.GetValues(typeof(SpellFace));
            var random = (SpellFace)values.GetValue(Random.Range(0, values.Length));
            return DieFaceUtils.FromSpellFace(random, die);
        }
    }

    public DieFaceResult ResolveFaceByChildren(GameObject die, DieType dieType)
    {
        Transform chosen = null;
        float bestDot = -1f;
        foreach (Transform child in die.transform)
        {
            if (child.childCount > 0 && child.name.ToLowerInvariant().Contains("faces"))
            {
                foreach (Transform face in child)
                {
                    float d = Vector3.Dot(face.up, Vector3.up);
                    if (d > bestDot)
                    {
                        bestDot = d;
                        chosen = face;
                    }
                }
            }
            else
            {
                float d = Vector3.Dot(child.up, Vector3.up);
                if (d > bestDot)
                {
                    bestDot = d;
                    chosen = child;
                }
            }
        }

        if (chosen == null)
        {
            return SampleFaceUpPlaceholder(die, dieType);
        }

        string name = chosen.name.Trim();
        if (dieType == DieType.War)
        {
            if (System.Enum.TryParse<WarFace>(name, true, out var wf))
            {
                return DieFaceUtils.FromWarFace(wf, die);
            }
            if (name.Equals("Spear", System.StringComparison.OrdinalIgnoreCase))
            {
                return DieFaceUtils.FromWarFace(WarFace.Sword, die);
            }
            return SampleFaceUpPlaceholder(die, dieType);
        }
        else
        {
            if (name.Equals("2 Gold Coins", System.StringComparison.OrdinalIgnoreCase) || name.Equals("Coins2", System.StringComparison.OrdinalIgnoreCase))
                return DieFaceUtils.FromSpellFace(SpellFace.Coins2, die);
            if (name.Equals("4 Gold Coins", System.StringComparison.OrdinalIgnoreCase) || name.Equals("Coins4", System.StringComparison.OrdinalIgnoreCase))
                return DieFaceUtils.FromSpellFace(SpellFace.Coins4, die);
            if (name.Equals("6 Gold Coins", System.StringComparison.OrdinalIgnoreCase) || name.Equals("Coins6", System.StringComparison.OrdinalIgnoreCase))
                return DieFaceUtils.FromSpellFace(SpellFace.Coins6, die);
            if (name.Equals("Skull", System.StringComparison.OrdinalIgnoreCase))
                return DieFaceUtils.FromSpellFace(SpellFace.Skull, die);
            if (name.Equals("Thief", System.StringComparison.OrdinalIgnoreCase))
                return DieFaceUtils.FromSpellFace(SpellFace.Thief, die);
            if (name.Equals("Empty", System.StringComparison.OrdinalIgnoreCase))
                return DieFaceUtils.FromSpellFace(SpellFace.Empty, die);
            if (System.Enum.TryParse<SpellFace>(name, true, out var sf))
                return DieFaceUtils.FromSpellFace(sf, die);
            return SampleFaceUpPlaceholder(die, dieType);
        }
    }
}
// END

// ==================== File: Assets/Scripts/Managers/DiceSelectionManager.cs ====================
// BEGIN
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
            if (!die.TryGetComponent<DieRuntime>(out var runtime)) return;
            if (runtime.owner != activePlayer) return;
            if (runtime.isFinalized) return;

            int current = activePlayer == PlayerId.PlayerOne ? karen.PlayerOnePrimaryChosenList.Count : karen.PlayerTwoPrimaryChosenList.Count;

            if (!runtime.isSelected)
            {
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
        Transform slot = karen.GetChosenSlotFor(runtime.owner, runtime.dieType);
        die.transform.SetParent(slot);
        die.transform.position = slot.position;
        var e = die.transform.eulerAngles;
        die.transform.rotation = Quaternion.Euler(e.x, 0f, e.z);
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
        runtime.RestorePlacement();
    }

    public void Proceed(PlayerId player)
    {
        if (player == PlayerId.PlayerOne)
        {
            FinalizeSelectedDice(karen.PlayerOnePrimaryChosenList);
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
        var selectedSet = new System.Collections.Generic.HashSet<GameObject>();
        foreach (var r in selected) if (r.source != null) selectedSet.Add(r.source);

        foreach (var die in allDice)
        {
            if (die == null) continue;
            if (!die.TryGetComponent<DieRuntime>(out var rt)) continue;
            if (rt.isFinalized) continue;
            if (selectedSet.Contains(die)) continue;

            rt.RestoreToSpawn();
            rt.SetKinematic(false);
        }
    }
}
// END

// ==================== File: Assets/Scripts/Managers/ThessaTurnManagerScript.cs ====================
// BEGIN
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

    public Phase currentPhase = Phase.A0_DiceInstantiated;

    [SerializeField] private DoniUIMasterScript ui;
    [SerializeField] private DerekDiceManagerScript derek;
    [SerializeField] private KarenHRManagerScript karen;
    [SerializeField] private DiceSelectionManager selection;

    private struct RollingWatch
    {
        public GameObject die;
        public Rigidbody rb;
        public PlayerId player;
        public DieType dieType;
    }
    private readonly System.Collections.Generic.List<RollingWatch> rolling = new System.Collections.Generic.List<RollingWatch>();

    [SerializeField] private float secondRollAutoFinalizeDelay = 2f;
    private float lastSecondRollClickTimeP1 = -999f;
    private float lastSecondRollClickTimeP2 = -999f;

    private void Awake()
    {
        if (ui == null) ui = FindObjectOfType<DoniUIMasterScript>();
        if (derek == null) derek = FindObjectOfType<DerekDiceManagerScript>();
        if (karen == null) karen = FindObjectOfType<KarenHRManagerScript>();
        if (selection == null) selection = FindObjectOfType<DiceSelectionManager>();
    }

    private void Start()
    {
        LogPhase(currentPhase);
        SetButtonsForPhase(currentPhase);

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
                ui.DisableAllButtons();
                ui.SetInteractable(ui.toDiceResolutionPhase, IsResolutionReady());
                break;
            case Phase.D1_BuildBattleLists:
                break;
            case Phase.D2_ResolutionReady:
                break;
        }
    }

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
        Transition(Phase.C2_SecondRoll_P1);
    }

    public void OnToResolution()
    {
        Debug.Log("[Thessa] To Dice Resolution Phase");
        Transition(Phase.D1_BuildBattleLists);

        karen.BuildFinalBattleLists();
        karen.ReorderChosenRowByFinalBattleLists();

        Debug.Log("[Thessa] Dice Resolution Phase is ready to execute.");
        Transition(Phase.D2_ResolutionReady);
    }

    private System.Collections.Generic.List<GameObject> GetNonFinalizedDice(PlayerId player)
    {
        var list = player == PlayerId.PlayerOne ? karen.PlayerOneInstantiatedList : karen.PlayerTwoInstantiatedList;
        var result = new System.Collections.Generic.List<GameObject>();
        foreach (var die in list)
        {
            if (die == null) continue;
            if (!die.TryGetComponent<DieRuntime>(out var rt)) continue;
            if (rt.isFinalized) continue;
            result.Add(die);
        }
        return result;
    }

    private void RegisterRolling(PlayerId player, System.Collections.Generic.IList<GameObject> dice)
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
        for (int i = rolling.Count - 1; i >= 0; i--)
        {
            var item = rolling[i];
            if (item.die == null || item.rb == null)
            {
                rolling.RemoveAt(i);
                continue;
            }
            float clickTime = item.player == PlayerId.PlayerOne ? lastSecondRollClickTimeP1 : lastSecondRollClickTimeP2;
            if (Time.time - clickTime < secondRollAutoFinalizeDelay) continue;

            if (!derek.IsDieSettled(item.rb)) continue;

            var res = derek.ResolveFaceByChildren(item.die, item.dieType);
            if (item.player == PlayerId.PlayerOne)
            {
                karen.PlayerOneFinalFacesList.Add(res);
            }
            else
            {
                karen.PlayerTwoFinalFacesList.Add(res);
            }

            var slot = karen.GetChosenSlotFor(item.player, item.dieType);
            if (slot != null)
            {
                item.die.transform.SetParent(slot);
                item.die.transform.position = slot.position;
                var e = item.die.transform.eulerAngles;
                item.die.transform.rotation = Quaternion.Euler(e.x, 0f, e.z);
            }

            if (item.die.TryGetComponent<DieRuntime>(out var rt))
            {
                rt.isFinalized = true;
                rt.SetKinematic(true);
            }

            Debug.Log($"[Thessa] Auto-finalized die for {item.player}: {res.faceName} (fv={res.fv}).");
            rolling.RemoveAt(i);
        }

        UpdateResolutionReadiness(false);
    }

    private bool lastResolutionReady = false;
    private bool IsResolutionReady()
    {
        int total = karen.PlayerOneFinalFacesList.Count + karen.PlayerTwoFinalFacesList.Count;
        return total == 12;
    }

    private void UpdateResolutionReadiness(bool onPhaseChange)
    {
        if (ui == null) return;
        if (currentPhase != Phase.C2_SecondRoll_P1) return;

        bool ready = IsResolutionReady();
        if (ready != lastResolutionReady)
        {
            ui.SetInteractable(ui.toDiceResolutionPhase, ready);
            if (ready)
            {
                Debug.Log("[Thessa] Resolution ready: total final faces = 12. You can proceed.");
            }
            else if (onPhaseChange)
            {
                Debug.Log("[Thessa] Resolution not ready yet: waiting for more final faces.");
            }
            lastResolutionReady = ready;
        }
    }
}
// END

// ==================== File: Assets/Scripts/Managers/KarenHRManagerScript.cs ====================
// BEGIN
// ==============================================
// KarenHRManagerScript — Lists & Positions Manager
// ----------------------------------------------
// Independent structures: maintains dice lists and placeholder positions.
// PC-only. Placeholders created at runtime if none provided (see comments).
// ==============================================

using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Eloredeen.Dice;

public class KarenHRManagerScript : MonoBehaviour
{
    public System.Collections.Generic.List<GameObject> PlayerOneInstantiatedList = new System.Collections.Generic.List<GameObject>();
    public System.Collections.Generic.List<GameObject> PlayerTwoInstantiatedList = new System.Collections.Generic.List<GameObject>();

    public System.Collections.Generic.List<DieFaceResult> PlayerOnePrimaryChosenList = new System.Collections.Generic.List<DieFaceResult>();
    public System.Collections.Generic.List<DieFaceResult> PlayerTwoPrimaryChosenList = new System.Collections.Generic.List<DieFaceResult>();

    public System.Collections.Generic.List<Transform> PlayerOneWarDieInstantiatePositionsList = new System.Collections.Generic.List<Transform>();
    public System.Collections.Generic.List<Transform> PlayerTwoWarDieInstantiatePositionsList = new System.Collections.Generic.List<Transform>();

    public System.Collections.Generic.List<Transform> PlayerOneChosensPositions = new System.Collections.Generic.List<Transform>();
    public System.Collections.Generic.List<Transform> PlayerTwoChosensPositions = new System.Collections.Generic.List<Transform>();

    public System.Collections.Generic.List<DieFaceResult> PlayerOneFinalFacesList = new System.Collections.Generic.List<DieFaceResult>();
    public System.Collections.Generic.List<DieFaceResult> PlayerTwoFinalFacesList = new System.Collections.Generic.List<DieFaceResult>();

    public System.Collections.Generic.List<DieFaceResult> PlayerOneFinalBattleList = new System.Collections.Generic.List<DieFaceResult>();
    public System.Collections.Generic.List<DieFaceResult> PlayerTwoFinalBattleList = new System.Collections.Generic.List<DieFaceResult>();

    public System.Collections.Generic.List<Transform> PlayerOneBattleLinePositions = new System.Collections.Generic.List<Transform>();
    public System.Collections.Generic.List<Transform> PlayerTwoBattleLinePositions = new System.Collections.Generic.List<Transform>();

    [SerializeField] private int battleSlots = 9;
    [SerializeField] private float battleXStart = 1.06f;
    [SerializeField] private float battleXEnd = -1.06f;
    [SerializeField] private float battleY = 0.087f;
    [SerializeField] private float battleZ_P1 = 1.095f;
    [SerializeField] private float battleZ_P2 = -1.095f;

    [SerializeField] private GameObject battleWarPrefab;
    [SerializeField] private GameObject battleSpellPrefab;

    [SerializeField] private int placeholderSpawnSlots = 6;
    [SerializeField] private float placeholderSpacing = 1.25f;
    [SerializeField] private UnityEngine.Vector3 p1SpawnOrigin = new UnityEngine.Vector3(-3f, 0f, -2f);
    [SerializeField] private UnityEngine.Vector3 p2SpawnOrigin = new UnityEngine.Vector3( 3f, 0f,  2f);
    [SerializeField] private UnityEngine.Vector3 chosenOriginP1 = new UnityEngine.Vector3(-3f, 0f, -4f);
    [SerializeField] private UnityEngine.Vector3 chosenOriginP2 = new UnityEngine.Vector3( 3f, 0f,  4f);

    public void RegisterInstantiatedDie(PlayerId player, GameObject die)
    {
        if (player == PlayerId.PlayerOne) PlayerOneInstantiatedList.Add(die);
        else PlayerTwoInstantiatedList.Add(die);
    }

    public Transform GetNextSpawnPosition(PlayerId player, DieType dieType)
    {
        var list = player == PlayerId.PlayerOne ? PlayerOneWarDieInstantiatePositionsList : PlayerTwoWarDieInstantiatePositionsList;
        EnsureSpawnPlaceholders(list, player);
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] == null) continue;
            if (list[i].childCount == 0) return list[i];
        }
        return list[0];
    }

    public Transform GetNextChosenPosition(PlayerId player)
    {
        var list = player == PlayerId.PlayerOne ? PlayerOneChosensPositions : PlayerTwoChosensPositions;
        EnsureChosenPlaceholders(list, player);
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] == null) continue;
            if (list[i].childCount == 0) return list[i];
        }
        return list[0];
    }

    public Transform GetChosenSlotFor(PlayerId player, DieType type)
    {
        var list = player == PlayerId.PlayerOne ? PlayerOneChosensPositions : PlayerTwoChosensPositions;
        EnsureChosenPlaceholders(list, player);
        if (list == null || list.Count == 0) return null;

        if (type == DieType.Spell)
        {
            if (list.Count >= 9 && list[8] != null) return list[8];
            return list[list.Count - 1];
        }
        else
        {
            int limit = Mathf.Max(0, list.Count - 1);
            for (int i = 0; i < limit; i++)
            {
                var t = list[i]; if (t == null) continue;
                if (t.childCount == 0) return t;
            }
            return list[0];
        }
    }

    public void ClearAllLists()
    {
        PlayerOneInstantiatedList.Clear();
        PlayerTwoInstantiatedList.Clear();
        PlayerOnePrimaryChosenList.Clear();
        PlayerTwoPrimaryChosenList.Clear();
        PlayerOneFinalFacesList.Clear();
        PlayerTwoFinalFacesList.Clear();
        PlayerOneFinalBattleList.Clear();
        PlayerTwoFinalBattleList.Clear();
    }

    public void BuildFinalBattleLists()
    {
        PlayerOneFinalBattleList = PlayerOneFinalFacesList
            .OrderBy(r => r.fv)
            .ToList();
        PlayerTwoFinalBattleList = PlayerTwoFinalFacesList
            .OrderBy(r => r.fv)
            .ToList();
    }

    public void ReorderChosenRowByFinalBattleLists()
    {
        EnsureChosenPlaceholders(PlayerOneChosensPositions, PlayerId.PlayerOne);
        EnsureChosenPlaceholders(PlayerTwoChosensPositions, PlayerId.PlayerTwo);

        ReorderForPlayer(PlayerId.PlayerOne, PlayerOneFinalBattleList, PlayerOneChosensPositions);
        ReorderForPlayer(PlayerId.PlayerTwo, PlayerTwoFinalBattleList, PlayerTwoChosensPositions);
    }

    private void ReorderForPlayer(PlayerId player, System.Collections.Generic.List<DieFaceResult> sortedFinals, System.Collections.Generic.List<Transform> chosenSlots)
    {
        if (sortedFinals == null || chosenSlots == null || chosenSlots.Count == 0) return;

        var wars = sortedFinals.Where(r => r.dieType == DieType.War && r.source != null).ToList();
        var spell = sortedFinals.FirstOrDefault(r => r.dieType == DieType.Spell && r.source != null);

        int maxWarSlots = Mathf.Min(8, chosenSlots.Count - 1);
        for (int i = 0; i < maxWarSlots && i < wars.Count; i++)
        {
            var res = wars[i];
            var slot = chosenSlots[i];
            if (slot == null || res.source == null) continue;
            res.source.transform.SetParent(slot);
            res.source.transform.position = slot.position;
            var e = res.source.transform.eulerAngles;
            res.source.transform.rotation = Quaternion.Euler(e.x, 0f, e.z);
        }

        if (!spell.Equals(default(DieFaceResult)))
        {
            int spellIndex = Mathf.Min(chosenSlots.Count - 1, 8);
            if (spellIndex >= 0 && spellIndex < chosenSlots.Count)
            {
                var slot9 = chosenSlots[spellIndex];
                if (slot9 != null && spell.source != null)
                {
                    spell.source.transform.SetParent(slot9);
                    spell.source.transform.position = slot9.position;
                    var e = spell.source.transform.eulerAngles;
                    spell.source.transform.rotation = Quaternion.Euler(e.x, 0f, e.z);
                }
            }
        }
    }

    public void PlaceFinalBattleDiceOnField() { /* legacy not used in current flow */ }
    public void RespawnBattleDiceOrdered() { /* legacy not used in current flow */ }

    private void EnsureSpawnPlaceholders(System.Collections.Generic.List<Transform> target, PlayerId player)
    {
        if (target.Count > 0) return;
        float[] xOffsets = new float[] { 0.275f, 0f, -0.275f };
        float[] zOffsetsP1 = new float[] { 3.00f, 3.25f };
        float y = 1f;
        float[] zOffsets = player == PlayerId.PlayerOne ? zOffsetsP1 : new float[] { -zOffsetsP1[0], -zOffsetsP1[1] };

        int slotIndex = 0;
        for (int rz = 0; rz < zOffsets.Length; rz++)
        {
            for (int cx = 0; cx < xOffsets.Length; cx++)
            {
                slotIndex++;
                var go = new GameObject($"{player}_SpawnSlot_{slotIndex}");
                go.transform.SetParent(transform);
                go.transform.position = new Vector3(xOffsets[cx], y, zOffsets[rz]);
                target.Add(go.transform);
            }
        }
    }

    private void EnsureChosenPlaceholders(System.Collections.Generic.List<Transform> target, PlayerId player)
    {
        if (target.Count > 0) return;
        int count = Mathf.Max(1, battleSlots);
        float z = player == PlayerId.PlayerOne ? battleZ_P1 : battleZ_P2;
        float step = (battleXEnd - battleXStart) / (count - 1);
        for (int i = 0; i < count; i++)
        {
            float x = battleXStart + i * step;
            var go = new GameObject($"{player}_ChosenSlot_{i+1}");
            go.transform.SetParent(transform);
            go.transform.position = new Vector3(x, battleY, z);
            target.Add(go.transform);
        }
    }

    private void EnsureBattleLinePlaceholders(PlayerId player)
    {
        var list = player == PlayerId.PlayerOne ? PlayerOneBattleLinePositions : PlayerTwoBattleLinePositions;
        if (list.Count > 0) return;

        int count = Mathf.Max(1, battleSlots);
        float z = player == PlayerId.PlayerOne ? battleZ_P1 : battleZ_P2;
        float step = (battleXEnd - battleXStart) / (count - 1);
        for (int i = 0; i < count; i++)
        {
            float x = battleXStart + i * step;
            var go = new GameObject($"{player}_BattleSlot_{i+1}");
            go.transform.SetParent(transform);
            go.transform.position = new Vector3(x, battleY, z);
            list.Add(go.transform);
        }
    }
}
// END

#endif
