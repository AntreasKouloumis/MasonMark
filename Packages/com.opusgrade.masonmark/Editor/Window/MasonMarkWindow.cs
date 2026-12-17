using System.Collections.Generic;
using System.IO;
using System.Linq;
using OpusGrade.MasonMark.Editor.Blueprints;
using OpusGrade.MasonMark.Editor.Drift;
using UnityEditor;
using UnityEngine;

namespace OpusGrade.MasonMark.Editor.Window {

    /// <summary>
    /// Tools > MasonMark > Check Drift: runs the drift checks and lists the findings like the Unity Console.
    /// Double-click a finding to open the file at its line, or ping the folder.
    /// </summary>
    public sealed class MasonMarkWindow : EditorWindow {

        private const float RowHeight = 22f;

        private static readonly Color EvenRow = new(0.22f, 0.22f, 0.22f);
        private static readonly Color OddRow = new(0.24f, 0.24f, 0.24f);
        private static readonly Color SelectedRow = new(0.17f, 0.36f, 0.53f);

        [SerializeField] private bool showErrors = true;
        [SerializeField] private bool showWarnings = true;
        [SerializeField] private bool showInfo = true;
        [SerializeField] private string search = "";
        [SerializeField] private float detailHeight = 60f;

        private List<DriftFinding> _findings = new();
        private readonly List<DriftFinding> _shown = new();
        private Blueprint _blueprint;
        private string _status = "";
        private bool _checked;
        private int _selected = -1;
        private Vector2 _scroll;
        private bool _resizing;

        private GUIStyle _row;
        private GUIStyle _detail;
        private GUIContent _errorIcon;
        private GUIContent _warningIcon;
        private GUIContent _infoIcon;

        private static string ProjectRoot => Path.GetDirectoryName(Application.dataPath);

        private static string BlueprintPath => Path.Combine(ProjectRoot, BlueprintLoader.FileName);

        [MenuItem("Tools/MasonMark/Check Drift", false, 0)]
        public static void Open() {
            MasonMarkWindow window = GetWindow<MasonMarkWindow>();
            window.titleContent = new GUIContent("MasonMark", EditorGUIUtility.IconContent("d_UnityEditor.ConsoleWindow").image);
            window.Show();
            window.RunCheck();
        }

        public void RunCheck() {
            _checked = true;
            _selected = -1;
            _findings.Clear();

            if (!File.Exists(BlueprintPath)) {
                _blueprint = null;
                _status = $"No {BlueprintLoader.FileName} in the project root.";
                Filter();
                return;
            }

            if (!BlueprintLoader.TryLoad(BlueprintPath, out _blueprint, out string error)) {
                _status = error;
                _blueprint = null;
                Filter();
                return;
            }

            _findings = DriftChecker.Run(_blueprint, ProjectRoot, out long milliseconds);
            _status = _findings.Count == 0
                ? $"No drift. The project matches {_blueprint.Meta.Name}."
                : $"{_findings.Count} finding(s) against {_blueprint.Meta.Name}, checked in {milliseconds} ms.";

            Debug.Log($"MasonMark: {_status}");
            Filter();
        }

        #region Internal Methods

        private void OnGUI() {
            BuildStyles();
            DrawToolbar();

            if (!_checked) RunCheck();

            if (_blueprint == null) {
                DrawNoBlueprint();
                return;
            }

            Rect area = GUILayoutUtility.GetRect(0f, 100000f, 0f, 100000f);
            Rect list = new(area.x, area.y, area.width, area.height - detailHeight - 4f);
            Rect splitter = new(area.x, list.yMax, area.width, 4f);
            Rect detail = new(area.x, splitter.yMax, area.width, detailHeight);

            DrawList(list);
            DrawSplitter(splitter, area);
            DrawDetail(detail);
        }

