using System.Collections.Generic;

namespace HarryTools.GameFlow {
    /// <summary>
    /// Implemented by a component that contributes load tasks to the transition that loaded its scene. Only providers on
    /// active objects of scenes loaded during a transition with <see cref="TransitionPlan.DetectSceneTasks"/> are asked.
    /// </summary>
    public interface ILoadTaskProvider {
        IEnumerable<ILoadTask> GetLoadTasks();
    }
}
