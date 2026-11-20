#if HARRYTOOLS_INPUT_LOCALDATA
using System;
using Cysharp.Threading.Tasks;
using HarryTools.LocalData;

namespace HarryTools.InputTool {
    /// <summary> Keeps the data through localdata, in directory "HarryTools", file "Input" </summary>
    public sealed class LocalDataSaveStore : IInputSaveStore {
        // ==================== VARIABLES ===================
        #region Variables
        private const string Directory = "HarryTools";
        private const string FileName = "Input";
        #endregion

        // ==================== METHODS ====================
        #region Public Methods
        public void Save(InputSaveData _data) {
            LocalDataSystem.OverwriteData(_data, Directory, FileName).Forget();
        }

        public void Load(Action<InputSaveData> _onLoaded) {
            LoadAsync(_onLoaded).Forget();
        }
        #endregion

        // ==================== PRIVATE ====================
        #region Private Methods
        private static async UniTaskVoid LoadAsync(Action<InputSaveData> _onLoaded) {
            InputSaveData _data = await LocalDataSystem.LoadData<InputSaveData>(Directory, FileName);
            _onLoaded(_data);
        }
        #endregion
    }
}
#endif
