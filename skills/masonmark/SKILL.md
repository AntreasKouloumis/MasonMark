---
name: masonmark
description: Captures a Unity project's house style (folder layout, assembly definitions, namespaces, asset naming, code rules, packages, architecture) as a MasonMark blueprint (masonmark.json), checks a project against a blueprint for drift, and writes AGENTS.md from it. Use when the user wants to copy a project's structure to new projects, keep a team's projects consistent, or make coding agents follow their conventions.
---

# MasonMark

Turn a Unity project the user trusts into a blueprint, check projects against it, and keep agents on it. The blueprint is `masonmark.json` in the project root. Its format is in [references/blueprint-format.md](references/blueprint-format.md).

Every rule in a blueprint comes from the project or from the user. Never invent a convention the project does not show.

## Modes

Pick the mode from the user's request or the command argument: `capture`, `check` or `sync`. If it is unclear, ask.

## Capture

1. Read `ProjectSettings/ProjectVersion.txt` and `Packages/manifest.json`. Note the Unity version, render pipeline and packages.
2. Map the folders under `Assets` (skip `Plugins`, `TextMesh Pro`, `Samples` and other third-party folders; list them under `exceptions`). Record the folders the project's own code and assets live in, with a role for each.
3. Read every `.asmdef` the project owns: name, root namespace, path, editor-only or not, and references. Turn the references that exist into `allowedReferences`.
4. Sample at least 20 C# files across the assemblies. Record the root namespace and whether namespaces mirror folders. List folders that are skipped in the namespace.
5. Sample names of prefabs, scenes, ScriptableObject assets and materials per folder. Write a naming rule only when at least 80% of the sampled names follow one pattern; give the exceptions you saw.
6. Read `.editorconfig` if there is one. Add banned patterns only for rules the code follows everywhere you sampled (for example no `var`).
7. Write architecture notes only from what the code shows (bootstrap scene, data in ScriptableObjects, event system) and keep each note to one sentence.
8. **Interview before writing.** List everything that looks accidental or inconsistent (a folder used once, mixed naming, an assembly reference that breaks the layering) and ask the user whether each is a rule, an exception or a mistake. Ask all questions in one message.
9. Write `masonmark.json`, then tell the user to validate it with **Tools > MasonMark > Validate Blueprint** in Unity.

## Check

If the MasonMark package is installed, tell the user to run **Tools > MasonMark > Check Drift** in Unity: its findings are deterministic and include line numbers. Then help fix what it lists.

Without the package, check by reading the project:

1. Load `masonmark.json`. If it is missing, offer to capture one.
2. For each section, compare the project with the rules: required folders, assembly references outside `allowedReferences`, namespaces that do not match their folder, asset names that fail their pattern, banned code patterns, missing or banned packages.
3. Skip paths listed under `exceptions`.
4. Report each finding as `[severity] rule-id: path: what is wrong`, errors first, then warnings, then info. End with the count per severity.

## Sync

1. Load `masonmark.json`.
2. Write `AGENTS.md` in the project root: one short section per blueprint section, as instructions an agent can follow ("Put runtime code in Assets/_Game/Scripts/Core, namespace Game.Core"). Keep it under 150 lines.
3. If the user wants a skill too, write `.claude/skills/house-style/SKILL.md` with the same rules and a description that triggers on adding scripts, assets or assemblies to this project.
4. Never copy architecture notes the user marked as draft.
