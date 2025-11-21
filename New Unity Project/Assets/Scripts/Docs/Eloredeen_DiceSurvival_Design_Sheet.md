# Eloredeen — Dice Survival (Unity 6)

Version: 0.1 • Date: 2025-11-02

Author: Spec from WorkLoad.txt (structured by assistant)

---

## 1) Summary

A 1v1, turn-based dice survival game. Each turn is split into phases with controlled UI button flow. Dice are 6-faced prefabs instantiated at runtime and rolled using physics. Players perform two roll cycles (with a selection step after the first roll), then the game proceeds to a resolution prep phase. A subsequent “Dice Resolution Phase” (battle logic) will use the ordered results.

Key terms
- PlayerX: refers to either PlayerOne or PlayerTwo.
- fv: per-face numeric value used for ordering in battle lists (not necessarily damage).

---

## 2) Core Gameplay Loop (high level)

1. Pre-Phase A-0: Instantiate dice for both players.
2. Phase A-1: PlayerOne First Roll.
3. Phase A-2.1: PlayerOne selects 0–6 dice by clicking (toggle selection).
4. Phase A-2.2: ProceedP1 moves selected dice to PlayerOneFinalFacesList.
5. Phase B-1: PlayerTwo First Roll.
6. Phase B-2.1: PlayerTwo selects 0–6 dice.
7. Phase B-2.2: ProceedP2 moves selected dice to PlayerTwoFinalFacesList.
8. Phase C-1: PlayerTwo Second Roll (auto finalize results to PlayerTwoFinalFacesList).
9. Phase C-2: PlayerOne Second Roll (auto finalize results to PlayerOneFinalFacesList).
10. Phase D-1: When both final lists contain 12 faces total, enable ToDiceResolutionPhase.
    - Sort each player’s final results by fv into PlayerOneFinalBattleList and PlayerTwoFinalBattleList.
11. Phase D-2: Console/log announces: “Dice Resolution Phase is ready to execute.”
12. Next turn: Starting player switches (P2 then P1 twice, etc., alternating per turn).

---

## 3) GameObjects and Scripts (owners and responsibilities)

### 3.1 PlayerXInfoScript (on each Player GameObject: PlayerOne, PlayerTwo)
Inspector-visible fields (read/write by other scripts):
- playerName: string
- health: int
- isAlive: bool
- startingDice: List<int> (counts per type or IDs; see Assumptions)
- goldVault: int

Notes
- Keep health ≥ 0; isAlive reflects health > 0.
- Provide simple getters/setters or public fields with [SerializeField] as needed.

### 3.2 GameplayScript (on GameManager)
- Owns/controls the canvas UI state and button enable/disable flow.
- Coordinates with ThessaTurnManagerScript for phase progression.
- Coordinates with DerekDiceManagerScript for rolling.
- Coordinates with KarenHRManagerScript for lists/placements.
- Coordinates with DoniUIMasterScript for UI wiring (or holds direct refs).

### 3.3 DoniUIMasterScript (on Donatello)
- Holds references to UI elements (player name labels, HP sliders, gold vault text, selection boxes, and 7 buttons):
  - First Roll P1, First Roll P2, ProceedP1, ProceedP2, SecondRoll P1, SecondRoll2, ToDiceResolutionPhase
- Exposes methods to set interactable/visible state in the required order.
- Displays player stats synchronized with PlayerXInfoScript.

### 3.4 KarenHRManagerScript (on Karen)
Create and maintain the following lists:
- Instantiated dice per player:
  - PlayerOneInstantiatedList: List<GameObject>
  - PlayerTwoInstantiatedList: List<GameObject>
- Primary chosen faces (after first roll, via click):
  - PlayerOnePrimaryChosenList: List<string> (face names) or List<DieFaceResult>
  - PlayerTwoPrimaryChosenList: List<string> (face names) or List<DieFaceResult>
- Position banks (transforms/positions):
  - PlayerOneWarDieInstantiatePositionsList: List<Transform> (or List<Vector3>)
  - PlayerTwoWarDieInstantiatePositionsList: List<Transform> (or List<Vector3>)
  - PlayerOneChosensPositions: List<Transform> (or List<Vector3>)
  - PlayerTwoChosensPositions: List<Transform> (or List<Vector3>)
- Final faces (per player, after both rolls):
  - PlayerOneFinalFacesList: List<DieFaceResult>
  - PlayerTwoFinalFacesList: List<DieFaceResult>
- Final battle lists (ordered by fv):
  - PlayerOneFinalBattleList: List<DieFaceResult>
  - PlayerTwoFinalBattleList: List<DieFaceResult>

Notes
- If strings are used for faces, keep a shared mapping to fv. Prefer a typed struct/class for robustness (see §5.3).

