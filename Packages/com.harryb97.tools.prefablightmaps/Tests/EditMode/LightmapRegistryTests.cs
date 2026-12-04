using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HarryTools.PrefabLightmaps.Tests {
    public class LightmapRegistryTests {
        // ==================== TYPES ====================
        private sealed class FakeStore : ILightmapStore {
            public LightmapData[] Data = new LightmapData[0];
            public int WriteCount;
            public LightmapsMode Mode { get; set; }

            public LightmapData[] Read() => (LightmapData[])Data.Clone();

            public void Write(LightmapData[] _maps) {
                Data = _maps;
                WriteCount++;
            }
        }

        // ==================== VARIABLES ===================
        private FakeStore fake;
        private readonly List<Texture2D> textures = new List<Texture2D>();

        // ==================== SETUP ====================
        [SetUp]
        public void SetUp() {
            LightmapRegistry.Reset();
            fake = new FakeStore();
            LightmapRegistry.Store = fake;
        }

        [TearDown]
        public void TearDown() {
            LightmapRegistry.Reset();
            for (int i = 0; i < textures.Count; i++) Object.DestroyImmediate(textures[i]);
            textures.Clear();
        }

        // ==================== HELPERS ====================
        private Texture2D Tex() {
            Texture2D _t = new Texture2D(4, 4);
            textures.Add(_t);
            return _t;
        }

        private static BakedLightmap[] Maps(params Texture2D[] _colors) {
            BakedLightmap[] _maps = new BakedLightmap[_colors.Length];
            for (int i = 0; i < _colors.Length; i++) _maps[i] = new BakedLightmap { color = _colors[i] };
            return _maps;
        }

        private static int[] Acquire(params Texture2D[] _colors) {
            int[] _indices = new int[_colors.Length];
            Assert.IsTrue(LightmapRegistry.TryAcquire(Maps(_colors), _indices));
            return _indices;
        }

        private void SetScene(params Texture2D[] _colors) {
            fake.Data = new LightmapData[_colors.Length];
            for (int i = 0; i < _colors.Length; i++) fake.Data[i] = new LightmapData { lightmapColor = _colors[i] };
        }

        // ==================== TESTS ====================
        [Test]
        public void Acquire_New_AppendsAfterSceneEntries() {
            Texture2D _s0 = Tex(), _s1 = Tex(), _a = Tex();
            SetScene(_s0, _s1);

            int[] _i = Acquire(_a);

            Assert.AreEqual(2, _i[0]);
            Assert.AreEqual(3, fake.Data.Length);
            Assert.AreSame(_a, fake.Data[2].lightmapColor);
            Assert.IsTrue(LightmapRegistry.IsOwned(_a));
        }

        [Test]
        public void Acquire_SameTextureTwice_SharesIndex() {
            Texture2D _a = Tex();

            int[] _first = Acquire(_a);
            int[] _second = Acquire(_a);

            Assert.AreEqual(_first[0], _second[0]);
            Assert.AreEqual(2, LightmapRegistry.RefCount(_a));
            Assert.AreEqual(1, fake.Data.Length);
        }

        [Test]
        public void Acquire_SceneTexture_ReusesNotOwned() {
            Texture2D _a = Tex();
            SetScene(_a);

            int[] _i = Acquire(_a);

            Assert.AreEqual(0, _i[0]);
            Assert.IsFalse(LightmapRegistry.IsOwned(_a));
            Assert.AreEqual(0, fake.WriteCount);
        }

        [Test]
        public void Release_SceneTexture_NeverCleared() {
            Texture2D _a = Tex();
            SetScene(_a);
            Acquire(_a);

            LightmapRegistry.Release(Maps(_a));

            Assert.AreSame(_a, fake.Data[0].lightmapColor);
            Assert.AreEqual(0, fake.WriteCount);
        }

        [Test]
        public void Release_Last_ClearsSlotAndTrimsTail() {
            Texture2D _s0 = Tex(), _a = Tex(), _b = Tex();
            SetScene(_s0);
            Acquire(_a, _b);
            Assert.AreEqual(3, fake.Data.Length);

            LightmapRegistry.Release(Maps(_b));
            Assert.AreEqual(2, fake.Data.Length);

            LightmapRegistry.Release(Maps(_a));
            Assert.AreEqual(1, fake.Data.Length);
            Assert.AreSame(_s0, fake.Data[0].lightmapColor);
        }

        [Test]
        public void Release_MiddleLeavesHole_ReusedNext() {
            Texture2D _a = Tex(), _b = Tex(), _c = Tex();
            Acquire(_a, _b);

            LightmapRegistry.Release(Maps(_a));
            Assert.AreEqual(2, fake.Data.Length);
            Assert.IsNull(fake.Data[0].lightmapColor);

            int[] _i = Acquire(_c);
            Assert.AreEqual(0, _i[0]);
            Assert.AreEqual(2, fake.Data.Length);
            Assert.AreSame(_c, fake.Data[0].lightmapColor);
        }

        [Test]
        public void Release_HoleThenTailReleased_TrimsEverything() {
            Texture2D _a = Tex(), _b = Tex();
            Acquire(_a, _b);

            LightmapRegistry.Release(Maps(_a));
            LightmapRegistry.Release(Maps(_b));

            Assert.AreEqual(0, fake.Data.Length);
        }

        [Test]
        public void ReleaseLastThenAcquire_ReusesSameIndex() {
            Texture2D _s0 = Tex(), _a = Tex(), _b = Tex();
            SetScene(_s0);
            int[] _first = Acquire(_a);

            LightmapRegistry.Release(Maps(_a));
            int[] _second = Acquire(_b);

            Assert.AreEqual(_first[0], _second[0]);
            Assert.AreEqual(2, fake.Data.Length);
            Assert.AreSame(_b, fake.Data[1].lightmapColor);
            Assert.IsFalse(LightmapRegistry.IsOwned(_a));
        }

        [Test]
        public void Acquire_NullColor_ReturnsFalseNoWrite() {
            Texture2D _a = Tex();
            int[] _indices = new int[2];

            bool _ok = LightmapRegistry.TryAcquire(Maps(_a, null), _indices);

            Assert.IsFalse(_ok);
            Assert.AreEqual(0, fake.WriteCount);
            Assert.AreEqual(0, fake.Data.Length);
            Assert.IsFalse(LightmapRegistry.IsOwned(_a));
        }

        [Test]
        public void Acquire_WritesOnce() {
            Acquire(Tex(), Tex(), Tex());

            Assert.AreEqual(1, fake.WriteCount);
            Assert.AreEqual(3, fake.Data.Length);
        }

        [Test]
        public void Release_WritesOnce() {
            Texture2D _a = Tex(), _b = Tex(), _c = Tex();
            Acquire(_a, _b, _c);
            int _before = fake.WriteCount;

            LightmapRegistry.Release(Maps(_a, _b, _c));

            Assert.AreEqual(_before + 1, fake.WriteCount);
        }

        [Test]
        public void Revalidate_EntryMoved_ReaddsAndInvalidates() {
            Texture2D _s0 = Tex(), _a = Tex();
            Acquire(_a);
            int _invalidated = 0;
            LightmapRegistry.Invalidated += () => _invalidated++;

            SetScene(_s0);
            LightmapRegistry.Revalidate();

            Assert.AreEqual(1, _invalidated);
            Assert.AreEqual(2, fake.Data.Length);
            Assert.AreSame(_a, fake.Data[1].lightmapColor);
            Assert.AreEqual(1, LightmapRegistry.RefCount(_a));
        }

        [Test]
        public void Revalidate_NothingMoved_NoWriteNoEvent() {
            Acquire(Tex());
            int _writes = fake.WriteCount;
            int _invalidated = 0;
            LightmapRegistry.Invalidated += () => _invalidated++;

            LightmapRegistry.Revalidate();

            Assert.AreEqual(_writes, fake.WriteCount);
            Assert.AreEqual(0, _invalidated);
        }

        [Test]
        public void Resolve_AfterRevalidate_ReturnsNewIndices() {
            Texture2D _s0 = Tex(), _a = Tex();
            BakedLightmap[] _maps = Maps(_a);
            int[] _indices = new int[1];
            LightmapRegistry.TryAcquire(_maps, _indices);
            Assert.AreEqual(0, _indices[0]);

            SetScene(_s0);
            LightmapRegistry.Revalidate();

            Assert.IsTrue(LightmapRegistry.TryResolve(_maps, _indices));
            Assert.AreEqual(1, _indices[0]);
            Assert.AreEqual(1, LightmapRegistry.RefCount(_a));
        }

        [Test]
        public void Resolve_MissingMap_ReturnsFalseAndLeavesIndices() {
            Texture2D _a = Tex(), _b = Tex();
            Acquire(_a);
            int[] _indices = { 7, 7 };

            Assert.IsFalse(LightmapRegistry.TryResolve(Maps(_a, _b), _indices));
            Assert.AreEqual(7, _indices[0]);
            Assert.AreEqual(7, _indices[1]);
        }

        [Test]
        public void Acquire_FreeSlotOverwrittenExternally_AppendsInstead() {
            Texture2D _a = Tex(), _b = Tex(), _c = Tex();
            Texture2D _s0 = Tex(), _s1 = Tex(), _s2 = Tex();
            Acquire(_a, _b);
            LightmapRegistry.Release(Maps(_b));

            SetScene(_s0, _s1, _s2);
            int[] _i = Acquire(_c);

            Assert.AreEqual(3, _i[0]);
            Assert.AreSame(_s1, fake.Data[1].lightmapColor);
            Assert.AreSame(_c, fake.Data[3].lightmapColor);
        }

        [Test]
        public void Release_StaleFreeSlotsReplacedExternally_AreNotTrimmed() {
            Texture2D _a = Tex(), _b = Tex(), _c = Tex();
            Texture2D _s0 = Tex(), _s1 = Tex();
            Acquire(_a, _b, _c);
            LightmapRegistry.Release(Maps(_b));
            LightmapRegistry.Release(Maps(_a));

            // Slots 0 and 1 were holes of ours; the array now holds scene entries there
            SetScene(_s0, _s1, _c);
            LightmapRegistry.Release(Maps(_c));

            Assert.AreEqual(2, fake.Data.Length);
            Assert.AreSame(_s0, fake.Data[0].lightmapColor);
            Assert.AreSame(_s1, fake.Data[1].lightmapColor);
        }

        [Test]
        public void Mode_EmptyStore_Sets() {
            fake.Mode = LightmapsMode.NonDirectional;
            Assert.IsTrue(LightmapRegistry.TryAcquire(Maps(Tex()), new int[1], out bool _wasEmpty));
            Assert.IsTrue(_wasEmpty);

            LightmapRegistry.ApplyMode(LightmapsMode.CombinedDirectional, _wasEmpty, 1);

            Assert.AreEqual(LightmapsMode.CombinedDirectional, fake.Mode);
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void Mode_Mismatch_WarnsOnce() {
            Texture2D _s0 = Tex();
            SetScene(_s0);
            fake.Mode = LightmapsMode.NonDirectional;
            Assert.IsTrue(LightmapRegistry.TryAcquire(Maps(Tex()), new int[1], out bool _wasEmpty));
            Assert.IsFalse(_wasEmpty);

            LogAssert.Expect(LogType.Warning, new Regex("PrefabLightmaps.*mismatch.*CombinedDirectional.*NonDirectional"));
            LightmapRegistry.ApplyMode(LightmapsMode.CombinedDirectional, _wasEmpty, 1);
            LightmapRegistry.ApplyMode(LightmapsMode.CombinedDirectional, _wasEmpty, 1);

            Assert.AreEqual(LightmapsMode.NonDirectional, fake.Mode);
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void Mode_OtherBakeAlreadyApplied_KeepsItsModeAndWarns() {
            fake.Mode = LightmapsMode.CombinedDirectional;
            Acquire(Tex());

            // Every lightmap in the array is owned, but it belongs to another bake whose mode must not change
            Assert.IsTrue(LightmapRegistry.TryAcquire(Maps(Tex()), new int[1], out bool _wasEmpty));
            Assert.IsFalse(_wasEmpty);
            LogAssert.Expect(LogType.Warning, new Regex("mismatch"));
            LightmapRegistry.ApplyMode(LightmapsMode.NonDirectional, _wasEmpty, 2);

            Assert.AreEqual(LightmapsMode.CombinedDirectional, fake.Mode);
        }
    }
}
