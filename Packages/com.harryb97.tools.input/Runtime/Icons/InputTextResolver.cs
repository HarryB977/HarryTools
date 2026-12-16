using System;
using System.Text;
using UnityEngine.InputSystem;
using Logger = HarryTools.LoggerTool.Logger;

namespace HarryTools.InputTool {
    /// <summary> Replaces the input tags of a text with TMP sprite tags for the device in use </summary>
    public static class InputTextResolver {
        // ==================== VARIABLES ===================
        #region Variables
        private const string LogCategory = "Input";
        private const string Open = "<" + InputTagSyntax.TagName + "=";
        private const string NoParseOpen = "<noparse>";
        private const string NoParseClose = "</noparse>";
        #endregion

        // ==================== METHODS ====================
        #region Public Methods
        /// <summary> Replaces every input tag outside noparse. An invalid tag becomes the fallback glyph and logs a warning </summary>
        public static string Resolve(string _text) {
            if (string.IsNullOrEmpty(_text) || _text.IndexOf(Open, StringComparison.OrdinalIgnoreCase) < 0) return _text;

            StringBuilder _builder = new StringBuilder(_text.Length + 32);
            int _position = 0;
            while (_position < _text.Length) {
                int _tag = _text.IndexOf(Open, _position, StringComparison.OrdinalIgnoreCase);
                int _noParse = _text.IndexOf(NoParseOpen, _position, StringComparison.OrdinalIgnoreCase);

                if (_noParse >= 0 && (_tag < 0 || _noParse < _tag)) {
                    int _end = _text.IndexOf(NoParseClose, _noParse, StringComparison.OrdinalIgnoreCase);
                    int _stop = _end < 0 ? _text.Length : _end + NoParseClose.Length;
                    _builder.Append(_text, _position, _stop - _position);
                    _position = _stop;
                    continue;
                }
                if (_tag < 0) break;

                int _close = _text.IndexOf('>', _tag);
                if (_close < 0) break;

                _builder.Append(_text, _position, _tag - _position);
                string _argument = _text.Substring(_tag + Open.Length, _close - _tag - Open.Length);
                _builder.Append(TagFor(_argument));
                _position = _close + 1;
            }
            if (_position < _text.Length) _builder.Append(_text, _position, _text.Length - _position);
            return _builder.ToString();
        }
        #endregion

        // ==================== PRIVATE ====================
        #region Private Methods
        /// <summary> The sprite tag for one tag argument. An invalid argument logs a warning and gives the fallback glyph </summary>
        internal static string TagFor(string _argument) {
            InputIcons _icons = GameInput.Icons;
            if (!InputTagSyntax.TryFind(GameInput.Actions, _argument, out InputAction _action, out string _part, out string _warning)) {
                Logger.LogWarning(LogCategory, _warning);
                return _icons.GetTmpTag((InputAction)null);
            }
            if (_warning != null) Logger.LogWarning(LogCategory, _warning);
            return _icons.GetTmpTag(_action, _part);
        }
        #endregion
    }
}
