using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine.SceneManagement;

namespace HarryTools.GameFlow {
    /// <summary>
    /// Ordered list of loading work. Each call adds one step; a step starts when the previous one has finished, and
    /// everything inside the same step runs at the same time.
    /// </summary>
    public class LoadSteps {
        // ==================== VARIABLES ===================
        /// <summary>The steps added so far. Deferred or named phases can be added here directly.</summary>
        public List<LoadPhase> Phases { get; } = new List<LoadPhase>();

        // ==================== METHODS ====================
        /// <summary>Adds a step that loads a scene. The scene has to be in the scene list of the build profile.</summary>
        public LoadSteps LoadScene(string _scene, LoadSceneMode _mode = LoadSceneMode.Single) {
            return Then(LoadTask.Scene(_scene, _mode));
        }

        /// <summary>Adds a step that runs the given methods at the same time.</summary>
        public LoadSteps Then(params Func<ILoadContext, UniTask>[] _methods) {
            if (_methods == null) {
                throw new ArgumentNullException(nameof(_methods));
            }

            ILoadTask[] _tasks = new ILoadTask[_methods.Length];
            for (int _i = 0; _i < _methods.Length; _i++) {
                _tasks[_i] = LoadTask.Create(_methods[_i]);
            }
            return Then(_tasks);
        }

        /// <summary>Adds a step that runs the given tasks at the same time.</summary>
        public LoadSteps Then(params ILoadTask[] _tasks) {
            Phases.Add(new LoadPhase(null, _tasks));
            return this;
        }
    }
}