### 3.5 DerekDiceManagerScript (on Derek)
- Instantiates dice prefabs and names them:
  - War dice P1: PlayerOneWarDie-1, PlayerOneWarDie-2, ...
  - War/Spell dice P2: e.g., PlayerTwoWarDie-1, PlayerTwoSpellDie
- Rolls dice using physics (Rigidbody): AddForce/AddTorque based on inspector parameters (see §6):
  - TossPowerLinear, TossPowerAngular, directions: P1 forward Z+, P2 forward Z-, Up Y+
- Detects settled dice (velocity/angVel below small thresholds) and resolves face-up result.
- Emits DieFaceResult objects.

### 3.6 ThessaTurnManagerScript (on Thessa)
- Manages phase state machine (A-0 through D-2), advancing only when prerequisites are satisfied.
- Validates conditions, e.g., PlayerOne has ≥ 3 dice before First Roll P1.
- Triggers UI button activation/deactivation strictly in sequence.
- Assembles final lists and signals readiness for resolution.

---

## 4) UI Layout and Button Flow

UI Elements
- Player panels: Name, HP (slider), Gold Vault, small status box per player.
- 7 Buttons (exact labels per spec):
  1) First Roll P1
  2) First Roll P2
  3) ProceedP1
  4) ProceedP2
  5) SecondRoll P1
  6) SecondRoll2 (PlayerTwo)
  7) ToDiceResolutionPhase

Activation order and rules
- Only the relevant button for the current phase is enabled; all others disabled.
- After a First Roll, selection UI for that player is enabled (phase A-2.1 or B-2.1), then Proceed button becomes enabled.
- Second rolls do not include selection; results automatically go to the player’s FinalFacesList.
- ToDiceResolutionPhase only becomes enabled when both PlayerOneFinalFacesList and PlayerTwoFinalFacesList contain a total of 12 faces (6 per player assumed).

---

## 5) Dice System

### 5.1 Types
- WarDie (Type One)
- SpellDie (Type Two; one per player)

### 5.2 WarDie Faces and fv
- Arrow: Deals 1 damage; countered by Shield, Armor, Tower; blocks 0; fv=1
- Sword: Deals 1 damage; countered by Armor, Tower; blocks 0; fv=2
- Catapult: Deals 2 damage; countered by Tower; blocks 0; fv=3
- Shield: Blocks 1 vs Arrow; deals 0; fv=4
- Armor: Blocks 1 vs Arrow or Spear (interpreted as Sword per spec’s context); fv=5
- Tower: Blocks 2 vs any attack; fv=6

Notes
- The specification mentions “Spear” once; we map it to Sword for consistency.

### 5.3 SpellDie Faces and fv
- 2 Gold Coins: +2 to player’s goldVault; fv=9
- 4 Gold Coins: +4 to goldVault; fv=9
- 6 Gold Coins: +6 to goldVault; fv=9
- Skull: −1 health; fv=9
- Thief: Gain as much as opponent earned this turn; fv=9
- Empty: No effect; fv=9

### 5.4 Suggested data model
```csharp
public enum DieType { War, Spell }
public enum WarFace { Arrow=1, Sword=2, Catapult=3, Shield=4, Armor=5, Tower=6 }
public enum SpellFace { Coins2, Coins4, Coins6, Skull, Thief, Empty }

[System.Serializable]
public struct DieFaceResult {
    public DieType dieType;
    public string faceName;   // e.g., "Arrow", "Coins4"
    public int fv;            // ordering key (1..6 for War; 9 for Spell)
    public int amount;        // damage/blocks/coins if applicable
    public GameObject source; // optional link to die GameObject
}
```

---

## 6) Rolling Mechanics (Physics)

Inspector-exposed parameters (tunable):
- TossPowerLinear: Vector3 or float magnitude applied along forward (Z+/Z−) and Y+
- TossPowerAngular: Vector3 torque
- Forward directions:
  - PlayerOne: +Z
  - PlayerTwo: −Z
  - Up: +Y
- Settle thresholds: linearSpeedEpsilon, angularSpeedEpsilon (e.g., 0.05–0.2), settleTime window
- Roll timeout failsafe: maxRollDuration per die; if exceeded, force settle and sample face

Implementation notes
- Apply randomized slight variance to forces/torques for natural feel.
- Use colliders and proper die mesh/box collider alignment to read top face.

---

## 7) Selection Mechanics (First Roll only)

- After First Roll, player can click dice to toggle selection (raycast from camera to die collider).
- On select: add result to PlayerXPrimaryChosenList and move the die to PlayerXChosensPositions next free slot; store previous position/rotation.
- On deselect: remove from PrimaryChosenList and return die to its exact previous position/rotation.
- ProceedPx moves all PrimaryChosenList entries into PlayerXFinalFacesList.

