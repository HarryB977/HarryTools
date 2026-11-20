using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace HarryTools.InputTool.Tests {
    public class AsyncSaveQueueTests {
        // ==================== VARIABLES ===================
        #region Private Variables
        private readonly List<InputSaveData> started = new List<InputSaveData>();
        private readonly List<Action> completions = new List<Action>();
        private AsyncSaveQueue queue;
        #endregion

        [SetUp]
        public void SetUp() {
            started.Clear();
            completions.Clear();
            queue = new AsyncSaveQueue((_data, _done) => {
                started.Add(_data);
                completions.Add(_done);
            });
        }

        // ==================== TESTS ====================
        #region Tests
        [Test]
        public void Submit_WhileWriting_CoalescesToLatest() {
            InputSaveData _a = new InputSaveData();
            InputSaveData _b = new InputSaveData();
            InputSaveData _c = new InputSaveData();

            queue.Submit(_a);
            queue.Submit(_b);
            queue.Submit(_c);
            Assert.AreEqual(1, started.Count, "Only one write may be in flight");
            Assert.AreSame(_a, started[0]);

            completions[0]();
            Assert.AreEqual(2, started.Count);
            Assert.AreSame(_c, started[1], "The skipped snapshot is never written");

            completions[1]();
            Assert.AreEqual(2, started.Count, "Nothing pending, nothing more written");
        }

        [Test]
        public void Submit_AfterFinish_StartsImmediately() {
            queue.Submit(new InputSaveData());
            completions[0]();
            queue.Submit(new InputSaveData());
            Assert.AreEqual(2, started.Count);
        }
        #endregion
    }
}
