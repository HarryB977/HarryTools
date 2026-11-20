using UnityEngine.InputSystem;

namespace HarryTools.InputTool {
    /// <summary> Syntax of the input tag: &lt;input=Action&gt;, &lt;input=Map/Action&gt; or &lt;input=Map/Action:part&gt; </summary>
    public static class InputTagSyntax {
        // ==================== VARIABLES ===================
        #region Public Variables
        public const string TagName = "input";
        #endregion

        // ==================== METHODS ====================
        #region Public Methods
        /// <summary> Splits the tag argument. The map and the part are null when not given </summary>
        public static bool TryParse(string _argument, out string _map, out string _action, out string _part) {
            _map = null;
            _action = null;
            _part = null;
            if (string.IsNullOrWhiteSpace(_argument)) return false;

            string _main = _argument.Trim();
            int _colon = _main.IndexOf(':');
            if (_colon >= 0) {
                _part = _main.Substring(_colon + 1).Trim();
                _main = _main.Substring(0, _colon).Trim();
                if (_part.Length == 0) return false;
            }

            int _slash = _main.IndexOf('/');
            if (_slash >= 0) {
                if (_main.IndexOf('/', _slash + 1) >= 0) return false;
                _map = _main.Substring(0, _slash).Trim();
                _action = _main.Substring(_slash + 1).Trim();
                if (_map.Length == 0) return false;
            } else {
                _action = _main;
            }
            return _action.Length > 0;
        }

        /// <summary> Finds the action named by the argument. Without a map every map is searched and the first match wins, with a warning. The warning is null when there is nothing to report </summary>
        public static bool TryFind(InputActionAsset _asset, string _argument, out InputAction _found, out string _part, out string _warning) {
            _found = null;
            _warning = null;
            if (!TryParse(_argument, out string _map, out string _actionName, out _part)) {
                _warning = $"Invalid input tag argument '{_argument}'. Use Action, Map/Action or Map/Action:part.";
                return false;
            }
            if (_asset == null) {
                _warning = $"Input tag '{_argument}' cannot be resolved because there is no action asset.";
                return false;
            }

            if (_map != null) {
                InputActionMap _actionMap = _asset.FindActionMap(_map);
                _found = _actionMap != null ? _actionMap.FindAction(_actionName) : null;
                if (_found == null) _warning = $"Input tag '{_argument}' does not match any action.";
                return _found != null;
            }

            int _matches = 0;
            var _maps = _asset.actionMaps;
            for (int i = 0; i < _maps.Count; i++) {
                InputAction _candidate = _maps[i].FindAction(_actionName);
                if (_candidate == null) continue;
                if (_found == null) _found = _candidate;
                _matches++;
            }
            if (_found == null) {
                _warning = $"Input tag '{_argument}' does not match any action.";
                return false;
            }
            if (_matches > 1) _warning = $"Input tag '{_argument}' matches {_matches} actions. Using the one in map '{_found.actionMap.name}'. Add the map to the tag to choose.";
            return true;
        }
        #endregion
    }
}
