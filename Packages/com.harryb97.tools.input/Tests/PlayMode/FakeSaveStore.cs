using System;

namespace HarryTools.InputTool.Tests {
    /// <summary> In-memory store that counts saves. Loads answer at once unless <see cref="DeferLoad"/> is set, then <see cref="Deliver"/> answers </summary>
    internal sealed class FakeSaveStore : IInputSaveStore {
        public InputSaveData Stored;
        public int SaveCount;
        public bool DeferLoad;
        private Action<InputSaveData> pending;

        public void Save(InputSaveData _data) {
            SaveCount++;
            Stored = _data;
        }

        public void Load(Action<InputSaveData> _onLoaded) {
            if (DeferLoad) pending = _onLoaded;
            else _onLoaded(Stored);
        }

        public void Deliver() {
            Action<InputSaveData> _callback = pending;
            pending = null;
            _callback?.Invoke(Stored);
        }
    }
}
