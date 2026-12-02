using System;
using UnityEngine.SceneManagement;

namespace HarryTools.GameFlow {
    /// <summary>Notifies when a scene finishes loading.</summary>
    internal interface ISceneLoadSource {
        event Action<Scene> SceneLoaded;
    }
}
