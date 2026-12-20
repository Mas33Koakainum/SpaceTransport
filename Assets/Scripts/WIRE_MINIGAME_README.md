# Wire Connection Minigame

An Among Us-inspired wire-connecting task for SpaceTransport.

## Use
- Minigame UI is created automatically after the first scene loads.
- Select the desired task on each `Interactable` in the Inspector using **Minigame Type**: `Wire Connection`, `Simon Sequence`, or `Code Lock`. This lets you make separate prefabs for each task.
- Wire task: drag each colored connector to the matching socket.
- Light sequence: watch the randomized sequence, then repeat it with the colored buttons. A mistake generates another sequence.
- Keypad: enter the randomly generated four-digit code. Wrong attempts can be retried.
- Finish a task to remove its interactable network object. Press **F3** to close an open minigame.
- All task interfaces are generated at runtime; no UI prefab references are required.

## Configuration
The wire task and both added tasks bootstrap themselves at runtime. To make a prefab for a task, set its `Interactable` component's **Minigame Type** before creating the prefab. The two new tasks share UI helpers and task completion flow in `RandomMinigames.cs`.

Task selection and progress are local to the interacting client. Completing a task despawns its networked interactable through the existing `Interactable` RPC.
