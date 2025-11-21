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
    // -------------------- Instantiated Dice (per player) --------------------
    [Header("Instantiated Dice (Per Player)")]
    public List<GameObject> PlayerOneInstantiatedList = new List<GameObject>();
    public List<GameObject> PlayerTwoInstantiatedList = new List<GameObject>();

    // -------------------- Primary Chosen (faces) after First Roll -----------
    [Header("Primary Chosen Faces After First Roll (Per Player)")]
    public List<DieFaceResult> PlayerOnePrimaryChosenList = new List<DieFaceResult>();
    public List<DieFaceResult> PlayerTwoPrimaryChosenList = new List<DieFaceResult>();

    // -------------------- Position Banks (placeholder Transforms) -----------
    [Header("Instantiate Positions (War Dice) — Placeholder transforms")] 
    [Tooltip("If empty, placeholder positions will be auto-generated along +X for P1 and -X for P2.")]
    public List<Transform> PlayerOneWarDieInstantiatePositionsList = new List<Transform>();
    public List<Transform> PlayerTwoWarDieInstantiatePositionsList = new List<Transform>();

    [Header("Chosen Slots (After First Roll) — Placeholder transforms")] 
    [Tooltip("Dice moved here when selected in A-2.1/B-2.1. Auto-generated if missing.")]
    public List<Transform> PlayerOneChosensPositions = new List<Transform>();
    public List<Transform> PlayerTwoChosensPositions = new List<Transform>();

    // -------------------- Final Faces & Battle Lists ------------------------
    [Header("Final Faces (Per Player)")]
    public List<DieFaceResult> PlayerOneFinalFacesList = new List<DieFaceResult>();
    public List<DieFaceResult> PlayerTwoFinalFacesList = new List<DieFaceResult>();

    [Header("Final Battle Lists (Ordered by fv)")]
    public List<DieFaceResult> PlayerOneFinalBattleList = new List<DieFaceResult>();
    public List<DieFaceResult> PlayerTwoFinalBattleList = new List<DieFaceResult>();

    // -------------------- Battle Line Positions (Final On-Field) -----------
    [Header("Battle Line Positions (Final Field Layout)")]
    [Tooltip("Auto-generated 9-slot line along X from +1.06 to -1.06. Z mirrored for PlayerTwo.")]
    public List<Transform> PlayerOneBattleLinePositions = new List<Transform>();
    public List<Transform> PlayerTwoBattleLinePositions = new List<Transform>();

    [SerializeField] private int battleSlots = 9;
    [SerializeField] private float battleXStart = 1.06f;   // first slot X (PlayerOne)
    [SerializeField] private float battleXEnd = -1.06f;    // last slot X (PlayerOne)
    [SerializeField] private float battleY = 0.087f;
    [SerializeField] private float battleZ_P1 = 1.095f;    // PlayerOne Z
    [SerializeField] private float battleZ_P2 = -1.095f;   // PlayerTwo Z (mirror)

    [Header("Battle View Prefabs (optional)")]
    [Tooltip("Prefab used to display War faces on the battle line. If null, a cube will be created.")]
    [SerializeField] private GameObject battleWarPrefab;
    [Tooltip("Prefab used to display Spell faces on the battle line. If null, a cube will be created.")]
    [SerializeField] private GameObject battleSpellPrefab;

    // -------------------- Helpers --------------------
    [Header("Placeholder Generation Settings")] 
    [SerializeField] private int placeholderSpawnSlots = 6; // default number of spawn slots per side
    [SerializeField] private float placeholderSpacing = 1.25f; // meters between slots
    [SerializeField] private Vector3 p1SpawnOrigin = new Vector3(-3f, 0f, -2f);
    [SerializeField] private Vector3 p2SpawnOrigin = new Vector3( 3f, 0f,  2f);
    [SerializeField] private Vector3 chosenOriginP1 = new Vector3(-3f, 0f, -4f);
    [SerializeField] private Vector3 chosenOriginP2 = new Vector3( 3f, 0f,  4f);

    // --- PUBLIC API ---------------------------------------------------------

    // Register new die into the per-player list.
    public void RegisterInstantiatedDie(PlayerId player, GameObject die)
    {
        if (player == PlayerId.PlayerOne) PlayerOneInstantiatedList.Add(die);
        else PlayerTwoInstantiatedList.Add(die);
    }

    public Transform GetNextSpawnPosition(PlayerId player, DieType dieType)
    {
        // For now, War and Spell share the same lanes. Adjust later if needed.
        var list = player == PlayerId.PlayerOne ? PlayerOneWarDieInstantiatePositionsList : PlayerTwoWarDieInstantiatePositionsList;
        EnsureSpawnPlaceholders(list, player);
        // Find first free slot (no child) or cycle.
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] == null) continue;
            if (list[i].childCount == 0) return list[i];
        }
        // Fallback: return the first slot.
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

    // Return the correct chosen slot for a die type:
    // - Spell: reserve the 9th slot (index 8) when available
    // - War: first free among slots 1..8 (indices 0..7). Fallback to first slot if all taken
    public Transform GetChosenSlotFor(PlayerId player, DieType type)
    {
        var list = player == PlayerId.PlayerOne ? PlayerOneChosensPositions : PlayerTwoChosensPositions;
        EnsureChosenPlaceholders(list, player);
        if (list == null || list.Count == 0) return null;

        if (type == DieType.Spell)
        {
            if (list.Count >= 9 && list[8] != null) return list[8];
            // If we don't have 9, pick the last available as a fallback
            return list[list.Count - 1];
        }
        else
        {
            int limit = Mathf.Max(0, list.Count - 1); // reserve last for spell
            for (int i = 0; i < limit; i++)
            {
                var t = list[i]; if (t == null) continue;
                if (t.childCount == 0) return t;
            }
            // Fallback: use first slot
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

    // Build FinalBattleList ordered by fv (ascending). LINQ OrderBy is stable.
    public void BuildFinalBattleLists()
    {
        PlayerOneFinalBattleList = PlayerOneFinalFacesList
            .OrderBy(r => r.fv)
            .ToList();
        PlayerTwoFinalBattleList = PlayerTwoFinalFacesList
            .OrderBy(r => r.fv)
            .ToList();
    }

    // Reorder existing dice on the chosen rows based on the sorted FinalBattleLists.
    // No destroy/instantiate. War dice go to slots 1..8; Spell goes to slot 9.
    public void ReorderChosenRowByFinalBattleLists()
    {
        EnsureChosenPlaceholders(PlayerOneChosensPositions, PlayerId.PlayerOne);
        EnsureChosenPlaceholders(PlayerTwoChosensPositions, PlayerId.PlayerTwo);

        ReorderForPlayer(PlayerId.PlayerOne, PlayerOneFinalBattleList, PlayerOneChosensPositions);
        ReorderForPlayer(PlayerId.PlayerTwo, PlayerTwoFinalBattleList, PlayerTwoChosensPositions);
    }

    private void ReorderForPlayer(PlayerId player, List<DieFaceResult> sortedFinals, List<Transform> chosenSlots)
    {
        if (sortedFinals == null || chosenSlots == null || chosenSlots.Count == 0) return;

        // Partition
        var wars = sortedFinals.Where(r => r.dieType == DieType.War && r.source != null).ToList();
        var spell = sortedFinals.FirstOrDefault(r => r.dieType == DieType.Spell && r.source != null);

        // Place wars in indices 0..7 as available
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

        // Place spell at last slot (index 8) when present and exists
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

    // Place up to battleSlots dice from the sorted battle lists onto the battle line positions (if sources exist).
    public void PlaceFinalBattleDiceOnField()
    {
        EnsureBattleLinePlaceholders(PlayerId.PlayerOne);
        EnsureBattleLinePlaceholders(PlayerId.PlayerTwo);

        // Player One: place War dice in slots 1..8 (indices 0..7), Spell die in slot 9 (index 8)
        var p1Wars = PlayerOneFinalBattleList.Where(r => r.dieType == DieType.War).OrderBy(r => r.fv).ToList();
        int p1SpellIdx = PlayerOneFinalBattleList.FindIndex(r => r.dieType == DieType.Spell);
        int maxWarSlots = Mathf.Min(8, PlayerOneBattleLinePositions.Count - 1); // reserve last slot for spell
        for (int i = 0; i < Mathf.Min(maxWarSlots, p1Wars.Count); i++)
        {
            var res = p1Wars[i];
            if (res.source == null) continue;
            var slot = PlayerOneBattleLinePositions[i];
            res.source.transform.SetParent(slot);
            res.source.transform.position = slot.position;
        }
        if (p1SpellIdx >= 0 && PlayerOneBattleLinePositions.Count >= 9)
        {
            var resSpell = PlayerOneFinalBattleList[p1SpellIdx];
            if (resSpell.source != null)
            {
                var slot = PlayerOneBattleLinePositions[8]; // 9th slot
                resSpell.source.transform.SetParent(slot);
                resSpell.source.transform.position = slot.position;
            }
        }

        // Player Two: same rule
        var p2Wars = PlayerTwoFinalBattleList.Where(r => r.dieType == DieType.War).OrderBy(r => r.fv).ToList();
        int p2SpellIdx = PlayerTwoFinalBattleList.FindIndex(r => r.dieType == DieType.Spell);
        int maxWarSlots2 = Mathf.Min(8, PlayerTwoBattleLinePositions.Count - 1);
        for (int i = 0; i < Mathf.Min(maxWarSlots2, p2Wars.Count); i++)
        {
            var res = p2Wars[i];
            if (res.source == null) continue;
            var slot = PlayerTwoBattleLinePositions[i];
            res.source.transform.SetParent(slot);
            res.source.transform.position = slot.position;
        }
        if (p2SpellIdx >= 0 && PlayerTwoBattleLinePositions.Count >= 9)
        {
            var resSpell = PlayerTwoFinalBattleList[p2SpellIdx];
            if (resSpell.source != null)
            {
                var slot = PlayerTwoBattleLinePositions[8];
                resSpell.source.transform.SetParent(slot);
                resSpell.source.transform.position = slot.position;
            }
        }
    }

    // Destroy original dice for all entries in both FinalFaces lists and instantiate clean
    // "battle" dice/tokens at the battle line positions in fv order. Spell always at slot 9.
    public void RespawnBattleDiceOrdered()
    {
        EnsureBattleLinePlaceholders(PlayerId.PlayerOne);
        EnsureBattleLinePlaceholders(PlayerId.PlayerTwo);

        // Player One
        RespawnForPlayer(PlayerId.PlayerOne, PlayerOneFinalBattleList, PlayerOneBattleLinePositions);
        // Player Two
        RespawnForPlayer(PlayerId.PlayerTwo, PlayerTwoFinalBattleList, PlayerTwoBattleLinePositions);
    }

    private void RespawnForPlayer(PlayerId player, List<DieFaceResult> finalBattleList, List<Transform> battleSlotsList)
    {
        if (finalBattleList == null || battleSlotsList == null || battleSlotsList.Count < 9) return;

        // Destroy originals referenced by FinalFaces results
        for (int i = 0; i < finalBattleList.Count; i++)
        {
            var entry = finalBattleList[i];
            if (entry.source != null)
            {
                // Destroy the original die GameObject
                GameObject toDestroy = entry.source;
                entry.source = null; // detach reference
                finalBattleList[i] = entry; // write back updated struct
                if (toDestroy != null)
                {
                    Object.Destroy(toDestroy);
                }
            }
        }

        // Place War faces in slots 1..8 by fv, Spell in slot 9
        var warFaces = finalBattleList.Where(x => x.dieType == DieType.War).OrderBy(x => x.fv).Take(8).ToList();
        var spellFace = finalBattleList.FirstOrDefault(x => x.dieType == DieType.Spell);

        // Spawn war tokens
        for (int i = 0; i < warFaces.Count && i < 8; i++)
        {
            var slot = battleSlotsList[i];
            var go = InstantiateBattleToken(battleWarPrefab, slot.position, Quaternion.identity, slot);
            go.name = $"{player}_Battle_War_{i+1}_fv{warFaces[i].fv}";
            OrientToken(go);
        }

        // Spawn spell token at 9th slot if exists in list
        if (!spellFace.Equals(default(DieFaceResult)))
        {
            var slot9 = battleSlotsList[8];
            var go = InstantiateBattleToken(battleSpellPrefab, slot9.position, Quaternion.identity, slot9);
            go.name = $"{player}_Battle_Spell";
            OrientToken(go);
        }
    }

    private GameObject InstantiateBattleToken(GameObject prefab, Vector3 pos, Quaternion rot, Transform parent)
    {
        GameObject go;
        if (prefab == null)
        {
            go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.transform.SetPositionAndRotation(pos, rot);
            go.transform.SetParent(parent);
        }
        else
        {
            go = Object.Instantiate(prefab, pos, rot, parent);
        }

        // Ensure token doesn't simulate physics
        if (go.TryGetComponent<Rigidbody>(out var rb))
        {
            rb.isKinematic = true;
            rb.useGravity = false;
        }
        return go;
    }

    private void OrientToken(GameObject go)
    {
        var e = go.transform.eulerAngles;
        go.transform.rotation = Quaternion.Euler(e.x, 0f, e.z);
    }

    // --- INTERNAL: Placeholder creation (imaginary positions) ---------------

    private void EnsureSpawnPlaceholders(List<Transform> target, PlayerId player)
    {
        if (target.Count > 0) return;
        // Create a 3 (X) × 2 (Z) grid of spawn slots using the exact coordinates requested.
        // Rows/columns are created so the X offsets are: {+0.275, 0, -0.275}
        // Z offsets are: {3.00, 3.25} for PlayerOne and mirrored (-3.00, -3.25) for PlayerTwo
        // Y is fixed at 1.0 per spec.
        float[] xOffsets = new float[] { 0.275f, 0f, -0.275f };
        float[] zOffsetsP1 = new float[] { 3.00f, 3.25f };
        float y = 1f;

        // For PlayerTwo mirror the Z offsets
        float[] zOffsets = player == PlayerId.PlayerOne ? zOffsetsP1 : new float[] { -zOffsetsP1[0], -zOffsetsP1[1] };

        int slotIndex = 0;
        for (int rz = 0; rz < zOffsets.Length; rz++)
        {
            for (int cx = 0; cx < xOffsets.Length; cx++)
            {
                slotIndex++;
                var go = new GameObject($"{player}_SpawnSlot_{slotIndex}"); // placeholder slot
                go.transform.SetParent(transform);
                go.transform.position = new Vector3(xOffsets[cx], y, zOffsets[rz]);
                target.Add(go.transform);
            }
        }
    }

    private void EnsureChosenPlaceholders(List<Transform> target, PlayerId player)
    {
        if (target.Count > 0) return;
        // Create 9-slot line along X from +1.06 to -1.06 at Y=0.087.
        // Z is mirrored by player: +1.095 for PlayerOne, -1.095 for PlayerTwo.
        int count = Mathf.Max(1, battleSlots); // reuse battleSlots=9
        float z = player == PlayerId.PlayerOne ? battleZ_P1 : battleZ_P2;
        float step = (battleXEnd - battleXStart) / (count - 1);
        for (int i = 0; i < count; i++)
        {
            float x = battleXStart + i * step;
            var go = new GameObject($"{player}_ChosenSlot_{i+1}"); // chosen slot
            go.transform.SetParent(transform);
            go.transform.position = new Vector3(x, battleY, z);
            target.Add(go.transform);
        }
    }

    // Create the 9-slot battle line along X for the specified player.
    private void EnsureBattleLinePlaceholders(PlayerId player)
    {
        var list = player == PlayerId.PlayerOne ? PlayerOneBattleLinePositions : PlayerTwoBattleLinePositions;
        if (list.Count > 0) return;

        int count = Mathf.Max(1, battleSlots);
        float z = player == PlayerId.PlayerOne ? battleZ_P1 : battleZ_P2;
        float step = (battleXEnd - battleXStart) / (count - 1); // inclusive range from start to end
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
