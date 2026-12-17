using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace OpusGrade.MasonMark.Editor.Drift {

    /// <summary>
    /// Project files as Unity-style paths ("Assets/_Game/Scripts/Player.cs"), with the blueprint's exception globs applied.
    /// </summary>
    public sealed class ProjectFiles {

        public readonly string Root;

        private readonly List<Regex> _exceptions;
        private List<string> _assetFiles;

        public ProjectFiles(string root, IEnumerable<string> exceptions) {
            Root = root;
            _exceptions = (exceptions ?? Enumerable.Empty<string>()).Select(GlobToRegex).ToList();
        }

        /// <summary>Every file under Assets that is not excepted, without .meta files.</summary>
        public IReadOnlyList<string> AssetFiles {
            get {
                if (_assetFiles != null) return _assetFiles;

                string assets = Path.Combine(Root, "Assets");
                _assetFiles = Directory.Exists(assets)
                    ? Directory.EnumerateFiles(assets, "*", SearchOption.AllDirectories)
                        .Where(file => !file.EndsWith(".meta"))
                        .Select(ToProjectPath)
                        .Where(path => !IsExcepted(path))
                        .OrderBy(path => path, System.StringComparer.Ordinal)
                        .ToList()
                    : new List<string>();

                return _assetFiles;
            }
        }

        public IEnumerable<string> FilesWithExtension(params string[] extensions) =>
            AssetFiles.Where(path => extensions.Any(extension => path.EndsWith(extension, System.StringComparison.OrdinalIgnoreCase)));

        public bool IsExcepted(string projectPath) => _exceptions.Any(regex => regex.IsMatch(projectPath));

        public string FullPath(string projectPath) => Path.Combine(Root, projectPath.Replace('/', Path.DirectorySeparatorChar));

        public bool DirectoryExists(string projectPath) => Directory.Exists(FullPath(projectPath));

        public string ToProjectPath(string fullPath) => Path.GetRelativePath(Root, fullPath).Replace('\\', '/');

        public static bool IsUnder(string path, string folder) =>
            string.IsNullOrEmpty(folder) || path.StartsWith(folder.TrimEnd('/') + "/", System.StringComparison.Ordinal);

        /// <summary>"**" matches across folders, "*" within one folder name, "?" one character.</summary>
        public static Regex GlobToRegex(string glob) {
            string pattern = Regex.Escape(glob.Replace('\\', '/'))
                .Replace(@"\*\*", "\u0001")
                .Replace(@"\*", "[^/]*")
                .Replace(@"\?", "[^/]")
                .Replace("\u0001", ".*");

            return new Regex("^" + pattern + "$", RegexOptions.CultureInvariant);
        }

    }

}
