# Wire Connection Minigame

An Among Us-inspired wire-connecting task for SpaceTransport.

## Use
- Minigame UI is created automatically after the first scene loads.
- Interacting with a task object using **F** randomly starts one of three tasks: wire connection, Simon-style light sequence, or a four-digit keypad lock.
- Wire task: drag each colored connector to the matching socket.
- Light sequence: watch the randomized sequence, then repeat it with the colored buttons. A mistake generates another sequence.
- Keypad: enter the randomly generated four-digit code. Wrong attempts can be retried.
- Finish a task to remove its interactable network object. Press **F3** to close an open minigame.
- All task interfaces are generated at runtime; no UI prefab references are required.

## Configuration
The wire task and both added tasks bootstrap themselves at runtime. The two new tasks share UI helpers and task completion flow in `RandomMinigames.cs`.

Task selection and progress are local to the interacting client. Completing a task despawns its networked interactable through the existing `Interactable` RPC.
