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
