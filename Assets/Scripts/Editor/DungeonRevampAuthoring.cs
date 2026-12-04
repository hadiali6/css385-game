using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace ActionPlatformer.Editor
{
    public static class DungeonRevampAuthoring
    {
        private static Action<UnityEngine.Object> _create, _modify, _destroy;
        private const string WrapperRoot = "Assets/Prefabs/Environment/DecrepitDungeon/";
        private static readonly string[] Modules = { "Floors/Floor_A", "Walls/Wall_A", "Walls/Ceiling", "Stairs/Stairs_A", "Pillars/Pillar_A", "Arches/Arch_A", "Props/Crate_A", "Props/Crate_B", "Props/Barrel", "Props/Table_A", "Props/Cell_Seat", "Props/Hanging_Cage", "Props/Chain_A", "Props/Torch", "Props/Candles", "Doors/Door_A" };
        public static void BakeConservativeNavigation(Unity.AI.Navigation.NavMeshSurface surface)
        {
            var sources = new System.Collections.Generic.List<UnityEngine.AI.NavMeshBuildSource>();
            var marks = new System.Collections.Generic.List<UnityEngine.AI.NavMeshBuildMarkup>();
            foreach (var modifier in surface.GetComponentsInChildren<Unity.AI.Navigation.NavMeshModifier>())
                if (modifier.ignoreFromBuild) marks.Add(new UnityEngine.AI.NavMeshBuildMarkup { root = modifier.transform, ignoreFromBuild = true });
            UnityEngine.AI.NavMeshBuilder.CollectSources(surface.transform, surface.layerMask,
                UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders, 0, marks, sources);
            var settings = surface.GetBuildSettings();
            // A shared type-0 bake eroded for the largest ground character is safe for both archetypes.
            settings.agentRadius = .65f; settings.agentHeight = 2.8f;
            settings.overrideVoxelSize = true; settings.voxelSize = .13f;
            var bounds = new Bounds(Vector3.zero, Vector3.one);
            foreach (var source in sources)
            {
                Vector3 size = source.size;
                if (source.sourceObject is UnityEngine.Mesh mesh) size = mesh.bounds.size;
                var local = new Bounds(Vector3.zero, size);
                foreach (int x in new[] { -1, 1 }) foreach (int y in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 })
                    bounds.Encapsulate(source.transform.MultiplyPoint3x4(Vector3.Scale(local.extents, new Vector3(x, y, z))));
            }
            bounds.Expand(8f);
            surface.RemoveData();
            if (!UnityEngine.AI.NavMeshBuilder.UpdateNavMeshData(surface.navMeshData, settings, sources, bounds))
                throw new InvalidOperationException("Conservative navigation bake failed: " + surface.name);
            surface.AddData(); EditorUtility.SetDirty(surface.navMeshData); EditorUtility.SetDirty(surface);
        }
        public static void Build(Action<UnityEngine.Object> create, Action<UnityEngine.Object> modify, Action<UnityEngine.Object> destroy)
        {
            _create = create; _modify = modify; _destroy = destroy;
            Directory.CreateDirectory(WrapperRoot);
            Directory.CreateDirectory("Assets/Materials/Dungeon/Decrepit");
            foreach (var module in Modules) MakeWrapper(module);
            foreach (var path in new[] { "Assets/Scenes/Level_01.unity", "Assets/Scenes/Level_02.unity" })
            {
                var scene = EditorSceneManager.OpenScene(path);
                bool large = path.Contains("02");
                var geometry = scene.GetRootGameObjects().First(g => g.name == "DungeonGeometry");
                var rooms = geometry.transform.Cast<Transform>().Where(t => t.name == "RoomGeometry").OrderBy(t => t.position.z).ToArray();
                string[] identities = large ? new[] { "Processional Hall", "Split Height Gallery", "Cross Vault Chamber", "Grand Crypt" } : new[] { "Cellblock Entry", "Storage Workshop", "Vaulted Guard Hall" };
                for (int i = 0; i < rooms.Length; i++)
                {
                    var room = rooms[i];
                    foreach (var child in room.Cast<Transform>().ToArray())
                    {
                        // Existing shell/layout children were audited; preserve all practical lights.
                        if (child.GetComponent<Light>() != null) continue;
                        foreach (var c in child.GetComponentsInChildren<Component>(true))
                            if (c != null && !(c is Transform || c is Renderer || c is MeshFilter || c is Collider))
                                throw new InvalidOperationException("Unexpected component in room geometry: " + c.GetType().Name);
                        _destroy(child.gameObject);
                    }
                    var layout = New(identities[i], room);
                    float half = large ? 18f : 14f, height = large ? 12f : 11.6f;
                    int tiles = large ? 6 : 5;
                    float span = half * 2f / tiles;
                    var floors = New("Modular Floors", layout);
                    var ceiling = New("Enclosed Vault Ceiling", layout);
                    var modifier = ceiling.gameObject.AddComponent<Unity.AI.Navigation.NavMeshModifier>();
                    modifier.ignoreFromBuild = true;
                    for (int x = 0; x < tiles; x++) for (int z = 0; z < tiles; z++)
                    {
                        Vector3 center = new Vector3(-half + span * (x + .5f), 0f, -half + span * (z + .5f));
                        Fit("Floor_A", floors, center + Vector3.down * .3f, new Vector3(span + .015f, .6f, span + .015f));
                        Fit("Ceiling", ceiling, center + Vector3.up * (height + .3f), new Vector3(span + .015f, .6f, span + .015f));
                    }
                    var shell = New("Stone Perimeter", layout);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        for (int z = 0; z < tiles; z++) for (int course = 0; course < 2; course++)
                            Fit("Wall_A", shell, new Vector3(side * (half + .3f), height * (.25f + course * .5f), -half + span * (z + .5f)), new Vector3(.6f, height * .5f + .01f, span + .02f));
                        float wingLength = half - 3f; int wings = large ? 3 : 2;
                        for (int wing = -1; wing <= 1; wing += 2) for (int j = 0; j < wings; j++) for (int course = 0; course < 2; course++)
                            Fit("Wall_A", shell, new Vector3(wing * (3f + wingLength * (j + .5f) / wings), height * (.25f + course * .5f), side * (half + .3f)), new Vector3(.6f, height * .5f + .01f, wingLength / wings + .02f), 90f);
                        Fit("Wall_A", shell, new Vector3(0, height - 1.5f, side * (half + .3f)), new Vector3(.6f, 3f, 6f), 90f);
                    }
                    var tactics = New("Tactical Routes and Landmarks", layout);
                    if (!large && i == 0)
                    {
                        for (int side = -1; side <= 1; side += 2)
                        {
                            Fit("Wall_A", tactics, new Vector3(side * 9f, 2.9f, -3f), new Vector3(.6f, 5.8f, 5.8f));
                            Place("Cell_Seat", tactics, new Vector3(side * 11f, 0, 1f));
                            Place("Chain_A", tactics, new Vector3(side * 12f, 4f, -3f));
                            Place("Door_A", tactics, new Vector3(side * 10.8f, 0, -6f), 90f);
                        }
                    }
                    else
                    {
                        int pillars = large ? (i == 3 ? 6 : 4) : 4;
                        for (int j = 0; j < pillars; j++)
                        {
                            float x = (j % 2 == 0 ? -1 : 1) * (large ? 7f : 5.8f);
                            float z = (j / 2 - (pillars / 2 - 1) * .5f) * (i == 2 ? 12f : 9f);
                            Fit("Pillar_A", tactics, new Vector3(x, height * .5f, z), new Vector3(1.5f, height, 1.5f));
                        }
                        Platform(tactics, half - 4f, 0f);
                        if (large && i == 1) Platform(tactics, -half + 4f, 0f);
                        if (i == 1)
                        {
                            Place("Table_A", tactics, new Vector3(-half + 4f, 0, -2f));
                            Place("Crate_A", tactics, new Vector3(-half + 4f, 0, 4f));
                            Place("Crate_B", tactics, new Vector3(-half + 6f, 0, 6f));
                            Place("Barrel", tactics, new Vector3(-half + 3f, 0, 6f));
                        }
                        else
                        {
                            Place("Hanging_Cage", tactics, new Vector3(-half + 3f, 7f, 1f));
                            Place("Candles", tactics, new Vector3(-half + 3f, 0, -3f));
                        }
                    }
                    Fit("Arch_A", tactics, new Vector3(0, 4.5f, half - 2f), new Vector3(7.5f, 9f, .8f));
                    int lightIndex = 0;
                    foreach (var light in room.GetComponentsInChildren<Light>())
                    {
                        _modify(light); _modify(light.transform);
                        light.transform.localPosition = new Vector3((lightIndex++ % 2 == 0 ? -1 : 1) * (half - 3f), 4f, i % 2 == 0 ? -2f : 3f);
                        light.intensity = large ? 18f : 14f; light.range = half * 1.65f; light.shadows = LightShadows.None;
                        Place("Torch", tactics, light.transform.localPosition - Vector3.up * .7f, lightIndex % 2 == 0 ? 90f : -90f);
                    }
                }
                // Preserve mechanical gates; extend them to the vault so double jump cannot bypass them.
                foreach (var room in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<EncounterRoom>(true)))
                {
                    var so = new SerializedObject(room);
                    var gate = (GameObject)so.FindProperty("_exitGate").objectReferenceValue;
                    _modify(gate.transform); gate.transform.position = new Vector3(gate.transform.position.x, (large ? 12f : 11.6f) * .5f, gate.transform.position.z);
                    gate.transform.localScale = new Vector3(gate.transform.localScale.x, large ? 12f : 11.6f, gate.transform.localScale.z);
                }
                foreach (var floor in geometry.transform.Cast<Transform>().Where(t => t.name == "CorridorFloor" || t.name == "GoalAlcoveFloor").ToArray())
                {
                    var b = floor.GetComponent<Renderer>().bounds;
                    var wrapper = Fit("Floor_A", geometry.transform, geometry.transform.InverseTransformPoint(new Vector3(b.center.x, -.3f, b.center.z)), new Vector3(b.size.x, .6f, b.size.z));
                    wrapper.name = floor.name + "_Modular"; _destroy(floor.gameObject);
                }
                EditorSceneManager.SaveScene(scene);
            }
            AssetDatabase.SaveAssets();
        }
        private static void Platform(Transform parent, float x, float z)
        {
            var group = New("Stair Connected Side Dais", parent);
            Fit("Floor_A", group, new Vector3(x, 1.36f, z), new Vector3(5.8f, .6f, 8f));
            Fit("Stairs_A", group, new Vector3(x, .83f, z - 6.3f), new Vector3(4.6f, 1.66f, 5.8f), -90f);
            Fit("Stairs_A", group, new Vector3(x, .83f, z + 6.3f), new Vector3(4.6f, 1.66f, 5.8f), 90f);
        }
        private static Transform New(string name, Transform parent)
        { var g = new GameObject(name); _create(g); g.transform.SetParent(parent, false); return g.transform; }
        private static Bounds BoundsOf(GameObject g)
        { var r = g.GetComponentsInChildren<Renderer>(); var b = r[0].bounds; foreach (var item in r) b.Encapsulate(item.bounds); return b; }
        private static GameObject Place(string name, Transform parent, Vector3 position, float yaw = 0f)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(WrapperRoot + name + ".prefab");
            var g = (GameObject)PrefabUtility.InstantiatePrefab(asset); _create(g); g.transform.SetParent(parent, false);
            g.transform.localPosition = position; g.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            return g;
        }
        private static GameObject Fit(string name, Transform parent, Vector3 center, Vector3 size, float yaw = 0f)
        {
            var g = Place(name, parent, Vector3.zero);
            var b = BoundsOf(g); var s = g.transform.localScale;
            g.transform.localScale = Vector3.Scale(s, new Vector3(size.x / b.size.x, size.y / b.size.y, size.z / b.size.z));
            g.transform.localRotation = Quaternion.Euler(0, yaw, 0); b = BoundsOf(g);
            g.transform.position += parent.TransformPoint(center) - b.center;
            return g;
        }
        private static void MakeWrapper(string module)
        {
            string name = Path.GetFileName(module), destination = WrapperRoot + name + ".prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(destination) != null) return;
            string source = "Assets/Decrepit Dungeon LITE/Prefabs/" + module + ".prefab";
            var g = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(source)); _create(g);
            foreach (var r in g.GetComponentsInChildren<Renderer>()) r.sharedMaterials = r.sharedMaterials.Select(ConvertMaterial).ToArray();
            foreach (var t in g.GetComponentsInChildren<Transform>()) { t.gameObject.layer = 0; GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic); }
            PrefabUtility.SaveAsPrefabAsset(g, destination); _destroy(g);
        }
        private static Material ConvertMaterial(Material source)
        {
            string path = "Assets/Materials/Dungeon/Decrepit/" + source.name + ".mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path); if (existing != null) return existing;
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = source.name, enableInstancing = true };
            if (source.HasProperty("_MainTex")) { m.SetTexture("_BaseMap", source.GetTexture("_MainTex")); m.SetTextureScale("_BaseMap", source.GetTextureScale("_MainTex")); }
            if (source.HasProperty("_Color")) m.SetColor("_BaseColor", source.GetColor("_Color"));
            foreach (var field in new[] { "_BumpMap", "_OcclusionMap", "_MetallicGlossMap", "_EmissionMap" }) if (source.HasProperty(field)) m.SetTexture(field, source.GetTexture(field));
            if (m.GetTexture("_BumpMap") != null) m.EnableKeyword("_NORMALMAP");
            if (m.GetTexture("_OcclusionMap") != null) m.EnableKeyword("_OCCLUSIONMAP");
            if (source.HasProperty("_BumpScale")) m.SetFloat("_BumpScale", source.GetFloat("_BumpScale"));
            m.SetFloat("_Smoothness", source.HasProperty("_Glossiness") ? source.GetFloat("_Glossiness") : .25f);
            if (source.HasProperty("_Metallic")) m.SetFloat("_Metallic", source.GetFloat("_Metallic"));
            AssetDatabase.CreateAsset(m, path); return m;
        }
    }
}
