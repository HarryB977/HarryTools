namespace HarryTools.GameFlow {
    public struct LoadOptions {
        // ==================== VARIABLES ===================
        /// <summary>When true the operation holds after its last phase until <see cref="LoadOperation.Continue"/> is called.</summary>
        public bool WaitForContinue;
    }
}
