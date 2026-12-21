# 0004: Own JSON reader in a Unity-free Core

Date: 2026-12-21. Status: accepted.

## Context

Pack authors are often not programmers. Error messages decide whether they can fix a pack alone. The game ships no general JSON library, and bundling Newtonsoft.Json in a BepInEx plugin risks version clashes with other mods.

## Decision

- A small JSON reader in Core (about 500 lines, fully tested) that reports line, column and JSON path, accepts comments and trailing commas, and rejects duplicate keys.
- A typed reader on top that flags unknown fields and suggests the closest known one.
- Core targets netstandard2.1 and references neither Unity nor Harmony.

## Consequences

- No third-party dependency ships with the framework.
- The same Core runs in the game, in unit tests on CI and in the `ccf-validate` CLI, so authors see identical errors everywhere.
- The reader is ours to maintain; its scope is limited to what packs need (no streaming, no serialization of arbitrary objects).
