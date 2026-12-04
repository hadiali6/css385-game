using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace EnemyAI.Tests.PlayMode
{
    public sealed class EnemyAiBehaviorTests
    {
        private GameObject _root, _enemyObject, _targetObject;
        private Component _enemy, _player;
        private NavMeshDataInstance _navInstance;
        private NavMeshData _navData;
        private int _deaths;
        private readonly Vector3 _origin = new Vector3(1000, 0, 1000);
        private static Type GameType(string name) => Type.GetType("ActionPlatformer." + name + ", Assembly-CSharp", true);
        private static object Get(object value, string name) => value.GetType().GetProperty(name).GetValue(value);
        private static object Field(object value, string name) => value.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(value);
        private static void Set(object value, string name, object field) => value.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(value, field);
        private static object Call(object value, string name, params object[] args) => value.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Invoke(value, args);
        private string State => Get(_enemy, "State").ToString();
        private string Behavior => Get(_enemy, "Behavior").ToString();
        private GameObject Child(string name, Vector3 position)
        {
            var go = new GameObject(name); go.transform.SetParent(_root.transform); go.transform.position = position; return go;
        }
        private void Setup(string archetype)
        {
            _root = new GameObject("Enemy AI regression fixture");
            var floor = Child("Fixture floor", _origin + Vector3.down * 0.5f); floor.AddComponent<BoxCollider>().size = new Vector3(40, 1, 40);
            var sources = new List<NavMeshBuildSource> { new NavMeshBuildSource { shape = NavMeshBuildSourceShape.Box, size = new Vector3(40, 1, 40), transform = floor.transform.localToWorldMatrix, area = 0 } };
            _navData = NavMeshBuilder.BuildNavMeshData(NavMesh.GetSettingsByIndex(0), sources, new Bounds(_origin + Vector3.up * 3, new Vector3(40, 10, 40)), Vector3.zero, Quaternion.identity);
            Assert.IsNotNull(_navData); _navInstance = NavMesh.AddNavMeshData(_navData);
            _targetObject = Child("Fixture player", _origin - Vector3.forward * 25); _targetObject.layer = 2;
            var targetCollider = _targetObject.AddComponent<CapsuleCollider>(); targetCollider.center = Vector3.up; targetCollider.height = 2; targetCollider.radius = 0.4f;
            _player = _targetObject.AddComponent(GameType("PlayerHealth"));
#if UNITY_EDITOR
            string prefabName = archetype == "Basic" ? "DungeonSkeletonSkirmisher" : archetype + "Enemy";
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/" + prefabName + ".prefab");
            Assert.IsNotNull(prefab); _enemyObject = UnityEngine.Object.Instantiate(prefab, _origin + (archetype == "Flying" ? Vector3.up * 3 : Vector3.zero), Quaternion.identity, _root.transform);
#else
            Assert.Ignore("These prefab regression tests use project assets in the Unity Editor.");
#endif
            _enemy = _enemyObject.GetComponent(GameType("EnemyController"));
            var route = _enemy.GetComponent(GameType("EnemyPatrolRoute"));
            Vector3 spawn = _enemy.transform.position;
            Set(route, "_waypoints", new[] { Child("Point1", spawn + Vector3.forward * 1.5f).transform, Child("Point2", spawn + new Vector3(1.5f, 0, 1.5f)).transform, Child("Point3", spawn).transform });
            Set(route, "_idleDuration", 0.15f);
            Set(_enemy, "_initialIdleDuration", 0.1f); Set(_enemy, "_lostSightGrace", 0.1f); Set(_enemy, "_searchDuration", 0.3f); Set(_enemy, "_travelTimeout", 1.5f);
            Set(_enemy, "_windup", 0.25f); Set(_enemy, "_activeDuration", 0.2f); Set(_enemy, "_cooldown", 0.2f);
            Set(_enemy.GetComponent(GameType("EnemyPerception")), "_interval", 0.03f);
            Call(_enemy, "Engage", _player, new Bounds(_origin + Vector3.up * 4, new Vector3(36, 8, 36)));
            _deaths = 0;
            GetType().GetMethod("ObserveDeath", BindingFlags.Instance | BindingFlags.NonPublic).MakeGenericMethod(_enemy.GetType()).Invoke(this, null);
            Physics.SyncTransforms();
        }
        private void ObserveDeath<T>()
        {
            _enemy.GetType().GetEvent("Died").AddEventHandler(_enemy, new Action<T>(enemy => _deaths++));
        }
        private IEnumerator WaitFor(Func<bool> condition, float timeout, string description)
        {
            float until = Time.realtimeSinceStartup + timeout;
            while (!condition() && Time.realtimeSinceStartup < until) yield return null;
            Debug.Log("[Test] " + description + " state=" + State + " behavior=" + Behavior + " position=" + _enemy.transform.position);
            Assert.IsTrue(condition(), description);
        }
        private bool HitboxActive()
        {
            var sword = _enemyObject.GetComponentInChildren(GameType("SwordHitbox"), true);
            var arms = _enemyObject.GetComponentInChildren(GameType("BruteArmHitbox"), true);
            return (sword != null && (bool)Get(sword, "Active")) || (arms != null && (bool)Get(arms, "Active"));
        }
        private IEnumerator VerifyCycle(string archetype)
        {
            Setup(archetype);
            Assert.AreEqual("Idle", Behavior);
            Vector3 start = _enemy.transform.position;
            yield return WaitFor(() => Behavior == "Patrol", 2f, archetype + " leaves initial Idle");
            yield return WaitFor(() => Vector3.Distance(start, _enemy.transform.position) > 0.3f, 3f, archetype + " follows patrol path");
            var agent = _enemy.GetComponent<NavMeshAgent>();
            if (agent != null) { Assert.IsTrue(agent.isOnNavMesh); Assert.AreEqual(0.25f, agent.stoppingDistance, 0.001f); }
            _targetObject.transform.position = _enemy.transform.position + _enemy.transform.forward * 10f;
            _targetObject.transform.position = new Vector3(_targetObject.transform.position.x, 0, _targetObject.transform.position.z);
            Physics.SyncTransforms();
            yield return WaitFor(() => Behavior == "Alert", 2f, archetype + " notices visible player");
            Vector3 remembered = (Vector3)Get(_enemy, "LastSeenPosition");
            _targetObject.transform.position = _origin - Vector3.forward * 30f; Physics.SyncTransforms();
            yield return new WaitForSeconds(0.15f);
            Assert.AreEqual(remembered, (Vector3)Get(_enemy, "LastSeenPosition")); Assert.IsTrue((bool)Get(_enemy, "IsInvestigating"));
            yield return WaitFor(() => !(bool)Get(_enemy, "HasTargetMemory"), 4f, archetype + " finite investigation expires");
            _targetObject.transform.position = _enemy.transform.position + _enemy.transform.forward * 1.2f;
            _targetObject.transform.position = new Vector3(_targetObject.transform.position.x, 0, _targetObject.transform.position.z);
            Physics.SyncTransforms();
            yield return WaitFor(() => State == "Windup", 2f, archetype + " reacquires and winds up"); Assert.IsFalse(HitboxActive());
            yield return WaitFor(() => State == "Attack", 2f, archetype + " enters active attack"); Assert.IsTrue(HitboxActive());
            Call(_enemy, "TakeDamage", (float)Field(_enemy, "_staggerThreshold") + 1f, Vector3.back, _targetObject);
            Assert.AreEqual("Stagger", State); Assert.IsFalse(HitboxActive());
            Call(_enemy, "TakeDamage", 10000f, Vector3.back, _targetObject); Assert.AreEqual("Dead", State); Assert.IsFalse(HitboxActive());
            Call(_enemy, "TakeDamage", 10000f, Vector3.back, _targetObject); Assert.AreEqual(1, _deaths);
            Call(_enemy, "ResetEnemy", start, Quaternion.identity);
            Assert.AreEqual("Idle", Behavior); Assert.IsFalse((bool)Get(_enemy, "HasTargetMemory")); Assert.IsTrue((bool)Get(_enemy, "IsAlive"));
            Call(_enemy, "Engage", _player, new Bounds(_origin + Vector3.up * 4, new Vector3(36, 8, 36)));
            _targetObject.transform.position = _origin - Vector3.forward * 30; Physics.SyncTransforms();
            yield return null;
            foreach (var renderer in _enemyObject.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var mesh = new UnityEngine.Mesh(); renderer.BakeMesh(mesh);
                foreach (var vertex in mesh.vertices) Assert.GreaterOrEqual(renderer.transform.TransformPoint(vertex).y - _enemy.transform.position.y, -0.025f, archetype + " geometry below root after reset");
                UnityEngine.Object.Destroy(mesh);
            }
            _enemyObject.SetActive(false); Assert.IsFalse(HitboxActive()); Assert.IsFalse((bool)Get(_enemy, "HasTargetMemory"));
        }
        [UnityTest] public IEnumerator BasicExecutesAllFourBehaviors() { yield return VerifyCycle("Basic"); }
        [UnityTest] public IEnumerator BruteExecutesAllFourBehaviors() { yield return VerifyCycle("Brute"); }
        [UnityTest] public IEnumerator FlyingExecutesAllFourBehaviors() { yield return VerifyCycle("Flying"); }
        private UnityEngine.SceneManagement.Scene _integrationScene;
        private IEnumerator VerifyLevel(string name)
        {
            // Prevent only the test copy's Start save operation. No settings, scene assets or player saves are modified.
            UnityEngine.Events.UnityAction<UnityEngine.SceneManagement.Scene, UnityEngine.SceneManagement.LoadSceneMode> prepare = (scene, mode) =>
            {
                if (scene.name != name) return;
                foreach (var root in scene.GetRootGameObjects())
                    foreach (var component in root.GetComponentsInChildren<MonoBehaviour>(true))
                        if (component.GetType() == GameType("LevelSession"))
                        {
                            component.enabled = false;
                            var spawn = (Transform)Field(component, "_spawn");
                            Set(component, "_checkpointPosition", spawn.position); Set(component, "_checkpointRotation", spawn.rotation);
                        }
            };
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += prepare;
            try { yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(name, UnityEngine.SceneManagement.LoadSceneMode.Additive); }
            finally { UnityEngine.SceneManagement.SceneManager.sceneLoaded -= prepare; }
            _integrationScene = UnityEngine.SceneManagement.SceneManager.GetSceneByName(name);
            yield return null;
            var rooms = new List<Component>(); Component session = null;
            foreach (var root in _integrationScene.GetRootGameObjects())
                foreach (var component in root.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if (component.GetType() == GameType("EncounterRoom")) rooms.Add(component);
                    if (component.GetType() == GameType("LevelSession")) session = component;
                }
            Assert.IsNotNull(session); Assert.AreEqual(name == "Level_01" ? 3 : 4, rooms.Count);
            Call(session, "Respawn");
            var enemies = new List<Component>(); var positions = new List<Vector3>();
            foreach (var room in rooms)
            {
                Call(room, "BeginEncounter");
                foreach (var value in (Array)Field(room, "_enemies"))
                {
                    var enemy = (Component)value; enemies.Add(enemy); positions.Add(enemy.transform.position);
                    Assert.AreEqual("Idle", Get(enemy, "Behavior").ToString());
                    Assert.AreEqual(3, Get(enemy.GetComponent(GameType("EnemyPatrolRoute")), "Count"));
                }
            }
            yield return new WaitForSeconds(3f);
            int moved = 0;
            for (int i = 0; i < enemies.Count; i++)
            {
                if (Vector3.Distance(positions[i], enemies[i].transform.position) > 0.2f) moved++;
                var agent = enemies[i].GetComponent<NavMeshAgent>(); if (agent != null) Assert.IsTrue(agent.isOnNavMesh);
            }
            Debug.Log("[Test] " + name + " real-scene patrol movement=" + moved + "/" + enemies.Count);
            Assert.Greater(moved, 0);
            Call(session, "Respawn");
            foreach (var enemy in enemies) Assert.IsFalse((bool)Get(enemy, "HasTargetMemory"), "Respawn cleared enemy target memory");
            var player = (Component)Get(session, "Player");
            foreach (var room in rooms)
            {
                Call(room, "BeginEncounter");
                var values = (Array)Field(room, "_enemies");
                Assert.AreEqual(values.Length, Get(room, "EnemiesRemaining"));
                foreach (var value in values)
                {
                    var enemy = (Component)value; Call(enemy, "TakeDamage", 10000f, Vector3.forward, player.gameObject);
                    Call(enemy, "TakeDamage", 10000f, Vector3.forward, player.gameObject);
                }
                Assert.IsTrue((bool)Get(room, "IsCleared")); Assert.AreEqual(0, Get(room, "EnemiesRemaining"));
                Assert.IsFalse(((GameObject)Field(room, "_exitGate")).activeSelf);
            }
            Debug.Log("[Test] " + name + " respawn, single death counting and all room gates passed");
        }
        [UnityTest] public IEnumerator Level01PatrolsRespawnsAndClearsRooms() { yield return VerifyLevel("Level_01"); }
        [UnityTest] public IEnumerator Level02PatrolsRespawnsAndClearsRooms() { yield return VerifyLevel("Level_02"); }
        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (_integrationScene.IsValid() && _integrationScene.isLoaded)
                yield return UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync(_integrationScene);
            if (_root != null) UnityEngine.Object.Destroy(_root);
            if (_navInstance.valid) _navInstance.Remove();
            if (_navData != null) UnityEngine.Object.Destroy(_navData);
            yield return null;
        }
    }
}
