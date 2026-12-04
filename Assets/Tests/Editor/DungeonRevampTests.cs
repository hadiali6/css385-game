using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEditor;

namespace EnemyAI.Tests.Editor
{
    public sealed class DungeonRevampTests
    {
        private static object Get(object o, string p) => o.GetType().GetProperty(p).GetValue(o);
        private static Type TypeOf(string n) => Type.GetType("ActionPlatformer." + n + ", Assembly-CSharp", true);
        [TestCase("BruteUnarmed")]
        [TestCase("SkeletonSkirmisher")]
        [TestCase("SkeletonGuard")]
        public void AttackProfileHasOrderedContactAndRecovery(string name)
        {
            var p = AssetDatabase.LoadMainAssetAtPath("Assets/Data/Enemies/Attacks/" + name + ".asset");
            Assert.NotNull(p);
            float duration = (float)Get(p, "Duration"), windup = (float)Get(p, "Windup"), active = (float)Get(p, "Active");
            Assert.Greater(windup, 0f); Assert.Greater(active, 0f); Assert.Less(windup + active, duration);
            Assert.Greater((float)Get(p, "Recovery"), 0f);
            var contact = p.GetType().GetMethod("IsContact");
            Assert.IsFalse((bool)contact.Invoke(p, new object[] { windup - .001f }));
            Assert.IsTrue((bool)contact.Invoke(p, new object[] { windup }));
            Assert.IsFalse((bool)contact.Invoke(p, new object[] { windup + active + .001f }));
        }
        [TestCase("Level_01")]
        [TestCase("Level_02")]
        public void ScenesUseNewRosterAndPreservePlayerSystems(string name)
        {
            var dependencies = AssetDatabase.GetDependencies("Assets/Scenes/" + name + ".unity", true);
            CollectionAssert.DoesNotContain(dependencies, "Assets/Archive/RetiredEnemies/BasicEnemy.prefab");
            CollectionAssert.Contains(dependencies, "Assets/Prefabs/Enemies/DungeonSkeletonSkirmisher.prefab");
            CollectionAssert.Contains(dependencies, "Assets/Prefabs/Player/Player.prefab");
            CollectionAssert.Contains(dependencies, "Assets/Scripts/Systems/LevelSpawnSafety.cs");
            CollectionAssert.Contains(dependencies, "Assets/Prefabs/Environment/DecrepitDungeon/Ceiling.prefab");
        }
        [Test]
        public void NativeSkeletonRigAndGiantBruteRigAreIntentionallyDifferent()
        {
            var skeleton = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/DungeonSkeletonBase.prefab").GetComponentInChildren<Animator>();
            var brute = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/BruteEnemy.prefab").GetComponentInChildren<Animator>();
            Assert.IsFalse(skeleton.avatar.isHuman); Assert.IsTrue(brute.avatar.isHuman); Assert.IsTrue(brute.avatar.isValid);
            Assert.IsFalse(skeleton.applyRootMotion); Assert.IsFalse(brute.applyRootMotion);
        }
        [Test]
        public void PoseRecoveryDoesNotAwardForwardProgressAndPreservesAirbornePoses()
        {
            var root = new GameObject("Spawn safety fixture");
            var floor = new GameObject("Support");
            try
            {
                root.transform.position = new Vector3(1000, 0, 1000);
                root.layer = 2;
                var capsule = root.AddComponent<CharacterController>(); capsule.center = Vector3.up; capsule.height = 2; capsule.radius = .4f;
                var safety = root.AddComponent(TypeOf("LevelSpawnSafety"));
                var anchor = new GameObject("Same band anchor").transform; anchor.SetParent(root.transform); anchor.position = new Vector3(1000, .08f, 1000);
                floor.transform.position = new Vector3(1000, -.5f, 1000); floor.AddComponent<BoxCollider>().size = new Vector3(20, 1, 20);
                var so = new SerializedObject(safety); so.FindProperty("_capsule").objectReferenceValue = capsule;
                var planes = so.FindProperty("_exitPlanes"); planes.arraySize = 1; planes.GetArrayElementAtIndex(0).floatValue = 1005;
                var anchors = so.FindProperty("_safeAnchors"); anchors.arraySize = 1; anchors.GetArrayElementAtIndex(0).objectReferenceValue = anchor;
                so.ApplyModifiedPropertiesWithoutUndo(); Physics.SyncTransforms();
                Assert.IsTrue((bool)safety.GetType().GetMethod("IsSafe").Invoke(safety, new object[] { new Vector3(1000, 3, 1000), Quaternion.identity }));
                object[] args = { new Vector3(1000, -2, 1000), Quaternion.identity, Vector3.zero, Quaternion.identity };
                Assert.IsTrue((bool)safety.GetType().GetMethod("TryResolve").Invoke(safety, args));
                Assert.AreEqual(anchor.position, (Vector3)args[2]);
                args = new object[] { new Vector3(1000, -2, 1006), Quaternion.identity, Vector3.zero, Quaternion.identity };
                Assert.IsFalse((bool)safety.GetType().GetMethod("TryResolve").Invoke(safety, args));
            }
            finally { UnityEngine.Object.DestroyImmediate(root); UnityEngine.Object.DestroyImmediate(floor); }
        }
    }
}
