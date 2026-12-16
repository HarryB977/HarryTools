using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HarryTools.InputTool.Editor {
    /// <summary> Dropdown of the maps in the GameInputSettings actions. Falls back to a text field when there are none </summary>
    [CustomPropertyDrawer(typeof(MapNameAttribute))]
    public sealed class MapNameDrawer : PropertyDrawer {
        // ==================== METHODS ====================
        public override void OnGUI(Rect _position, SerializedProperty _property, GUIContent _label) {
            InputActionAsset _asset = ActionsFor(_property);
            if (_property.propertyType != SerializedPropertyType.String || _asset == null || _asset.actionMaps.Count == 0) {
                EditorGUI.PropertyField(_position, _property, _label);
                return;
            }

            List<string> _values = new List<string>();
            List<string> _names = new List<string>();
            BuildOptions(_asset, ((MapNameAttribute)attribute).EmptyLabel, _property.stringValue, _values, _names, out int _index);

            _label = EditorGUI.BeginProperty(_position, _label, _property);
            EditorGUI.showMixedValue = _property.hasMultipleDifferentValues;
            EditorGUI.BeginChangeCheck();
            int _picked = EditorGUI.Popup(_position, _label.text, _index, _names.ToArray());
            if (EditorGUI.EndChangeCheck() && _values[_picked] != null) _property.stringValue = _values[_picked];
            EditorGUI.showMixedValue = false;
            EditorGUI.EndProperty();
        }

        /// <summary> Fills the entries of the dropdown. A null value marks the entry of a map that does not exist, which keeps the field as it is </summary>
        internal static void BuildOptions(InputActionAsset _asset, string _emptyLabel, string _current, List<string> _values, List<string> _names, out int _index) {
            if (_emptyLabel != null) {
                _values.Add("");
                _names.Add(_emptyLabel);
            }
            for (int i = 0; i < _asset.actionMaps.Count; i++) {
                _values.Add(_asset.actionMaps[i].name);
                _names.Add(_asset.actionMaps[i].name);
            }

            _index = _values.IndexOf(_current ?? "");
            if (_index >= 0) return;
            _values.Add(null);
            _names.Add(string.IsNullOrEmpty(_current) ? "(none)" : _current + " (missing)");
            _index = _names.Count - 1;
        }

        // A settings asset lists its own maps, even when it is not the one in use
        private static InputActionAsset ActionsFor(SerializedProperty _property) {
            GameInputSettings _settings = _property.serializedObject.targetObject as GameInputSettings;
            if (_settings == null) _settings = GameInputSettings.Current;
            return _settings != null ? _settings.Actions : null;
        }
    }
}
