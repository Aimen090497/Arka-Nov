// ==============================================
// PlayerInfoScript — Per-player data container
// ----------------------------------------------
// Serialized fields visible in Inspector; accessible by other scripts.
// ==============================================

using UnityEngine;

public class PlayerInfoScript : MonoBehaviour
{
    [Header("Identity & Status")]
    public string playerName = "Player";
    public int health = 26;
    public bool isAlive = true;

    [Header("Starting Dice (counts or IDs)")]
    [Tooltip("Interpretation: composition of starting dice. Keep simple for now (e.g., number of War dice).")]
    public int startingWarDice = 5; // 5 War + 1 Spell = 6 total dice per player
    [Tooltip("Each player has exactly one Spell die as per spec.")]
    public bool hasSpellDie = true;

    [Header("Economy")]
    public int goldVault = 0;

    // -------------- Helpers --------------
    public void AddGold(int amount)
    {
        goldVault = Mathf.Max(0, goldVault + amount);
    }

    public void ApplyDamage(int amount)
    {
        health = Mathf.Max(0, health - Mathf.Max(0, amount));
        isAlive = health > 0;
    }

    public void Heal(int amount)
    {
        health = Mathf.Max(0, health + Mathf.Max(0, amount));
    }
}
