using System;
using UnityEngine;

namespace HarryTools.InputTool {
    /// <summary> Keeps the data as JSON in PlayerPrefs. Used when localdata is not installed </summary>
    public sealed class PlayerPrefsSaveStore : IInputSaveStore {
        // ==================== VARIABLES ===================
        #region Variables
        public const string DefaultKey = "HarryTools.Input";

        private readonly string key;
        #endregion

        // ==================== CONSTRUCTOR ====================
        public PlayerPrefsSaveStore(string _key = DefaultKey) {
            key = string.IsNullOrEmpty(_key) ? DefaultKey : _key;
        }

        // ==================== METHODS ====================
        #region Public Methods
        public void Save(InputSaveData _data) {
            PlayerPrefs.SetString(key, JsonUtility.ToJson(_data));
            PlayerPrefs.Save();
        }

        public void Load(Action<InputSaveData> _onLoaded) {
            InputSaveData _data = null;
            if (PlayerPrefs.HasKey(key)) _data = JsonUtility.FromJson<InputSaveData>(PlayerPrefs.GetString(key));
            _onLoaded(_data);
        }
        #endregion
    }
}
