// ==============================================
// Eloredeen — Dice Survival (PC) — Data Types
// ----------------------------------------------
// Independent structures for dice system and players.
// Keep this file free of scene wiring. Safe to reuse.
// ==============================================

using System;
using UnityEngine;

namespace Eloredeen.Dice
{
    // Identify which player owns a die or action.
    public enum PlayerId { PlayerOne = 0, PlayerTwo = 1 }

    // Two dice families.
    public enum DieType { War = 0, Spell = 1 }

    // War faces with fv ordering as per spec
    public enum WarFace
    {
        Arrow   = 1, // Deals 1 dmg; countered by Shield/Armor/Tower
        Sword   = 2, // Deals 1 dmg; countered by Armor/Tower
        Catapult= 3, // Deals 2 dmg; countered by Tower
        Shield  = 4, // Blocks 1 (vs Arrow)
        Armor   = 5, // Blocks 1 (vs Arrow or Sword)
        Tower   = 6  // Blocks 2 (vs any)
    }

    // Spell faces (fv = 9 for ordering at the end)
    public enum SpellFace
    {
        Coins2,
        Coins4,
        Coins6,
        Skull,
        Thief,
        Empty
    }

    [Serializable]
    public struct DieFaceResult
    {
        public DieType dieType;   // War or Spell
        public string faceName;   // e.g., "Arrow", "Coins4"
        public int fv;            // ordering key (War: 1..6, Spell: 9)
        public int amount;        // coins, damage, or blocks when applicable
        public GameObject source; // optional: the die GameObject

        public override string ToString()
        {
            return $"{dieType}:{faceName} (fv={fv}, amt={amount})";
        }
    }

    public static class DieFaceUtils
    {
        // Convert WarFace to a DieFaceResult baseline. Amount field represents damage or block nominal value.
        public static DieFaceResult FromWarFace(WarFace face, GameObject source = null)
        {
            int amount = face switch
            {
                WarFace.Arrow    => 1, // damage
                WarFace.Sword    => 1, // damage
                WarFace.Catapult => 2, // damage
                WarFace.Shield   => 1, // block
                WarFace.Armor    => 1, // block
                WarFace.Tower    => 2, // block
                _ => 0
            };
            return new DieFaceResult
            {
                dieType = DieType.War,
                faceName = face.ToString(),
                fv = (int)face,
                amount = amount,
                source = source
            };
        }

        public static DieFaceResult FromSpellFace(SpellFace face, GameObject source = null)
        {
            int amount = face switch
            {
                SpellFace.Coins2 => 2,
                SpellFace.Coins4 => 4,
                SpellFace.Coins6 => 6,
                SpellFace.Skull  => -1, // health change
                SpellFace.Thief  => 0,  // computed later
                SpellFace.Empty  => 0,
                _ => 0
            };
            return new DieFaceResult
            {
                dieType = DieType.Spell,
                faceName = face.ToString(),
                fv = 9, // per spec, always 9 for Spell faces
                amount = amount,
                source = source
            };
        }
    }
}
