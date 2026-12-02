using System;
using Cysharp.Threading.Tasks;
using NUnit.Framework;

namespace HarryTools.GameFlow.Tests {
    /// <summary>
    /// Frame-capped condition waits for tests, so a missed condition fails fast instead of hanging.
    /// </summary>
    public static class TestWait {
        // ==================== METHODS ====================
        public static async UniTask Until(Func<bool> _condition, int _maxFrames = 120) {
            for (int _i = 0; _i < _maxFrames && !_condition(); _i++) {
                await UniTask.Yield();
            }
            Assert.IsTrue(_condition(), "Condition was not met within the frame cap.");
        }

        public static async UniTask Frames(int _count = 5) {
            for (int _i = 0; _i < _count; _i++) {
                await UniTask.Yield();
            }
        }
    }
}
