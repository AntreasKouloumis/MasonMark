# Blueprint format

`masonmark.json` sits in the project root. Field names are camelCase; severities are `info`, `warning` or `error`. Every rule has an `id` that is unique in the file.

| Section | Holds |
|---|---|
| `schemaVersion` | Format version, currently 1 |
| `meta` | `name`, `author`, `version`, `minUnityVersion`, `renderPipeline` |
| `folders` | `id`, `path`, `role`, `required`, `severity` |
| `assemblies` | `id`, `name`, `path`, `rootNamespace`, `editorOnly`, `allowedReferences`, `severity` |
| `namespaces` | `root`, `mirrorFolders`, `skipFolders`, `severity` |
| `naming` | `id`, `assetType`, `folder`, `pattern` (regex), `severity` |
| `code` | `banned` (`id`, `pattern`, `message`, `severity`), `fileHeader`, `editorConfig` |
| `packages` | `id`, `name`, `version`, `banned`, `severity` |
| `architecture` | Short notes agents follow but tools cannot check |
| `exceptions` | Paths every rule skips (globs) |

A full example is in the package: `Packages/com.opusgrade.masonmark/Documentation~/example.masonmark.json`.
