using System;
using System.Reflection;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HarryTools.GameFlow {
    /// <summary>
    /// <see cref="ILoadTask"/> that runs a method, with optional settings.
    /// </summary>
    public sealed class LoadTask : ILoadTask {
        // ==================== VARIABLES ===================
        #region Public Variables
        public string Id { get; }
        public string SystemId { get; }
        public float Weight { get; }
        #endregion

        #region Private Variables
        private readonly Func<ILoadContext, UniTask> m_run;
        private readonly string m_textKey;
        private readonly string m_description;
        #endregion

        // ==================== METHODS ====================
        #region Construction
        private LoadTask(Func<ILoadContext, UniTask> _run, string _id, string _system, float _weight, string _textKey, string _description) {
            if (_weight < 0f || float.IsNaN(_weight) || float.IsInfinity(_weight)) {
                throw new ArgumentOutOfRangeException(nameof(_weight), "Task weight must be a finite, non-negative number.");
            }

            Id = _id;
            SystemId = _system;
            Weight = _weight;
            m_run = _run;
            m_textKey = _textKey;
            m_description = _description;
        }

        /// <summary>Creates a task from a method. Only the method is required.</summary>
        /// <param name="_run">The work. It reports progress and reads the cancellation token through its parameter.</param>
        /// <param name="_id">Only needed to ask for the progress of this task. Cannot be repeated inside one operation.</param>
        /// <param name="_system">Only needed to show one progress bar per group of tasks: the name of the group.</param>
        /// <param name="_weight">How much the task counts in the overall progress, relative to the others.</param>
        /// <param name="_textKey">Text key published when the task starts.</param>
        public static LoadTask Create(Func<ILoadContext, UniTask> _run, string _id = null, string _system = null, float _weight = 1f, string _textKey = null) {
            if (_run == null) {
                throw new ArgumentNullException(nameof(_run));
            }
            return new LoadTask(_run, _id, _system, _weight, _textKey, Describe(_run.Method));
        }

        /// <summary>Creates a task that loads a scene of the build profile.</summary>
        public static LoadTask Scene(string _scene, LoadSceneMode _mode = LoadSceneMode.Single, string _id = null, string _system = null, float _weight = 1f, string _textKey = null) {
            if (string.IsNullOrEmpty(_scene)) {
                throw new ArgumentException("Scene name cannot be null or empty.", nameof(_scene));
            }
            return new LoadTask(_load => RunScene(_scene, _mode, _load), _id, _system, _weight, _textKey, $"Scene '{_scene}'");
        }
        #endregion

        #region ILoadTask
        public UniTask Run(ILoadContext _context, CancellationToken _token) {
            if (m_textKey != null) {
                _context.SetTextKey(m_textKey);
            }
            return m_run(_context);
        }

        /// <summary>The id, or the method or scene the task runs when it has no id.</summary>
        public override string ToString() {
            return string.IsNullOrEmpty(Id) ? m_description : Id;
        }
        #endregion

        #region Private Methods
        private static UniTask RunScene(string _scene, LoadSceneMode _mode, ILoadContext _load) {
            if (!Application.CanStreamedLevelBeLoaded(_scene)) {
                throw new InvalidOperationException($"Scene '{_scene}' cannot be loaded. Check its name and that it is in the scene list of File > Build Profiles.");
            }
            return SceneManager.LoadSceneAsync(_scene, _mode).ToUniTask(_load, cancellationToken: _load.Token);
        }

        // "Type.Method". The compiler names lambdas "<Owner>b__..." and local functions "<Owner>g__Name|...".
        private static string Describe(MethodInfo _method) {
            Type _type = _method.DeclaringType;
            while (_type != null && _type.Name.StartsWith("<") && _type.DeclaringType != null) {
                _type = _type.DeclaringType;
            }

            string _name = _method.Name;
            int _close = _name.IndexOf('>');
            if (_name.StartsWith("<") && _close > 0) {
                int _local = _name.IndexOf("g__", _close, StringComparison.Ordinal);
                int _end = _name.IndexOf('|');
                _name = _local >= 0 && _end > _local
                    ? _name.Substring(_local + 3, _end - _local - 3)
                    : _name.Substring(1, _close - 1) + " (lambda)";
            }
            return _type != null ? $"{_type.Name}.{_name}" : _name;
        }
        #endregion
    }
}
