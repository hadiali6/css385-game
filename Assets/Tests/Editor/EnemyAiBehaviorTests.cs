using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace EnemyAI.Tests.Editor
{
    public sealed class EnemyAiBehaviorTests
    {
        private readonly List<GameObject> _objects = new List<GameObject>();
        private static Type GameType(string name) => Type.GetType("ActionPlatformer." + name + ", Assembly-CSharp", true);
        private static object Get(object value, string name) => value.GetType().GetProperty(name).GetValue(value);
        private static void Set(object value, string name, object field) => value.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(value, field);
        private static object Call(object value, string name, params object[] args) => value.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Invoke(value, args);
        private GameObject Create(string name, Vector3 position)
        {
            var go = new GameObject(name); go.transform.position = position; _objects.Add(go); return go;
        }
        private Component Enemy(out Component player)
        {
            var go = Create("AI test enemy", new Vector3(1000, 50, 1000)); go.layer = 2;
            var enemy = go.AddComponent(GameType("EnemyController"));
            Set(enemy, "_flying", true); Call(enemy, "Awake");
            var target = Create("AI test player", go.transform.position + Vector3.forward * 5); target.layer = 2;
            player = target.AddComponent(GameType("PlayerHealth")); Call(player, "Awake");
            Call(enemy, "Engage", player, new Bounds(new Vector3(1000, 54, 1000), new Vector3(100, 8, 100)));
            return enemy;
        }
        [TearDown]
        public void Cleanup()
        {
            for (int i = _objects.Count - 1; i >= 0; i--) if (_objects[i] != null) UnityEngine.Object.DestroyImmediate(_objects[i]);
            _objects.Clear(); Physics.SyncTransforms();
        }
        [Test]
        public void LegacyAnimatorValuesRemainStable()
        {
            string[] names = { "Idle", "Patrol", "Chase", "Windup", "Attack", "Cooldown", "Stagger", "Dead" };
            for (int i = 0; i < names.Length; i++) Assert.AreEqual(i, Convert.ToInt32(Enum.Parse(GameType("EnemyState"), names[i])));
            Assert.AreEqual(4, Enum.GetNames(GameType("EnemyBehavior")).Length);
        }
        [TestCase(0f, 10f, true)]
        [TestCase(60f, 10f, true)]
        [TestCase(61f, 10f, false)]
        [TestCase(180f, 10f, false)]
        [TestCase(0f, 19f, false)]
        [TestCase(0f, 0f, true)]
        public void VisionRangeAndFieldOfView(float angle, float distance, bool expected)
        {
            Vector3 point = Quaternion.AngleAxis(angle, Vector3.up) * Vector3.forward * distance;
            var result = GameType("EnemyPerception").GetMethod("IsWithinVision").Invoke(null, new object[] { Vector3.zero, Vector3.forward, point, 18f, 120f });
            Assert.AreEqual(expected, result);
        }
        [Test]
        public void PatrolWrapsAndHandlesMissingWaypoints()
        {
            var root = Create("Route", Vector3.zero);
            var route = root.AddComponent(GameType("EnemyPatrolRoute"));
            object[] args = { 0, Vector3.zero };
            Assert.IsFalse((bool)Call(route, "TryGetWaypoint", args));
            var marker = Create("Waypoint", Vector3.one * 3);
            Set(route, "_waypoints", new[] { marker.transform, null });
            args = new object[] { 2, Vector3.zero }; Assert.IsTrue((bool)Call(route, "TryGetWaypoint", args)); Assert.AreEqual(marker.transform.position, args[1]);
            args = new object[] { -1, Vector3.zero }; Assert.IsFalse((bool)Call(route, "TryGetWaypoint", args));
        }
        [Test]
        public void VisionIgnoresTriggersAndOwnColliderButNotSolidWalls()
        {
            var enemy = Enemy(out var player); var perception = enemy.GetComponent(GameType("EnemyPerception"));
            Physics.SyncTransforms(); Assert.IsTrue((bool)Call(perception, "CanSee", player.transform));
            var wall = Create("Occluder", enemy.transform.position + new Vector3(0, 1, 2.5f));
            wall.AddComponent<BoxCollider>().size = new Vector3(4, 4, 0.3f);
            Physics.SyncTransforms(); Assert.IsFalse((bool)Call(perception, "CanSee", player.transform));
            wall.GetComponent<BoxCollider>().isTrigger = true;
            Physics.SyncTransforms(); Assert.IsTrue((bool)Call(perception, "CanSee", player.transform));
        }
        [Test]
        public void HiddenTargetMemoryIsFrozenAndSearchExpires()
        {
            var enemy = Enemy(out var player); Call(enemy, "Update");
            Assert.AreEqual("Alert", Get(enemy, "Behavior").ToString());
            var remembered = (Vector3)Get(enemy, "LastSeenPosition");
            player.transform.position = enemy.transform.position - Vector3.forward * 30;
            Set(enemy, "_nextSense", 0f); Call(enemy, "Update");
            Assert.AreEqual(remembered, Get(enemy, "LastSeenPosition")); Assert.IsTrue((bool)Get(enemy, "IsInvestigating"));
            Set(enemy, "_lastSeenAt", Time.time - 2f); Set(enemy, "_travelStartedAt", Time.time - 9f); Call(enemy, "Update");
            // Edit Mode Time.time can be zero; do not fabricate a negative search-start sentinel.
            Set(enemy, "_searchDuration", 0f); Call(enemy, "Update");
            Assert.IsFalse((bool)Get(enemy, "HasTargetMemory")); Assert.AreEqual("Idle", Get(enemy, "Behavior").ToString());
            Call(enemy, "ResetEnemy", enemy.transform.position, Quaternion.identity);
            Assert.IsFalse((bool)Get(enemy, "TargetVisible")); Assert.AreEqual("Idle", Get(enemy, "State").ToString());
        }
        [Test]
        public void WindupActiveRecoveryStaggerAndDeathCloseHitboxes()
        {
            var enemy = Enemy(out var player); var sword = enemy.gameObject.AddComponent(GameType("SwordHitbox"));
            Set(sword, "_owner", enemy.transform); Set(enemy, "_sword", sword);
            player.transform.position = enemy.transform.position + Vector3.forward;
            Call(enemy, "Update"); Call(enemy, "Update");
            Assert.AreEqual("Windup", Get(enemy, "State").ToString()); Assert.IsFalse((bool)Get(sword, "Active"));
            Set(enemy, "_stateAt", Time.time - 2f); Call(enemy, "Update"); Assert.AreEqual("Attack", Get(enemy, "State").ToString()); Assert.IsTrue((bool)Get(sword, "Active"));
            Call(enemy, "TakeDamage", 11f, Vector3.back, player.gameObject); Assert.AreEqual("Stagger", Get(enemy, "State").ToString()); Assert.IsFalse((bool)Get(sword, "Active"));
            Call(enemy, "TakeDamage", 1000f, Vector3.back, player.gameObject); Assert.AreEqual("Dead", Get(enemy, "State").ToString()); Assert.IsFalse(enemy.GetComponent<CapsuleCollider>().enabled);
            Call(enemy, "ResetEnemy", enemy.transform.position, Quaternion.identity); Assert.IsTrue((bool)Get(enemy, "IsAlive")); Assert.IsTrue(enemy.GetComponent<CapsuleCollider>().enabled);
        }
        [TestCase("Assets/Scenes/Level_01.unity", 10)]
        [TestCase("Assets/Scenes/Level_02.unity", 21)]
        public void BothScenesRetainRoutesEncounterReferencesAndArmor(string path, int expectedCount)
        {
            var original = SceneManager.GetActiveScene(); var scene = SceneManager.GetSceneByPath(path);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                int count = 0, armor = 0;
                foreach (var root in scene.GetRootGameObjects())
                {
                    foreach (var component in root.GetComponentsInChildren<MonoBehaviour>(true))
                    {
                        if (component.GetType() == GameType("EnemyController"))
                        {
                            count++; var route = component.GetComponent(GameType("EnemyPatrolRoute"));
                            Assert.IsNotNull(route); Assert.AreEqual(3, Get(route, "Count"));
                            var so = new SerializedObject(route); var points = so.FindProperty("_waypoints");
                            for (int i = 0; i < points.arraySize; i++) Assert.IsNotNull(points.GetArrayElementAtIndex(i).objectReferenceValue);
                            Assert.IsNotNull(component.GetComponent(GameType("EnemyPerception")));
                        }
                        if (component.GetType() == GameType("EncounterRoom"))
                        {
                            var so = new SerializedObject(component); Assert.IsNotNull(so.FindProperty("_session").objectReferenceValue);
                            Assert.IsNotNull(so.FindProperty("_playerHealth").objectReferenceValue); Assert.IsNotNull(so.FindProperty("_exitGate").objectReferenceValue);
                        }
                    }
                    foreach (var renderer in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                        if (renderer.name.StartsWith("PT_Male_Armor_01_A")) { armor++; Assert.IsTrue(renderer.enabled); foreach (var bone in renderer.bones) Assert.IsNotNull(bone); }
                }
                Assert.AreEqual(expectedCount, count); Assert.AreEqual(5, armor);
            }
            finally { if (opened) EditorSceneManager.CloseScene(scene, true); SceneManager.SetActiveScene(original); }
        }
    }
}
