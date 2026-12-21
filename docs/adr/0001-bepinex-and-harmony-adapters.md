# 0001: BepInEx 5 with one Harmony instance per adapter

Date: 2026-12-21. Status: accepted.

## Context

Caramel Creek is Unity 6000.3 on Mono, with every gameplay class in `Assembly-CSharp.dll`, unobfuscated. It has no official mod support. The game is in Early Access, so method names and signatures will change.

## Decision

- Load through BepInEx 5 LTS (5.4.23.6 or newer, which has the Unity 6 fixes) and patch with HarmonyX.
- Each game system is an adapter with its own Harmony id. Patches are applied by name with `AccessTools`, never `PatchAll`.
- If any patch of an adapter fails, that adapter unpatches itself and is reported as disabled. The others keep running.

## Consequences

- A game update breaks at most the adapters whose methods changed, and the report says which method is missing.
- No assembly rewriting or publicizer: private members are reached by name, which keeps the build simple but is checked only at runtime.
- MelonLoader is not supported.
- The game destroys `DontDestroyOnLoad` roots without `KeepAcrossSessions` when a game starts, `BepInEx_Manager` included. The framework adds that component at startup so every BepInEx plugin keeps running.
