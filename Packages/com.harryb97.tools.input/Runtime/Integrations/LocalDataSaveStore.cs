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

        private readonly AsyncSaveQueue queue;
        #endregion

        // ==================== METHODS ====================
        #region Public Methods
        public LocalDataSaveStore() {
            queue = new AsyncSaveQueue((_snapshot, _done) => WriteAsync(_snapshot, _done).Forget());
        }

        public void Save(InputSaveData _data) {
            queue.Submit(_data);
        }

        public void Load(Action<InputSaveData> _onLoaded) {
            LoadAsync(_onLoaded).Forget();
        }
        #endregion

        // ==================== PRIVATE ====================
        #region Private Methods
        private static async UniTaskVoid WriteAsync(InputSaveData _data, Action _done) {
            try {
                await LocalDataSystem.OverwriteData(_data, Directory, FileName);
            } finally {
                _done();
            }
        }

        private static async UniTaskVoid LoadAsync(Action<InputSaveData> _onLoaded) {
            InputSaveData _data = await LocalDataSystem.LoadData<InputSaveData>(Directory, FileName);
            _onLoaded(_data);
        }
        #endregion
    }
}
#endif
