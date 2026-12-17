# Changelog

## Unreleased

- Scaffold: Tools > MasonMark > Scaffold From Blueprint... creates the blueprint's folders, assembly definitions (with references to its other assemblies and the Editor platform for editor-only ones) and packages. Packages install from a git URL or, for Unity's own packages, a version number; others are listed to add by hand. Nothing that exists is overwritten.
- 5 new EditMode tests (20 in total).

## 0.3.0

- CI: `MasonMarkCI.Run` runs the drift checks in batch mode, writes a JUnit report and exits with 0 (pass), 1 (drift) or 2 (no or invalid blueprint). `-masonmarkFailOn` sets the lowest severity that fails the build.
- 5 new EditMode tests (15 in total).

## 0.2.0

- Drift checks in the Editor: Tools > MasonMark > Check Drift runs six checks (folders, assemblies, namespaces, naming, code patterns, packages) and lists every finding with its rule, file, line and severity. Double-click a finding to open the file at that line.
- Findings carry a line number; exceptions take `*`, `**` and `?` globs.
- 6 new EditMode tests on a temporary project (10 in total).

## 0.1.0

- Unity Editor package: blueprint model for `masonmark.json` (folders, assemblies, namespaces, naming, code rules, packages, architecture notes, exceptions), a loader that reports the line and position of a parse error, and a validator for duplicate ids, unknown assembly references and invalid patterns. Menu under Tools > MasonMark.
- Drift check contracts: rules, findings and severities.
- Agent skill (SKILL.md) for capture, check and sync, with the blueprint format as a reference.
- Claude Code plugin wrapper with the /masonmark command.
- 4 EditMode tests.
