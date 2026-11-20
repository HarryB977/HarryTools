namespace HarryTools.InputTool {
    /// <summary> Names of the glyphs inside the generated TMP sprite assets </summary>
    public static class GlyphNames {
        // ==================== VARIABLES ===================
        #region Public Variables
        /// <summary> Glyph used for controls without an icon </summary>
        public const string Fallback = "fallback";
        #endregion

        // ==================== METHODS ====================
        #region Public Methods
        /// <summary> The control path without the angle brackets and with each slash replaced by an underscore </summary>
        public static string For(string _controlPath) {
            if (string.IsNullOrEmpty(_controlPath)) return Fallback;
            return _controlPath.Replace("<", string.Empty).Replace(">", string.Empty).Replace('/', '_');
        }
        #endregion
    }
}
