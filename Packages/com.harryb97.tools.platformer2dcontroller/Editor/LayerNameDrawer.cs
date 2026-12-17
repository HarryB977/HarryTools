using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

namespace HarryTools.Platformer2DController.Editor {
    [CustomPropertyDrawer(typeof(LayerNameAttribute))]
    public class LayerNameDrawer : PropertyDrawer {
        private const string None = "None";

        // ==================== METHODS ====================
        public override void OnGUI(Rect _position, SerializedProperty _property, GUIContent _label) {
            if (_property.propertyType != SerializedPropertyType.String) {
                EditorGUI.PropertyField(_position, _property, _label);
                return;
            }

            string _current = _property.stringValue;
            List<string> _options = new() { None };
            _options.AddRange(InternalEditorUtility.layers);

            // A name that is not in the project is kept and shown, so it can be noticed
            bool _missing = !string.IsNullOrEmpty(_current) && !_options.Contains(_current);
            if (_missing) _options.Add($"{_current} (missing layer)");

            int _index = string.IsNullOrEmpty(_current) ? 0 : _missing ? _options.Count - 1 : _options.IndexOf(_current);

            using EditorGUI.PropertyScope _scope = new(_position, _label, _property);
            EditorGUI.BeginChangeCheck();
            int _selected = EditorGUI.Popup(_position, _scope.content, _index, Array.ConvertAll(_options.ToArray(), _option => new GUIContent(_option)));
            if (EditorGUI.EndChangeCheck() && _selected != _index) _property.stringValue = _selected == 0 ? "" : _options[_selected];
        }
    }
}
