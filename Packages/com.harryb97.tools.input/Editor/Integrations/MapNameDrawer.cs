#if HARRYTOOLS_INPUT_LOGIC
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
            GameInputSettings _settings = GameInputSettings.Current;
            InputActionAsset _asset = _settings != null ? _settings.Actions : null;
            if (_property.propertyType != SerializedPropertyType.String || _asset == null || _asset.actionMaps.Count == 0) {
                EditorGUI.PropertyField(_position, _property, _label);
                return;
            }

            List<string> _names = new List<string>();
            for (int i = 0; i < _asset.actionMaps.Count; i++) _names.Add(_asset.actionMaps[i].name);
            int _mapCount = _names.Count;
            int _index = _names.IndexOf(_property.stringValue);
            // A value that is not a map of the asset stays visible as a missing entry
            if (_index < 0) {
                _names.Add(string.IsNullOrEmpty(_property.stringValue) ? "(none)" : _property.stringValue + " (missing)");
                _index = _names.Count - 1;
            }

            EditorGUI.BeginChangeCheck();
            int _picked = EditorGUI.Popup(_position, _label.text, _index, _names.ToArray());
            if (EditorGUI.EndChangeCheck() && _picked < _mapCount) _property.stringValue = _names[_picked];
        }
    }
}
#endif
