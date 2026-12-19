<p align="center"><img src=".github/icon.png" width="96" alt="MasonMark"></p>

# MasonMark

Captures your Unity house style as a blueprint, scaffolds new projects from it and flags drift in the Editor and CI.

**Every stone, true to the mark.** Part of [OpusGrade](https://github.com/AntreasKouloumis/OpusGrade).

## What it does

- Reads a Unity project you trust and writes its house style to one file, `masonmark.json`: folder layout, assembly definitions and what may reference what, namespace rules, asset naming, banned code patterns, required packages and architecture notes.
- Asks about anything that looks accidental before it becomes a rule, so the blueprint holds your intent, not your history.
- Checks a project against the blueprint and lists every place it drifts, with the rule, the file and the severity.
- Writes AGENTS.md and a house-style skill from the blueprint, so coding agents follow the same rules your team does.
- Drift checks never call an AI: the same project and blueprint always give the same findings, on a laptop or a build server.

## Status

Early. The blueprint format, drift checks in the Editor and CI, and scaffolding are in; capture and the blueprint library come next.

| Part | State |
|---|---|
| Blueprint format, loader, validator | Done |
| Agent skill: capture, check, sync | First version |
| Drift checks in the Editor | Done, 10 tests in total |
| CI (batch mode, JUnit report) | Done |
| Scaffold a new project | Done |
| Blueprint library | Planned |

## Install

**Unity package.** In Unity, open **Window > Package Manager**, click **+ > Install package from git URL...** and paste:

```
https://github.com/AntreasKouloumis/MasonMark.git?path=/Packages/com.opusgrade.masonmark
```

Requires Unity 6.0 or newer.

**Agent skill.** The skill is in the open [Agent Skills](https://agentskills.io) format, so it runs in any agent that reads SKILL.md files: Claude Code, Codex, Cursor, GitHub Copilot and others. Copy `skills/masonmark` into your agent's skills folder (for Claude Code: `.claude/skills/` in your project), or install it with:

```
npx skills add AntreasKouloumis/MasonMark
```

## Use

1. **Capture:** open the project whose structure you want to keep and ask your agent to capture its house style, or run `/masonmark capture` in Claude Code. It writes `masonmark.json` to the project root after asking about anything unclear.
2. **Scaffold:** in a new project, pick **Tools > MasonMark > Scaffold From Blueprint...** and choose a `masonmark.json`. It copies the blueprint in, then creates the folders, assembly definitions and packages it describes. It never changes anything that already exists, and lists packages it cannot install by itself.
3. **Validate:** in Unity, pick **Tools > MasonMark > Validate Blueprint**.
4. **Check:** in Unity, pick **Tools > MasonMark > Check Drift**. Double-click a finding to open the file at that line. Agents can run `/masonmark check` for the same report in chat.
5. **Sync:** run `/masonmark sync` to write AGENTS.md and a house-style skill from the blueprint.

## CI

Run the same checks on a build server. Unity runs in batch mode, writes a JUnit report and exits with a code your pipeline can act on:

```
Unity -batchmode -nographics -projectPath . -executeMethod OpusGrade.MasonMark.Editor.CI.MasonMarkCI.Run -logFile -
```

| Option | Default | What it does |
|---|---|---|
| `-masonmarkReport <path>` | `MasonMarkReports/drift-junit.xml` | Where the JUnit report goes, relative to the project. |
| `-masonmarkFailOn <level>` | `error` | Lowest severity that fails the build: `error`, `warning`, `info` or `never`. |

Exit codes: `0` no drift at the fail level, `1` drift, `2` no `masonmark.json` or an invalid one. Every finding is a test case in the report, so test report viewers list each drift on its own line.

## License

MIT. See [LICENSE](LICENSE).
