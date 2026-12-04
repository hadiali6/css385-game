using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ActionPlatformer.Editor
{
    public static class DungeonUpgradeBuilder
    {
        private static Action<UnityEngine.Object> _create, _modify, _destroy;
        private static Action<string> _log;
        private static Material _stone, _trim, _floor, _iron, _steel, _playerMat, _basicMat, _bruteMat, _flyMat, _glow, _green;
        private static GameObject[] _enemyPrefabs;
        public static void Upgrade(Action<UnityEngine.Object> create,Action<UnityEngine.Object> modify,Action<UnityEngine.Object> destroy,Action<string> log)
        {
            if (File.Exists("Assets/Prefabs/Enemies/DungeonSkeletonBase.prefab"))
                throw new InvalidOperationException("Legacy dungeon regeneration is retired: it would overwrite the revamped levels, skeleton roster and player builds. Edit the authored levels instead.");
            if(SceneManager.GetActiveScene().isDirty) throw new InvalidOperationException("Save the current scene before upgrading.");
            _create=create; _modify=modify; _destroy=destroy; _log=log;
            Directory.CreateDirectory("Assets/Prefabs/Player"); Directory.CreateDirectory("Assets/Prefabs/Enemies"); Directory.CreateDirectory("Assets/Materials/Dungeon");
            AssetDatabase.Refresh();
            _stone=Mat("Stone",new Color(.15f,.17f,.21f)); _trim=Mat("Trim",new Color(.29f,.31f,.36f)); _floor=Mat("Floor",new Color(.22f,.23f,.27f)); _iron=Mat("Iron",new Color(.09f,.1f,.13f));
            _steel=Mat("Steel",new Color(.68f,.75f,.83f)); _playerMat=Mat("PlayerCloth",new Color(.15f,.55f,.8f)); _basicMat=Mat("BasicArmor",new Color(.5f,.24f,.18f)); _bruteMat=Mat("BruteArmor",new Color(.32f,.28f,.19f)); _flyMat=Mat("FlyingArmor",new Color(.48f,.24f,.64f));
            _glow=Mat("TelegraphGold",new Color(1f,.5f,.07f)); _green=Mat("Checkpoint",new Color(.14f,.65f,.38f));
            _enemyPrefabs=new[]{EnemyPrefab(0),EnemyPrefab(1),EnemyPrefab(2)};
            UpgradeLevel(false); UpgradeLevel(true); AssetDatabase.SaveAssets();
        }
        private static Material Mat(string name,Color color)
        {
            string path="Assets/Materials/Dungeon/"+name+".mat";
            var material=AssetDatabase.LoadAssetAtPath<Material>(path); if(material!=null) return material;
            material=new Material(Shader.Find("Universal Render Pipeline/Lit")) { name=name,color=color };
            AssetDatabase.CreateAsset(material,path); _create(material); return material;
        }
        private static GameObject Object(string name,Transform parent=null,params Type[] types)
        {
            var obj=new GameObject(name,types); _create(obj); if(parent!=null) obj.transform.SetParent(parent,false); return obj;
        }
        private static Transform Bone(string name,Transform parent,Vector3 local)
        {
            var obj=Object(name,parent); obj.transform.localPosition=local; return obj.transform;
        }
        private static GameObject Part(string name,Transform parent,Vector3 local,Vector3 scale,Material material,PrimitiveType type=PrimitiveType.Cube,bool solid=false)
        {
            var obj=GameObject.CreatePrimitive(type); obj.name=name; _create(obj); obj.transform.SetParent(parent,false); obj.transform.localPosition=local; obj.transform.localScale=scale;
            obj.GetComponent<MeshRenderer>().sharedMaterial=material;
            if(!solid) { _destroy(obj.GetComponent<Collider>()); obj.layer=2; }
            return obj;
        }
        private static GameObject Block(string name,Transform parent,Vector3 position,Vector3 size,Material material) => Part(name,parent,position,size,material,PrimitiveType.Cube,true);
        private static void Ref(UnityEngine.Object obj,string name,UnityEngine.Object value) { var so=new SerializedObject(obj); so.FindProperty(name).objectReferenceValue=value; so.ApplyModifiedPropertiesWithoutUndo(); }
        private static void Float(UnityEngine.Object obj,string name,float value) { var so=new SerializedObject(obj); so.FindProperty(name).floatValue=value; so.ApplyModifiedPropertiesWithoutUndo(); }
        private static void Bool(UnityEngine.Object obj,string name,bool value) { var so=new SerializedObject(obj); so.FindProperty(name).boolValue=value; so.ApplyModifiedPropertiesWithoutUndo(); }
        private static void TextValue(UnityEngine.Object obj,string name,string value) { var so=new SerializedObject(obj); so.FindProperty(name).stringValue=value; so.ApplyModifiedPropertiesWithoutUndo(); }
        private static void Vector(UnityEngine.Object obj,string name,Vector3 value) { var so=new SerializedObject(obj); so.FindProperty(name).vector3Value=value; so.ApplyModifiedPropertiesWithoutUndo(); }
        private static Transform Humanoid(Transform root,Material cloth,bool brute,bool flying,out Transform socket)
        {
            float size=brute?1.4f:1f; float breadth=brute?1.55f:1f;
            var model=Bone("ModelRoot",root,Vector3.zero); var hips=Bone("Hips",model,new Vector3(0,.9f*size,0));
            Part("Body",hips,new Vector3(0,.36f*size,0),new Vector3(.65f*breadth,.72f*size,.4f*breadth),cloth);
            var spine=Bone("Spine",hips,new Vector3(0,.6f*size,0)); var head=Bone("Head",spine,new Vector3(0,.28f*size,0));
            Part("HeadMesh",head,Vector3.zero,new Vector3(.38f*size,.4f*size,.38f*size),_steel,PrimitiveType.Sphere);
            for(int side=-1;side<=1;side+=2)
            {
                string label=side<0?"Left":"Right";
                var arm=Bone(label+"UpperArm",spine,new Vector3(side*.48f*breadth,-.12f*size,0));
                Part(label+"Shoulder",arm,Vector3.zero,new Vector3(.3f*breadth,.27f*size,.38f*breadth),brute?_iron:cloth);
                var forearm=Bone(label+"Forearm",arm,new Vector3(side*.06f,-.32f*size,0));
                Part(label+"ArmMesh",forearm,Vector3.zero,new Vector3(.18f*size,.5f*size,.18f*size),cloth);
                Bone(label+"Hand",forearm,new Vector3(0,-.22f*size,.08f));
                var thigh=Bone(label+"UpperLeg",hips,new Vector3(side*.2f*breadth,-.24f*size,0));
                var shin=Bone(label+"LowerLeg",thigh,new Vector3(0,-.3f*size,0));
                Part(label+"LegMesh",shin,Vector3.zero,new Vector3(.22f*breadth,.6f*size,.25f*size),_iron);
                Part(label+"Foot",shin,new Vector3(0,-.23f*size,.08f),new Vector3(.27f*breadth,.15f*size,.42f*size),_iron);
            }
            socket=Bone("WeaponSocket",spine.Find("RightUpperArm/RightForearm/RightHand"),Vector3.zero);
            Part("SwordGrip",socket,new Vector3(0,0,.08f),new Vector3(.1f,.1f,.3f),_iron);
            Part("SwordGuard",socket,new Vector3(0,0,.26f),new Vector3(brute?.65f:.4f,.1f,.1f),_glow);
            Part(brute?"HeavyBlade":"SwordBlade",socket,new Vector3(0,0,brute?1f:.8f),new Vector3(brute?.36f:.13f,.07f,brute?1.5f:1.1f),_steel);
            if(brute)
            {
                Part("ChestPlate",hips,new Vector3(0,.4f*size,.25f),new Vector3(1.1f,1f,.18f),_iron);
                Part("HelmetCrest",head,new Vector3(0,.25f,0),new Vector3(.2f,.3f,.4f),_glow);
            }
            if(flying)
            {
                for(int side=-1;side<=1;side+=2)
                {
                    var wing=Part(side<0?"LeftWing":"RightWing",spine,new Vector3(side*1.05f,.1f,-.15f),new Vector3(1.45f,.18f,.7f),cloth);
                    wing.transform.localRotation=Quaternion.Euler(0,0,side*25f);
                    Part("WingTip",spine,new Vector3(side*1.9f,.5f,-.15f),new Vector3(.7f,.08f,.45f),_steel);
                }
                Part("HoverHalo",head,new Vector3(0,.36f,0),new Vector3(.7f,.06f,.7f),_glow,PrimitiveType.Cylinder);
            }
            return model;
        }
        private static SwordHitbox Sword(Transform root,Transform socket,CombatTeam team,float radius,Vector3 center)
        {
            var hit=socket.gameObject.AddComponent<SwordHitbox>(); Ref(hit,"_owner",root); Float(hit,"_radius",radius); Vector(hit,"_localCenter",center);
            var so=new SerializedObject(hit); so.FindProperty("_team").enumValueIndex=(int)team; so.ApplyModifiedPropertiesWithoutUndo(); return hit;
        }
        private static Transform Slash(Transform root,Vector3 center,float width)
        {
            var slash=Part("SlashArc",root,center,new Vector3(width,.06f,.45f),_glow); slash.SetActive(false); return slash.transform;
        }
        private static GameObject EnemyPrefab(int kind)
        {
            string name=kind==0?"BasicEnemy":kind==1?"BruteEnemy":"FlyingEnemy";
            string path="Assets/Prefabs/Enemies/"+name+".prefab";
            if(File.Exists(path)) throw new InvalidOperationException("Will not overwrite existing enemy prefab: "+path);
            var root=Object(name,null,typeof(CapsuleCollider),typeof(Rigidbody)); root.layer=2;
            var collider=root.GetComponent<CapsuleCollider>(); collider.height=kind==1?2.8f:2f; collider.radius=kind==1?.65f:.4f; collider.center=Vector3.up*collider.height*.5f;
            var rigidbody=root.GetComponent<Rigidbody>(); rigidbody.isKinematic=true; rigidbody.useGravity=false;
            if(kind!=2)
            {
                var agent=root.AddComponent<UnityEngine.AI.NavMeshAgent>(); agent.height=collider.height; agent.radius=collider.radius;
                agent.speed=kind==1?2.1f:3.5f; agent.acceleration=10f; agent.stoppingDistance=kind==1?2.5f:1.8f;
            }
            var model=Humanoid(root.transform,kind==0?_basicMat:kind==1?_bruteMat:_flyMat,kind==1,kind==2,out var socket);
            var center=new Vector3(0,kind==1?1.3f:1f,kind==1?1.7f:1.2f);
            var sword=Sword(root.transform,socket,CombatTeam.Enemy,kind==1?1.5f:1f,center);
            var slash=Slash(root.transform,center,kind==1?3f:2f);
            var telegraph=Part("WindupTelegraph",model,new Vector3(0,.05f,0),new Vector3(kind==1?5f:3f,.035f,kind==1?5f:3f),_glow,PrimitiveType.Cylinder); telegraph.SetActive(false);
            var enemy=root.AddComponent<EnemyController>(); Ref(enemy,"_modelRoot",model); Ref(enemy,"_weaponSocket",socket); Ref(enemy,"_sword",sword); Ref(enemy,"_slash",slash); Ref(enemy,"_telegraph",telegraph);
            Bool(enemy,"_flying",kind==2); Float(enemy,"_maxHealth",kind==1?100f:kind==2?30f:36f); Float(enemy,"_moveSpeed",kind==1?2.1f:kind==2?4f:3.5f);
            Float(enemy,"_damage",kind==1?32f:kind==2?18f:14f); Float(enemy,"_windup",kind==1?1.1f:kind==2?.8f:.6f);
            Float(enemy,"_activeDuration",kind==2?.65f:kind==1?.4f:.25f); Float(enemy,"_cooldown",kind==1?1.7f:1.2f);
            Float(enemy,"_staggerThreshold",kind==1?45f:10f); Float(enemy,"_attackRange",kind==1?3f:2.2f);
            var prefab=PrefabUtility.SaveAsPrefabAsset(root,path); _create(prefab); _destroy(root); return prefab;
        }
        private static GameObject Root(Scene scene,string name)
        {
            foreach(var root in scene.GetRootGameObjects()) if(root.name==name) return root;
            throw new InvalidOperationException("Required existing object missing: "+name);
        }
        private static void Inspect(GameObject obj)
        {
            _log(obj.name+": "+string.Join(",",Array.ConvertAll(obj.GetComponentsInChildren<Component>(true),c=>c==null?"Missing":c.GetType().Name)));
        }
        private static GameObject Zone(string name,Transform parent,Vector3 position,Vector3 size)
        {
            var obj=Object(name,parent,typeof(BoxCollider),typeof(Rigidbody)); obj.transform.localPosition=position;
            var collider=obj.GetComponent<BoxCollider>(); collider.isTrigger=true; collider.size=size;
            var body=obj.GetComponent<Rigidbody>(); body.isKinematic=true; body.useGravity=false; return obj;
        }
        private static void UpgradeLevel(bool cathedral)
        {
            string sceneName=cathedral?"Level_02":"Level_01";
            var scene=EditorSceneManager.OpenScene("Assets/Scenes/"+sceneName+".unity");
            var player=Root(scene,"Player"); var camera=Root(scene,"Main Camera"); var light=Root(scene,"Directional Light"); var session=Root(scene,"LevelSession").GetComponent<LevelSession>(); var spawn=Root(scene,"StartSpawn"); var canvas=Root(scene,"Canvas");
            foreach(var obj in scene.GetRootGameObjects()) Inspect(obj);
            foreach(var obj in scene.GetRootGameObjects())
            {
                if(obj==player || obj==camera || obj==light || obj==session.gameObject || obj==spawn || obj==canvas || obj.name=="EventSystem") continue;
                // Stop rather than deleting unrelated in-progress scene work.
                bool known=obj.GetComponent<Checkpoint>()!=null || obj.GetComponent<KillPlane>()!=null || obj.GetComponent<GoalZone>()!=null || obj.name=="CheckpointSpawn" || obj.name=="CheckpointMarker" || obj.name=="GoalMarker" || obj.name=="Momentum_Ramp" || obj.name=="Camera_Test_Wall" || obj.name.StartsWith("Start_") || obj.name.StartsWith("Gap_") || obj.name.StartsWith("Rise_") || obj.name.StartsWith("Corner_") || obj.name=="Strafe_Obstruction" || obj.name=="Upper_Runway" || obj.name.StartsWith("Final_");
                if(!known) throw new InvalidOperationException("Unexpected scene object: "+obj.name);
            }
            foreach(var obj in scene.GetRootGameObjects()) if(obj!=player && obj!=camera && obj!=light && obj!=session.gameObject && obj!=spawn && obj!=canvas && obj.name!="EventSystem") _destroy(obj);
            _modify(player); _modify(player.transform); _modify(session); _modify(spawn.transform); _modify(camera.transform); _modify(light.GetComponent<Light>());
            foreach(Transform child in player.transform) { if(child.name!="PlayerVisual" && child.name!="SlashVisual") throw new InvalidOperationException("Unexpected player child: "+child.name); }
            var children=new List<GameObject>(); foreach(Transform child in player.transform) children.Add(child.gameObject); foreach(var child in children) _destroy(child);
            var model=Humanoid(player.transform,_playerMat,false,false,out var socket);
            var sword=Sword(player.transform,socket,CombatTeam.Player,1.15f,new Vector3(0,1,1.3f));
            var combat=player.GetComponent<PlayerCombat>(); _modify(combat); Ref(combat,"_weaponSocket",socket); Ref(combat,"_swordHitbox",sword); Ref(combat,"_slash",Slash(player.transform,new Vector3(0,1,1.3f),2.2f));
            var health=player.AddComponent<PlayerHealth>(); Ref(session,"_health",health);
            player.transform.SetPositionAndRotation(new Vector3(0,.08f,-10f),Quaternion.identity); spawn.transform.SetPositionAndRotation(player.transform.position,player.transform.rotation);
            var motor=player.GetComponent<PlayerController>(); _modify(motor); Ref(motor,"_camera",null);
            string playerPath="Assets/Prefabs/Player/Player.prefab";
            if(!cathedral) { var prefab=PrefabUtility.SaveAsPrefabAssetAndConnect(player,playerPath,InteractionMode.AutomatedAction); _create(prefab); }
            // Second scene preserves its motor configuration while connecting to the reusable player prefab.
            else PrefabUtility.SaveAsPrefabAssetAndConnect(player,playerPath,InteractionMode.AutomatedAction);
            Ref(motor,"_camera",camera.transform);
            Ref(session,"_player",motor); Ref(session,"_input",player.GetComponent<PlayerInputReader>()); Ref(session,"_combat",combat);
            var orbit=camera.GetComponent<ThirdPersonCamera>(); _modify(orbit); Ref(orbit,"_target",player.transform); Ref(orbit,"_input",player.GetComponent<PlayerInputReader>());
            camera.transform.SetPositionAndRotation(player.transform.position+new Vector3(0,3,-5),Quaternion.Euler(15,0,0));
            light.GetComponent<Light>().intensity=.35f;
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight=new Color(.22f,.24f,.29f);
            var geometry=Object("DungeonGeometry").transform; var mechanics=Object("EncountersAndCheckpoints").transform;
            int rooms=cathedral?4:3; float half=cathedral?18f:14f; float spacing=half*2f+6f;
            for(int room=0;room<rooms;room++)
            {
                float z=room*spacing; BuildRoom(geometry,z,half,cathedral);
                var gate=Block("EncounterExitGate",mechanics,new Vector3(0,4,z+half-.5f),new Vector3(6,8,.4f),_iron);
                // Gate is excluded from static bake; a carving obstacle provides its runtime NavMesh cut.
                var obstacle=gate.AddComponent<UnityEngine.AI.NavMeshObstacle>(); obstacle.shape=UnityEngine.AI.NavMeshObstacleShape.Box; obstacle.center=Vector3.zero; obstacle.size=Vector3.one; obstacle.carving=true;
                var zone=Zone("Room_"+(room+1),mechanics,new Vector3(0,4,z),new Vector3(half*2f-1f,8f,half*2f-1f));
                var encounter=zone.AddComponent<EncounterRoom>(); Ref(encounter,"_session",session); Ref(encounter,"_playerHealth",health); Ref(encounter,"_exitGate",gate); Float(encounter,"_exitZ",z+half);
                var enemies=new List<EnemyController>();
                int basics=room==0?2:3;
                for(int i=0;i<basics;i++) enemies.Add(SpawnEnemy(0,mechanics,new Vector3((i%2==0?-1:1)*5,0,z+2+i*3)));
                if(room>0 || cathedral) enemies.Add(SpawnEnemy(1,mechanics,new Vector3(-7,0,z+5)));
                if(cathedral) { enemies.Add(SpawnEnemy(2,mechanics,new Vector3(4,3,z+3))); if(room>=2) enemies.Add(SpawnEnemy(2,mechanics,new Vector3(-4,3,z+8))); }
                var so=new SerializedObject(encounter); var array=so.FindProperty("_enemies"); array.arraySize=enemies.Count; for(int i=0;i<enemies.Count;i++) array.GetArrayElementAtIndex(i).objectReferenceValue=enemies[i]; so.ApplyModifiedPropertiesWithoutUndo();
                if(room<rooms-1)
                {
                    float hallZ=z+half+3f;
                    Block("CorridorFloor",geometry,new Vector3(0,-.5f,hallZ),new Vector3(7,1,6),_floor);
                    Block("CorridorLeft",geometry,new Vector3(-3.8f,3,hallZ),new Vector3(.6f,6,6),_stone);
                    Block("CorridorRight",geometry,new Vector3(3.8f,3,hallZ),new Vector3(.6f,6,6),_stone);
                    Checkpoint(session,mechanics,new Vector3(0,.08f,hallZ));
                }
            }
            float finish=(rooms-1)*spacing+half+4f;
            Block("GoalAlcoveFloor",geometry,new Vector3(0,-.5f,finish),new Vector3(8,1,8),_floor);
            Checkpoint(session,mechanics,new Vector3(0,.08f,finish-1f));
            var goal=Zone("GoalZone",mechanics,new Vector3(0,1.5f,finish+2f),new Vector3(5,3,2)); var goalScript=goal.AddComponent<GoalZone>(); Ref(goalScript,"_session",session); TextValue(goalScript,"_nextScene",cathedral?"MainMenu":"Level_02");
            Block("GoalPillarLeft",geometry,new Vector3(-3,2,finish+2),new Vector3(.4f,4,.4f),_glow); Block("GoalPillarRight",geometry,new Vector3(3,2,finish+2),new Vector3(.4f,4,.4f),_glow);
            var kill=Zone("KillPlane",mechanics,new Vector3(0,-10,finish*.5f),new Vector3(160,3,finish+100)); Ref(kill.AddComponent<KillPlane>(),"_session",session);
            AddHud(canvas,health,sceneName);
            var surface=geometry.gameObject.AddComponent<Unity.AI.Navigation.NavMeshSurface>(); surface.collectObjects=Unity.AI.Navigation.CollectObjects.Children; surface.useGeometry=UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders; surface.layerMask=1; surface.BuildNavMesh();
            if(surface.navMeshData==null) throw new InvalidOperationException("NavMesh bake failed: "+sceneName);
            string navPath="Assets/Scenes/"+sceneName+"_DungeonNavMesh.asset"; AssetDatabase.CreateAsset(surface.navMeshData,navPath); _create(surface.navMeshData);
            EditorUtility.SetDirty(surface); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); _log("Saved dungeon "+sceneName+" with "+rooms+" rooms and baked NavMesh.");
        }
        private static EnemyController SpawnEnemy(int kind,Transform parent,Vector3 position)
        {
            var obj=(GameObject)PrefabUtility.InstantiatePrefab(_enemyPrefabs[kind]); _create(obj); obj.transform.SetParent(parent,false); obj.transform.localPosition=position; obj.transform.rotation=Quaternion.Euler(0,180,0); obj.SetActive(false); return obj.GetComponent<EnemyController>();
        }
        private static void BuildRoom(Transform geometry,float z,float half,bool cathedral)
        {
            float height=cathedral?11:8;
            var room=Bone("RoomGeometry",geometry,new Vector3(0,0,z));
            Block("RoomFloor",room,new Vector3(0,-.5f,0),new Vector3(half*2,1,half*2),_floor);
            Block("WallLeft",room,new Vector3(-half-.4f,height*.5f,0),new Vector3(.8f,height,half*2),_stone);
            Block("WallRight",room,new Vector3(half+.4f,height*.5f,0),new Vector3(.8f,height,half*2),_stone);
            for(int side=-1;side<=1;side+=2)
            {
                float width=half-3f;
                Block("DoorWallLeft",room,new Vector3(-(half+3f)*.5f,height*.5f,side*half),new Vector3(width,height,.8f),_stone);
                Block("DoorWallRight",room,new Vector3((half+3f)*.5f,height*.5f,side*half),new Vector3(width,height,.8f),_stone);
                Block("DoorLintel",room,new Vector3(0,height-1.5f,side*half),new Vector3(6,3,.8f),_trim);
            }
            for(int side=-1;side<=1;side+=2) for(int row=-1;row<=1;row+=2)
            {
                float x=side*(half-5); float pz=row*(half-6);
                Block("PillarBase",room,new Vector3(x,.25f,pz),new Vector3(2,.5f,2),_trim);
                Block("PillarShaft",room,new Vector3(x,height*.5f,pz),new Vector3(1.2f,height,1.2f),_trim);
                Block("PillarCapital",room,new Vector3(x,height-.2f,pz),new Vector3(2,.5f,2),_trim);
            }
            if(cathedral)
            {
                Block("UpperSideLedge",room,new Vector3(-half+2,2.5f,0),new Vector3(4,.5f,16),_trim);
                var ramp=Block("LedgeAccessRamp",room,new Vector3(-half+2,1.2f,-11),new Vector3(4,.5f,7),_trim); ramp.transform.localRotation=Quaternion.Euler(-20,0,0);
                Block("CrossRafter",room,new Vector3(0,4f,8),new Vector3(half*2,.3f,1.2f),_iron);
            }
            for(int side=-1;side<=1;side+=2)
            {
                var torch=Object("BrazierLight",room,typeof(Light)); torch.transform.localPosition=new Vector3(side*(half-2),3,0);
                var source=torch.GetComponent<Light>(); source.type=LightType.Point; source.color=new Color(1,.65f,.32f); source.range=half*1.7f; source.intensity=12f;
                Part("Brazier",room,new Vector3(side*(half-2),2.8f,0),new Vector3(.5f,.8f,.5f),_glow);
            }
        }
        private static void Checkpoint(LevelSession session,Transform parent,Vector3 position)
        {
            var marker=Bone("CheckpointSpawn",parent,position);
            var zone=Zone("Checkpoint",parent,position+Vector3.up,new Vector3(5,3,2)); var checkpoint=zone.AddComponent<Checkpoint>(); Ref(checkpoint,"_session",session); Ref(checkpoint,"_respawnPoint",marker);
            Block("CheckpointStrip",parent,new Vector3(position.x,.02f,position.z),new Vector3(5,.04f,1),_green);
        }
        private static void AddHud(GameObject canvas,PlayerHealth health,string scene)
        {
            var labelObj=Object("HP",canvas.transform,typeof(RectTransform));
            var text=labelObj.AddComponent<TMPro.TextMeshProUGUI>(); text.font=AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset"); text.fontSize=30; text.color=new Color(.5f,.85f,1); text.raycastTarget=false; text.alignment=TMPro.TextAlignmentOptions.Center;
            var rect=text.rectTransform; rect.anchorMin=rect.anchorMax=new Vector2(.5f,1); rect.pivot=new Vector2(.5f,1); rect.anchoredPosition=new Vector2(0,-100); rect.sizeDelta=new Vector2(1200,55);
            text.text="HP: 100 / 100";
            var hud=labelObj.AddComponent<PlayerHPReadout>(); Ref(hud,"_health",health); Ref(hud,"_label",text);
            foreach(var existing in canvas.GetComponentsInChildren<TMPro.TMP_Text>()) if(existing.name=="Controls") { _modify(existing); existing.text=scene+" | WASD / Mouse / Space / LMB | Shift air dash | F5 save | Tab menu | Esc unlock"; }
        }
    }
}
