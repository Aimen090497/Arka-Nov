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

    // -------------------- Instantiation --------------------

    private void Awake()
    {
        // Auto-wire karen if not set
        if (karen == null) karen = FindObjectOfType<KarenHRManagerScript>();

        // Try auto-wire player info scripts if not set
        if (playerOneInfo == null || playerTwoInfo == null)
        {
            var infos = FindObjectsOfType<PlayerInfoScript>();
            foreach (var info in infos)
            {
                // Heuristic: by GameObject name contains "PlayerOne" or "PlayerTwo"
                var n = info.gameObject.name.ToLowerInvariant();
                if (playerOneInfo == null && n.Contains("playerone")) playerOneInfo = info;
                else if (playerTwoInfo == null && n.Contains("playertwo")) playerTwoInfo = info;
            }
        }

        if (instantiateOnAwake && karen != null)
        {
            // Determine counts from PlayerInfo if available; else use defaults
            int p1War = playerOneInfo ? Mathf.Max(0, playerOneInfo.startingWarDice) : defaultWarDicePerPlayer;
            bool p1Spell = playerOneInfo ? playerOneInfo.hasSpellDie : defaultIncludeSpellDie;
            int p2War = playerTwoInfo ? Mathf.Max(0, playerTwoInfo.startingWarDice) : defaultWarDicePerPlayer;
            bool p2Spell = playerTwoInfo ? playerTwoInfo.hasSpellDie : defaultIncludeSpellDie;

            // Instantiate and register dice for both players so lists are populated at start
            InstantiateStartingDice(PlayerId.PlayerOne, p1War, p1Spell);
            InstantiateStartingDice(PlayerId.PlayerTwo, p2War, p2Spell);
        }
    }

    public List<GameObject> InstantiateStartingDice(PlayerId player, int warDiceCount, bool includeSpellDie)
    {
        var created = new List<GameObject>(warDiceCount + (includeSpellDie ? 1 : 0));

        // War Dice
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

        // Spell Die (one per player)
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
            // Create a basic cube as placeholder if prefab not assigned.
            // PLACEHOLDER: Replace with real prefab in scene.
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
            // Persist the spawn (hand) anchor once at instantiation
            dr.SetSpawnAnchorFromCurrent();
    }

    // -------------------- Rolling --------------------

    public void RollDiceForPlayer(PlayerId player, IList<GameObject> dice)
    {
    Vector3 forward = player == PlayerId.PlayerOne ? Vector3.back : Vector3.forward; // switched: P1 Z-, P2 Z+
        foreach (var die in dice)
        {
            if (die == null) continue;
            if (!die.TryGetComponent<Rigidbody>(out var rb)) continue;

            // Detach from slot so physics can act freely
            die.transform.SetParent(null);

            // Build deterministic force: forward Z plus upward Y (no randomness)
            Vector3 force = forward * tossZ + Vector3.up * tossY;

            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.AddForce(force, ForceMode.Impulse);
            // Apply deterministic torque around a fixed axis for consistent rotation
            Vector3 torqueAxis = new Vector3(1f, 1f, 1f).normalized;
            rb.AddTorque(torqueAxis * torqueMagnitude, ForceMode.Impulse);
        }
    }

    public bool IsDieSettled(Rigidbody rb)
    {
        return rb.velocity.magnitude < linearEpsilon && rb.angularVelocity.magnitude < angularEpsilon;
    }

    // Placeholder: sample face-up result — to be implemented later with proper face detection.
    public DieFaceResult SampleFaceUpPlaceholder(GameObject die, DieType dieType)
    {
        if (dieType == DieType.War)
        {
            // Random war face placeholder
            var face = (WarFace)Random.Range(1, 7); // 1..6
            var res = DieFaceUtils.FromWarFace(face, die);
            if (die != null && die.TryGetComponent<DieRuntime>(out var rt))
            {
                res.fv = MapWarFvForPlayer(rt.owner, face);
            }
            return res;
        }
        else
        {
            var values = System.Enum.GetValues(typeof(SpellFace));
            var random = (SpellFace)values.GetValue(Random.Range(0, values.Length));
            return DieFaceUtils.FromSpellFace(random, die);
        }
    }

    // Try to resolve face by checking child transforms with correct names; picks the child
    // whose up vector is most aligned with world up. Requires face children to be named
    // as per spec (Arrow, Sword, Catapult, Shield, Armor, Tower) or (Coins2, Coins4, Coins6, Skull, Thief, Empty).
    public DieFaceResult ResolveFaceByChildren(GameObject die, DieType dieType)
    {
        Transform chosen = null;
        float bestDot = -1f;
        foreach (Transform child in die.transform)
        {
            // If faces are grouped under a child (e.g., "Faces"), iterate recursively first level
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
            return SampleFaceUpPlaceholder(die, dieType); // fallback (will apply owner mapping as needed)
        }

        string name = chosen.name.Trim();
        if (dieType == DieType.War)
        {
            WarFace target;
            if (System.Enum.TryParse<WarFace>(name, true, out var wf))
            {
                target = wf;
            }
            else if (name.Equals("Spear", System.StringComparison.OrdinalIgnoreCase))
            {
                target = WarFace.Sword;
            }
            else
            {
                return SampleFaceUpPlaceholder(die, dieType);
            }

            var res = DieFaceUtils.FromWarFace(target, die);
            if (die != null && die.TryGetComponent<DieRuntime>(out var rt2))
            {
                res.fv = MapWarFvForPlayer(rt2.owner, target);
            }
            return res;
        }
        else
        {
            // Normalize Coins2/4/6 variations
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

    // Map War face values by player: PlayerOne uses default 1..6; PlayerTwo uses Shield:1, Armor:2, Tower:3, Arrow:4, Sword:5, Catapult:6
    private int MapWarFvForPlayer(PlayerId owner, WarFace face)
    {
        if (owner == PlayerId.PlayerTwo)
        {
            switch (face)
            {
                case WarFace.Shield:   return 1;
                case WarFace.Armor:    return 2;
                case WarFace.Tower:    return 3;
                case WarFace.Arrow:    return 4;
                case WarFace.Sword:    return 5;
                case WarFace.Catapult: return 6;
                default: return (int)face;
            }
        }
        // PlayerOne (default mapping)
        return (int)face;
    }
}
