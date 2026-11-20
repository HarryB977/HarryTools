using System;

namespace HarryTools.InputTool {
    /// <summary> Where the package keeps rebinds and control settings. Replace it with <see cref="GameInput.SetSaveStore"/> </summary>
    public interface IInputSaveStore {
        /// <summary> Persists the data, replacing what was saved before </summary>
        void Save(InputSaveData _data);

        /// <summary> Reads the saved data and hands it to the callback, which may run later. Null when nothing is saved </summary>
        void Load(Action<InputSaveData> _onLoaded);
    }
}