        private void DrawToolbar() {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar)) {
                if (GUILayout.Button("Check", EditorStyles.toolbarButton, GUILayout.Width(48f))) RunCheck();

                GUILayout.Space(6f);
                GUILayout.Label(_status, EditorStyles.miniLabel);
                GUILayout.FlexibleSpace();

                string newSearch = GUILayout.TextField(search, EditorStyles.toolbarSearchField, GUILayout.MinWidth(80f), GUILayout.MaxWidth(200f));

                if (newSearch != search) {
                    search = newSearch;
                    Filter();
                }

                bool errors = GUILayout.Toggle(showErrors, Counted(_errorIcon, Severity.Error), EditorStyles.toolbarButton);
                bool warnings = GUILayout.Toggle(showWarnings, Counted(_warningIcon, Severity.Warning), EditorStyles.toolbarButton);
                bool info = GUILayout.Toggle(showInfo, Counted(_infoIcon, Severity.Info), EditorStyles.toolbarButton);

                if (errors == showErrors && warnings == showWarnings && info == showInfo) return;

                showErrors = errors;
                showWarnings = warnings;
                showInfo = info;
                Filter();
            }
        }

        private GUIContent Counted(GUIContent icon, Severity severity) =>
            new(_findings.Count(finding => finding.Severity == severity).ToString(), icon.image);

        private void DrawNoBlueprint() {
            EditorGUILayout.HelpBox(_status + "\nCreate one here, or capture it from a project with the MasonMark skill.", MessageType.Info);

            if (!GUILayout.Button("Create Empty Blueprint", GUILayout.Width(180f))) return;

            EditorApplication.ExecuteMenuItem("Tools/MasonMark/Create Empty Blueprint");
            RunCheck();
        }

        private void Filter() {
            _shown.Clear();

            foreach (DriftFinding finding in _findings) {
                bool severityShown = finding.Severity switch {
                    Severity.Error => showErrors,
                    Severity.Warning => showWarnings,
                    _ => showInfo
                };

                if (!severityShown) continue;

                if (!string.IsNullOrEmpty(search) &&
                    finding.Message.IndexOf(search, System.StringComparison.OrdinalIgnoreCase) < 0 &&
                    finding.AssetPath.IndexOf(search, System.StringComparison.OrdinalIgnoreCase) < 0 &&
                    finding.RuleId.IndexOf(search, System.StringComparison.OrdinalIgnoreCase) < 0) continue;

                _shown.Add(finding);
            }

            if (_selected >= _shown.Count) _selected = -1;

            Repaint();
        }

        private void DrawList(Rect rect) {
            if (_shown.Count == 0) {
                GUI.Label(new Rect(rect.x + 8f, rect.y + 6f, rect.width - 16f, 20f), _findings.Count == 0 ? _status : "No findings match the filters.", EditorStyles.label);
                return;
            }

            Rect view = new(0f, 0f, rect.width - 14f, Mathf.Max(rect.height, _shown.Count * RowHeight));
            _scroll = GUI.BeginScrollView(rect, _scroll, view);

            int first = Mathf.Max(0, Mathf.FloorToInt(_scroll.y / RowHeight));
            int last = Mathf.Min(_shown.Count, first + Mathf.CeilToInt(rect.height / RowHeight) + 1);

            for (int i = first; i < last; i++)
                DrawRow(new Rect(0f, i * RowHeight, view.width, RowHeight), i);

            GUI.EndScrollView();
        }

        private void DrawRow(Rect rect, int index) {
            DriftFinding finding = _shown[index];
            Event e = Event.current;

            if (e.type == EventType.Repaint) EditorGUI.DrawRect(rect, index == _selected ? SelectedRow : index % 2 == 0 ? EvenRow : OddRow);

            GUI.Label(new Rect(rect.x + 4f, rect.y + 3f, 16f, 16f), IconFor(finding.Severity));
            GUI.Label(new Rect(rect.x + 24f, rect.y, rect.width - 28f, rect.height),
                $"<color=#8C8C8C>[{finding.RuleId}]</color> {finding.Location}  <color=#C8C8C8>{finding.Message}</color>", _row);

            if (e.type != EventType.MouseDown || !rect.Contains(e.mousePosition)) return;

            _selected = index;

            if (e.clickCount == 2) Reveal(finding);

            e.Use();
            Repaint();
        }

        private static void Reveal(DriftFinding finding) {
            Object asset = AssetDatabase.LoadAssetAtPath<Object>(finding.AssetPath);

            if (!asset) {
                EditorUtility.RevealInFinder(Path.Combine(ProjectRoot, finding.AssetPath));
                return;
            }

            if (AssetDatabase.IsValidFolder(finding.AssetPath)) EditorGUIUtility.PingObject(asset);
            else AssetDatabase.OpenAsset(asset, Mathf.Max(finding.Line, 1));
        }

        private GUIContent IconFor(Severity severity) => severity switch {
            Severity.Error => _errorIcon,
            Severity.Warning => _warningIcon,
            _ => _infoIcon
        };

        private void DrawSplitter(Rect splitter, Rect area) {
            EditorGUI.DrawRect(new Rect(splitter.x, splitter.y + 1f, splitter.width, 1f), new Color(0.1f, 0.1f, 0.1f));
            EditorGUIUtility.AddCursorRect(splitter, MouseCursor.ResizeVertical);

            Event e = Event.current;

            if (e.type == EventType.MouseDown && splitter.Contains(e.mousePosition)) {
                _resizing = true;
                e.Use();
            } else if (_resizing && e.type == EventType.MouseDrag) {
                detailHeight = Mathf.Clamp(area.yMax - e.mousePosition.y, 40f, area.height - 60f);
                e.Use();
                Repaint();
            } else if (e.type == EventType.MouseUp) {
                _resizing = false;
            }
        }

        private void DrawDetail(Rect rect) {
            if (_selected < 0 || _selected >= _shown.Count) return;

            DriftFinding finding = _shown[_selected];
            string text = $"{finding.Message}\n<color=#8C8C8C>{finding.Severity} · rule {finding.RuleId} · {finding.Location}</color>";
            EditorGUI.SelectableLabel(new Rect(rect.x + 4f, rect.y + 4f, rect.width - 8f, rect.height - 8f), text, _detail);
        }

        private void BuildStyles() {
            if (_row != null) return;

            _row = new GUIStyle(EditorStyles.label) { richText = true, alignment = TextAnchor.MiddleLeft, clipping = TextClipping.Clip };
            _detail = new GUIStyle(EditorStyles.label) { richText = true, wordWrap = true, alignment = TextAnchor.UpperLeft };
            _errorIcon = EditorGUIUtility.IconContent("console.erroricon.sml");
            _warningIcon = EditorGUIUtility.IconContent("console.warnicon.sml");
            _infoIcon = EditorGUIUtility.IconContent("console.infoicon.sml");
        }

        #endregion

    }

}
