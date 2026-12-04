using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HarryTools.PrefabLightmaps.Editor {
    /// <summary>
    /// Keeps the user's scene setup while a bake runs, and cleans up after a bake that a domain reload or an Editor
    /// restart interrupted: restores the scenes and removes the temporary folder
    /// </summary>
    [InitializeOnLoad]
    internal static class BakeRecovery {
        // ==================== VARIABLES ===================
        #region Private Variables
        internal const string PendingSetupKey = "HarryTools.PrefabLightmaps.PendingSetup";

        /// <summary> Whether Play mode is running or about to start. Tests replace it to simulate a change of mode </summary>
        internal static Func<bool> IsPlayingOrChangingMode = DefaultIsPlayingOrChangingMode;

        [Serializable]
        private sealed class SetupEntry {
            public string path;
            public bool isLoaded;
            public bool isActive;
            public bool isSubScene;
        }

        [Serializable]
        private sealed class SetupList {
            public SetupEntry[] scenes;
        }
        #endregion

        // ==================== START ====================
        static BakeRecovery() {
            EditorApplication.delayCall += Run;
        }

        // ==================== METHODS ====================
        #region Recovery
        /// <summary> Restores the saved scenes and deletes the temporary folder when they are left over and no bake is running </summary>
        internal static void Run() {
            if (BakeSession.IsRunning) return;

            // Scenes cannot be restored in Play mode, and the scene playing may be the temporary one
            if (IsPlayingOrChangingMode()) {
                EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
                EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
                return;
            }

            bool _hasFolder = AssetDatabase.IsValidFolder(BakeSession.TempFolder);
            bool _hasSetup = TryLoadSetup(out SceneSetup[] _setup);
            if (!_hasFolder && !_hasSetup) return;

            Debug.LogWarning("A prefab lightmap bake was interrupted. Its temporary scene was removed and the previous scenes were restored.");

            try {
                // A bake that outlived the reload would keep writing into the folder about to be deleted
                if (Lightmapping.isRunning && BakeSession.IsTempSceneOpen()) Lightmapping.Cancel();

                if (_hasSetup) {
                    RestoreSetup(_setup);
                } else if (BakeSession.IsTempSceneOpen()) {
                    EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
                }
            } catch (Exception _e) {
                Debug.LogException(_e);
            } finally {
                BakeSession.DeleteTempFolder();
                ClearSetup();
            }
        }

        /// <summary> Runs a recovery deferred by Play mode once the Editor is back in Edit mode </summary>
        internal static void OnPlayModeStateChanged(PlayModeStateChange _state) {
            if (_state != PlayModeStateChange.EnteredEditMode) return;
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            Run();
        }

        internal static bool DefaultIsPlayingOrChangingMode() => EditorApplication.isPlayingOrWillChangePlaymode;
        #endregion

        #region Scene Setup
        internal static void SaveSetup(SceneSetup[] _setup) {
            SetupEntry[] _entries = new SetupEntry[_setup.Length];
            for (int i = 0; i < _setup.Length; i++) {
                _entries[i] = new SetupEntry {
                    path = _setup[i].path,
                    isLoaded = _setup[i].isLoaded,
                    isActive = _setup[i].isActive,
                    isSubScene = _setup[i].isSubScene
                };
            }
            SessionState.SetString(PendingSetupKey, JsonUtility.ToJson(new SetupList { scenes = _entries }));
        }

        internal static bool TryLoadSetup(out SceneSetup[] _setup) {
            _setup = null;
            string _json = SessionState.GetString(PendingSetupKey, string.Empty);
            if (string.IsNullOrEmpty(_json)) return false;

            SetupList _list = JsonUtility.FromJson<SetupList>(_json);
            SetupEntry[] _entries = _list?.scenes ?? Array.Empty<SetupEntry>();
            _setup = new SceneSetup[_entries.Length];
            for (int i = 0; i < _entries.Length; i++) {
                _setup[i] = new SceneSetup {
                    path = _entries[i].path,
                    isLoaded = _entries[i].isLoaded,
                    isActive = _entries[i].isActive,
                    isSubScene = _entries[i].isSubScene
                };
            }
            return true;
        }

        internal static void ClearSetup() {
            SessionState.EraseString(PendingSetupKey);
        }

        /// <summary>
        /// Opens the saved scenes again. An untitled scene has no path and is not part of a setup, so a setup without
        /// scenes comes back as a new default scene. Scenes deleted meanwhile are skipped
        /// </summary>
        internal static void RestoreSetup(SceneSetup[] _setup) {
            List<SceneSetup> _existing = new List<SceneSetup>();
            if (_setup != null) {
                for (int i = 0; i < _setup.Length; i++) {
                    string _path = _setup[i].path;
                    if (!string.IsNullOrEmpty(_path) && AssetDatabase.LoadAssetAtPath<SceneAsset>(_path) != null) _existing.Add(_setup[i]);
                }
            }

            if (_existing.Count == 0) {
                EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
                return;
            }

            EnsureActiveScene(_existing);
            EditorSceneManager.RestoreSceneManagerSetup(_existing.ToArray());
        }

        /// <summary> A setup needs one loaded, active scene. The active one may be among the skipped scenes </summary>
        private static void EnsureActiveScene(List<SceneSetup> _setup) {
            for (int i = 0; i < _setup.Count; i++) {
                if (_setup[i].isActive && _setup[i].isLoaded) return;
            }

            SceneSetup _active = null;
            for (int i = 0; i < _setup.Count; i++) {
                _setup[i].isActive = false;
                if (_active == null && _setup[i].isLoaded) _active = _setup[i];
            }
            if (_active == null) _active = _setup[0];
            _active.isLoaded = true;
            _active.isActive = true;
        }
        #endregion
    }
}
