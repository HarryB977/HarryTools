using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HarryTools.InputTool.Editor {
    /// <summary> Fills the empty rows of an icon set by matching sprite names against control names </summary>
    internal static class IconAutoFill {
        // ==================== VARIABLES ===================
        #region Private Variables
        private const string PrefsKey = "HarryTools.Input.AutoFillPrefixes.";
        private const char PrefsSeparator = '|';
        private const string ButtonSuffix = "button";

        private static readonly string[] keyboardMousePrefixes = { "keyboard_", "keyboard", "mouse_", "mouse", "" };
        private static readonly string[] xboxPrefixes = { "xbox_button_", "xbox_", "" };
        private static readonly string[] playStationPrefixes = { "playstation_button_", "playstation_", "" };
        private static readonly string[] genericPrefixes = { "" };
        #endregion

        // ==================== METHODS ====================
        #region Public Methods
        public static IReadOnlyList<string> DefaultPrefixes(DeviceKind _kind) {
            switch (_kind) {
                case DeviceKind.KeyboardMouse: return keyboardMousePrefixes;
                case DeviceKind.Xbox: return xboxPrefixes;
                case DeviceKind.PlayStation: return playStationPrefixes;
                default: return genericPrefixes;
            }
        }

        /// <summary> The prefixes saved in EditorPrefs for the family, or the defaults </summary>
        public static List<string> GetPrefixes(DeviceKind _kind) {
            string _key = PrefsKey + _kind;
            if (!EditorPrefs.HasKey(_key)) return new List<string>(DefaultPrefixes(_kind));
            return new List<string>(EditorPrefs.GetString(_key).Split(PrefsSeparator));
        }

        public static void SetPrefixes(DeviceKind _kind, IReadOnlyList<string> _prefixes) {
            EditorPrefs.SetString(PrefsKey + _kind, string.Join(PrefsSeparator.ToString(), _prefixes));
        }

        public static void ResetPrefixes(DeviceKind _kind) {
            EditorPrefs.DeleteKey(PrefsKey + _kind);
        }

        /// <summary> Assigns sprites from the sheet to the rows without one. Adds the missing rows first. Returns how many rows were filled </summary>
        public static int Fill(IconSet _set, IReadOnlyList<Sprite> _sheet, IReadOnlyList<string> _prefixes) {
            if (_set == null || _sheet == null || _prefixes == null) return 0;

            Undo.RecordObject(_set, "Auto-fill Icon Set");
            IReadOnlyList<string> _controls = IconSetControls.For(_set.Kind);
            _set.EnsureRows(_controls);

            string[] _normalizedPrefixes = new string[_prefixes.Count];
            for (int i = 0; i < _normalizedPrefixes.Length; i++) _normalizedPrefixes[i] = Normalize(_prefixes[i]);
            string[] _spriteNames = new string[_sheet.Count];
            for (int i = 0; i < _spriteNames.Length; i++) _spriteNames[i] = Normalize(_sheet[i] != null ? _sheet[i].name : null);

            int _filled = 0;
            foreach (string _path in _controls) {
                if (!_set.TryFind(_path, out int _index) || _set.Entries[_index].sprite != null) continue;

                List<string> _candidates = Candidates(_set.Kind, _path);
                int _best = -1;
                int _bestLength = -1;
                for (int s = 0; s < _spriteNames.Length; s++) {
                    if (_spriteNames[s].Length == 0) continue;
                    int _length = MatchLength(_spriteNames[s], _normalizedPrefixes, _candidates);
                    if (_length > _bestLength) {
                        _best = s;
                        _bestLength = _length;
                    }
                }
                if (_best < 0) continue;

                IconEntry _entry = _set.Entries[_index];
                _set.SetEntry(_path, _sheet[_best], _entry.displayName);
                _filled++;
            }

            if (_filled > 0) EditorUtility.SetDirty(_set);
            return _filled;
        }

        /// <summary> Lowercase with only letters and digits </summary>
        public static string Normalize(string _name) {
            if (string.IsNullOrEmpty(_name)) return string.Empty;
            StringBuilder _builder = new StringBuilder(_name.Length);
            foreach (char _c in _name) {
                char _lower = char.ToLowerInvariant(_c);
                if ((_lower >= 'a' && _lower <= 'z') || (_lower >= '0' && _lower <= '9')) _builder.Append(_lower);
            }
            return _builder.ToString();
        }
        #endregion

        // ==================== PRIVATE ====================
        #region Private Methods
        /// <summary> Length of the longest matching prefix, or -1 when the sprite name is not prefix + candidate for any pair </summary>
        private static int MatchLength(string _spriteName, string[] _prefixes, List<string> _candidates) {
            int _best = -1;
            foreach (string _prefix in _prefixes) {
                if (_prefix.Length <= _best || !_spriteName.StartsWith(_prefix)) continue;
                string _rest = _spriteName.Substring(_prefix.Length);
                if (_candidates.Contains(_rest)) _best = _prefix.Length;
            }
            return _best;
        }

        private static List<string> Candidates(DeviceKind _kind, string _path) {
            List<string> _candidates = new List<string>();
            int _slash = _path.IndexOf('/');
            string _relative = _slash >= 0 ? _path.Substring(_slash + 1) : _path;

            Add(_candidates, _relative);
            Add(_candidates, _relative.Substring(_relative.LastIndexOf('/') + 1));

            string _referencePath = ReferenceDevice(_kind, _path) + "/" + _relative;
            foreach (InputControlPath.HumanReadableStringOptions _options in new[] {
                InputControlPath.HumanReadableStringOptions.OmitDevice,
                InputControlPath.HumanReadableStringOptions.OmitDevice | InputControlPath.HumanReadableStringOptions.UseShortNames
            }) {
                Add(_candidates, InputControlPath.ToHumanReadableString(_referencePath, _options));
            }

            int _count = _candidates.Count;
            for (int i = 0; i < _count; i++) {
                string _candidate = _candidates[i];
                if (_candidate.Length > ButtonSuffix.Length && _candidate.EndsWith(ButtonSuffix)) {
                    Add(_candidates, _candidate.Substring(0, _candidate.Length - ButtonSuffix.Length));
                }
            }
            return _candidates;
        }

        private static string ReferenceDevice(DeviceKind _kind, string _path) {
            switch (_kind) {
                case DeviceKind.Xbox: return "<XInputController>";
                case DeviceKind.PlayStation: return "<DualShock4GamepadHID>";
                case DeviceKind.Generic: return "<Gamepad>";
                default: return _path.StartsWith("<Mouse>") ? "<Mouse>" : "<Keyboard>";
            }
        }

        private static void Add(List<string> _candidates, string _raw) {
            string _normalized = Normalize(_raw);
            if (_normalized.Length > 0 && !_candidates.Contains(_normalized)) _candidates.Add(_normalized);
        }
        #endregion
    }
}
