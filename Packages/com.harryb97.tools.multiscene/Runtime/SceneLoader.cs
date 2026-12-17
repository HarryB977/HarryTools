using System;
using System.Linq;
using System.Threading;
using UnityEngine;

using Cysharp.Threading.Tasks;
using HarryUtils.Singleton;

using Logger = HarryTools.LoggerTool.Logger;

namespace HarryTools.MultiScene {
    public class SceneLoader : Singleton<SceneLoader> {
        public class LoadingProgress : IProgress<float> {
            public event Action<float> Progressed;
            private const float ratio = 1f;
            
            public void Report(float _value) => Progressed?.Invoke(_value / ratio);
        }

        public class Properties {
            public bool reloadDupScenes = false;
        }
        
        // ==================== VARIABLES ===================
        #region Public Variables
        public readonly SceneGroupHelper sceneGroupManager = new();
        #endregion
        
        #region Private Variables
        protected float TargetProgress { get; private set; }

        [Header("Scene Loader")]
        [SerializeField] private SceneGroupsConfig sceneGroupsConfig;
        #endregion
        
        // ==================== METHODS ====================
        protected virtual void BeforeLoadSceneGroup() {}
        protected virtual void AfterLoadSceneGroup() {}

        // =================================================

        public async void LoadSceneGroup(int _index, Properties _properties = default) {
            await LoadSceneGroupAsync(_index, _properties);
        }

        public async void LoadSceneGroup(string _groupName, Properties _properties = default) {
            await LoadSceneGroupAsync(_groupName, _properties);
        }
        
        // =================================================

        public async UniTask LoadSceneGroupAsync(int _index, Properties _properties = null) {
            _properties ??= new();
            TargetProgress = 0f;
            
            if (_index < 0 || _index >= sceneGroupsConfig.sceneGroups.Length) {
                Logger.LogError("SceneLoader", $"Índice de grupo de escenas invalido: {_index}");
                return;
            }

            BeforeLoadSceneGroup();
            await sceneGroupManager.LoadScenes(sceneGroupsConfig.sceneGroups[_index], CreateProgress(), _properties.reloadDupScenes);
            AfterLoadSceneGroup();
        }

        public async UniTask LoadSceneGroupAsync(string _groupName, Properties _properties = null) {
            _properties ??= new();
            TargetProgress = 0f;
            
            SceneGroup _sceneGroup = FindSceneGroup(_groupName);
            if (_sceneGroup == null) {
                Logger.LogError("SceneLoader", $"No existe el grupo de escenas: {_groupName}");
                return;
            }

            BeforeLoadSceneGroup();
            await sceneGroupManager.LoadScenes(_sceneGroup, CreateProgress(), _properties.reloadDupScenes);
            AfterLoadSceneGroup();
        }

        public async UniTask LoadSceneGroupAsync(string _groupName, IProgress<float> _progress, CancellationToken _token, Properties _properties = null) {
            _token.ThrowIfCancellationRequested();
            _properties ??= new();
            TargetProgress = 0f;

            SceneGroup _sceneGroup = FindSceneGroup(_groupName);
            if (_sceneGroup == null) {
                throw new ArgumentException($"No existe el grupo de escenas: {_groupName}", nameof(_groupName));
            }

            BeforeLoadSceneGroup();
            await sceneGroupManager.LoadScenes(_sceneGroup, CreateProgress(_progress), _token, _properties.reloadDupScenes);
            AfterLoadSceneGroup();
        }

        // =================================================

        private SceneGroup FindSceneGroup(string _groupName) {
            return sceneGroupsConfig.sceneGroups.FirstOrDefault(sg => sg.GroupName == _groupName);
        }

        private LoadingProgress CreateProgress(IProgress<float> _external = null) {
            LoadingProgress _progress = new();
            _progress.Progressed += _target => TargetProgress = Mathf.Max(_target, TargetProgress);
            if (_external != null) _progress.Progressed += _external.Report;
            return _progress;
        }
    }
}