---

## 8) Data Structures (Full List)

- PlayerOneInstantiatedList: List<GameObject>
- PlayerTwoInstantiatedList: List<GameObject>
- PlayerOnePrimaryChosenList: List<DieFaceResult> (or List<string> + mapping)
- PlayerTwoPrimaryChosenList: List<DieFaceResult>
- PlayerOneWarDieInstantiatePositionsList: List<Transform>
- PlayerTwoWarDieInstantiatePositionsList: List<Transform>
- PlayerOneChosensPositions: List<Transform>
- PlayerTwoChosensPositions: List<Transform>
- PlayerOneFinalFacesList: List<DieFaceResult>
- PlayerTwoFinalFacesList: List<DieFaceResult>
- PlayerOneFinalBattleList: List<DieFaceResult>
- PlayerTwoFinalBattleList: List<DieFaceResult>

---

## 9) Naming Convention (Dice Instances)

- PlayerOneWarDie-1, PlayerOneWarDie-2, ...
- PlayerTwoWarDie-1, PlayerTwoWarDie-2, ...
- PlayerOneSpellDie, PlayerTwoSpellDie

---

## 10) Resolution Prep (Phase D-1/D-2)

Prerequisite
- Both PlayerOneFinalFacesList and PlayerTwoFinalFacesList populated so total entries = 12 (6 per player assumed).

Steps
1. Enable ToDiceResolutionPhase button.
2. Build PlayerOneFinalBattleList by sorting PlayerOneFinalFacesList by fv ascending (1→6, 9 for spell faces placed at end).
3. Build PlayerTwoFinalBattleList similarly.
4. Log: "Dice Resolution Phase is ready to execute." (Actual combat resolution to be implemented separately.)

Notes
- Sorting key is fv; if multiple equal fv, keep stable order by time or original index.

---

## 11) Turn Alternation

- After a full cycle, starting player switches: next turn begins with the other player.
- Example cycle: P1 first roll → P1 select → P2 first roll → P2 select → P2 second → P1 second → resolution-ready → next turn start = P2.

---

## 12) Script Contracts (inputs/outputs)

- PlayerXInfoScript
  - Inputs: none (initialized in inspector)
  - Outputs: name, health, isAlive, startingDice, goldVault
  - Success: health syncs with UI; gold changes reflected in UI

- GameplayScript
  - Inputs: UI events (buttons), phase state from Thessa
  - Outputs: enabling/disabling correct buttons; invoking roll/selection sequences
  - Errors: wrong button order disabled by default

- DoniUIMasterScript
  - Inputs: Player info; phase state; lists sizes
  - Outputs: UI text/slider updates; button interactivity

- KarenHRManagerScript
  - Inputs: dice instantiation and results from Derek; selections from clicks
  - Outputs: maintained lists, positions, final & battle lists

- DerekDiceManagerScript
  - Inputs: roll requests; toss power params
  - Outputs: DieFaceResult resolved per die; spawned GameObjects
  - Edge: handle settle detection and timeouts

- ThessaTurnManagerScript
  - Inputs: list counts; UI events
  - Outputs: phase transitions; enabling the correct next action

---

## 13) Edge Cases & Rules

- Not enough dice: Block First Roll if PlayerXInstantiatedList has < 3 dice (as specified for P1; mirror for P2 as needed).
- Zero selection allowed: Proceed with 0–6 selected dice after first roll.
- Dice never settle: apply timeout then sample nearest face; log a warning.
- Dice fall off table: respawn at last spawn position; mark as re-rolled.
- Double-click/race conditions: debounce click selection; maintain stable state.
- Health cannot go below 0; isAlive toggles on death.

---

## 14) Assumptions & Open Questions

- “Player’s Starting dice list(int)” interpreted as the initial composition per player (counts by type). We will store as List<int> or a small struct (e.g., warCount, spellCount).
- SpellDie fv is always 9; ordering places spells after war faces. If a different priority is desired, adjust fv or sorting key.
- The spec mentions “Spear” once under Armor; we treat it as Sword for blocking rules.
- Exact combat resolution (damage/blocks application) occurs in a later phase (not included here).
- Total faces = 12 implies each player contributes 6 dice faces per full turn.

---

## 15) How to Export to PDF

- In VS Code, install a Markdown PDF or Print extension (optional), then export this file to PDF.
- Or open the Markdown in a viewer that supports print-to-PDF and use Ctrl+P → Save as PDF.

File: `Assets/Scripts/Docs/Eloredeen_DiceSurvival_Design_Sheet.md`
