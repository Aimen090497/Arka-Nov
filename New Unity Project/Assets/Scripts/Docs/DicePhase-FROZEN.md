# Dice Phase — FROZEN (Untouchable)

Date: 2025-11-03

This project’s Dice Phase has been declared stable and untouchable. Do not modify these files unless explicitly requested by the owner:

- Assets/Scripts/Runtime/DieRuntime.cs
- Assets/Scripts/Managers/DerekDiceManagerScript.cs
- Assets/Scripts/Managers/DiceSelectionManager.cs
- Assets/Scripts/Managers/ThessaTurnManagerScript.cs

Notes:
- Behavior locked as of this date includes: spawn-hand anchors on deselect, Spell fixed at chosen/battle slot 9, deterministic toss forces/torque with player-relative forward, second-roll auto-finalization delayed by 2 seconds, resolution gating at 12 final faces, and battle respawn in fv order.
- If changes are ever required, create a new branch (e.g., `dice-phase-experiments`) and leave the current state intact.

Optional next step (when repository is under Git):
1. Commit current state with message: "Freeze Dice Phase: lock-in"
2. Create branch: `dice-phase-stable`

