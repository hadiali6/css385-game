using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ActionPlatformer.Editor
{
    public static class FoundationSceneBuilder
    {
        private static Action<UnityEngine.Object> _created;
        private static Action<UnityEngine.Object> _destroy;
        private static Material _white, _blue, _green, _gold;
        private static TMPro.TMP_FontAsset _font;

        public static void Build(Action<UnityEngine.Object> created, Action<UnityEngine.Object> destroy)
        {
            string[] paths={"Assets/Scenes/MainMenu.unity","Assets/Scenes/Level_01.unity","Assets/Scenes/Level_02.unity"};
            foreach(string path in paths) if(File.Exists(path)) throw new InvalidOperationException("Will not overwrite existing scene: "+path);
            if(SceneManager.GetActiveScene().isDirty) throw new InvalidOperationException("Save the current scene before building.");
            _created=created; _destroy=destroy;
            Directory.CreateDirectory("Assets/Scenes"); Directory.CreateDirectory("Assets/Materials/Foundation");
            AssetDatabase.Refresh();
            string[] fonts=AssetDatabase.FindAssets("t:TMP_FontAsset");
            if(fonts.Length == 0) throw new InvalidOperationException("Import TMP essentials first.");
            _font=AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            if (_font == null) throw new InvalidOperationException("Primary TMP font is missing.");
            _white=Material("White",new Color(0.78f,0.82f,0.86f));
            _blue=Material("Player",new Color(0.1f,0.55f,0.95f));
            _green=Material("Checkpoint",new Color(0.12f,0.85f,0.48f));
            _gold=Material("GoalSlash",new Color(1f,0.65f,0.1f));
            BuildLevel(false); BuildLevel(true); BuildMenu();
            var list=new List<EditorBuildSettingsScene>();
            foreach(string path in paths) list.Add(new EditorBuildSettingsScene(path,true));
            foreach(var scene in EditorBuildSettings.scenes) if(!Array.Exists(paths,p=>p==scene.path)) list.Add(scene);
            EditorBuildSettings.scenes=list.ToArray(); AssetDatabase.SaveAssets();
        }
        private static Material Material(string name,Color color)
        {
            string path="Assets/Materials/Foundation/"+name+".mat";
            var existing=AssetDatabase.LoadAssetAtPath<Material>(path); if(existing != null) return existing;
            Shader shader=Shader.Find(UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline != null ? "Universal Render Pipeline/Lit" : "Standard");
            var material=new Material(shader) { name=name, color=color }; AssetDatabase.CreateAsset(material,path); _created(material); return material;
        }
        private static GameObject Object(string name,params Type[] components)
        {
            var obj=new GameObject(name,components); _created(obj); return obj;
        }
        private static GameObject Cube(string name,Vector3 position,Vector3 size,Material material)
        {
            var obj=GameObject.CreatePrimitive(PrimitiveType.Cube); obj.name=name; _created(obj);
            obj.transform.position=position; obj.transform.localScale=size; obj.GetComponent<MeshRenderer>().sharedMaterial=material; return obj;
        }
        private static void Ref(UnityEngine.Object component,string field,UnityEngine.Object value)
        {
            var so=new SerializedObject(component); so.FindProperty(field).objectReferenceValue=value; so.ApplyModifiedPropertiesWithoutUndo();
        }
        private static void String(UnityEngine.Object component,string field,string value)
        {
            var so=new SerializedObject(component); so.FindProperty(field).stringValue=value; so.ApplyModifiedPropertiesWithoutUndo();
        }
        private static Transform Pose(string name,Vector3 position,float yaw=0f)
        {
            var obj=Object(name); obj.transform.SetPositionAndRotation(position,Quaternion.Euler(0,yaw,0)); return obj.transform;
        }
        private static void CameraAndLight(out Camera camera)
        {
            var cam=Object("Main Camera",typeof(Camera),typeof(AudioListener)); cam.tag="MainCamera";
            camera=cam.GetComponent<Camera>(); camera.nearClipPlane=0.08f; camera.farClipPlane=300f;
            camera.clearFlags=CameraClearFlags.SolidColor; camera.backgroundColor=new Color(0.065f,0.09f,0.14f);
            if(UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline != null)
                cam.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            var light=Object("Directional Light",typeof(Light)); light.transform.rotation=Quaternion.Euler(45,-30,0);
            var source=light.GetComponent<Light>(); source.type=LightType.Directional; source.intensity=1.4f; source.shadows=LightShadows.Soft;
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight=new Color(0.55f,0.6f,0.7f);
        }
        private static RectTransform Canvas()
        {
            var obj=Object("Canvas",typeof(RectTransform),typeof(UnityEngine.Canvas),typeof(UnityEngine.UI.CanvasScaler),typeof(UnityEngine.UI.GraphicRaycaster));
            obj.GetComponent<UnityEngine.Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
            var scaler=obj.GetComponent<UnityEngine.UI.CanvasScaler>(); scaler.uiScaleMode=UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1920,1080); scaler.matchWidthOrHeight=0.5f;
            var events=Object("EventSystem",typeof(UnityEngine.EventSystems.EventSystem),typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
            events.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>().AssignDefaultActions();
            return obj.GetComponent<RectTransform>();
        }
        private static TMPro.TextMeshProUGUI Text(string name,Transform parent,string text,Vector2 position,Vector2 size,float fontSize)
        {
            var obj=Object(name,typeof(RectTransform)); obj.transform.SetParent(parent,false);
            var label=obj.AddComponent<TMPro.TextMeshProUGUI>(); label.font=_font; label.text=text; label.fontSize=fontSize; label.color=Color.white; label.raycastTarget=false;
            label.alignment=TMPro.TextAlignmentOptions.Center;
            var rect=obj.GetComponent<RectTransform>(); rect.anchorMin=rect.anchorMax=new Vector2(0.5f,0.5f); rect.pivot=new Vector2(0.5f,0.5f); rect.anchoredPosition=position; rect.sizeDelta=size;
            return label;
        }
        private static UnityEngine.UI.Button Button(string name,Transform parent,string caption,float y,out TMPro.TextMeshProUGUI label)
        {
            var obj=Object(name,typeof(RectTransform),typeof(UnityEngine.UI.Image),typeof(UnityEngine.UI.Button)); obj.transform.SetParent(parent,false);
            var rect=obj.GetComponent<RectTransform>(); rect.anchorMin=rect.anchorMax=new Vector2(0.5f,0.5f); rect.sizeDelta=new Vector2(560,86); rect.anchoredPosition=new Vector2(0,y);
            var image=obj.GetComponent<UnityEngine.UI.Image>(); image.color=new Color(0.12f,0.24f,0.36f); image.raycastTarget=true;
            var button=obj.GetComponent<UnityEngine.UI.Button>(); button.targetGraphic=image;
            var colors=button.colors; colors.highlightedColor=new Color(0.55f,0.85f,1f); colors.disabledColor=new Color(0.35f,0.35f,0.35f); button.colors=colors;
            label=Text("Label",obj.transform,caption,Vector2.zero,new Vector2(540,78),32); return button;
        }
        private static void BuildMenu()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single); CameraAndLight(out var camera);
            var canvas=Canvas(); Text("Title",canvas,"ACTION / TRAVERSAL",new Vector2(0,320),new Vector2(900,100),56);
            Text("Subtitle",canvas,"Movement & melee foundation  /  Whitebox courses",new Vector2(0,240),new Vector2(1000,70),26);
            var cont=Button("Continue",canvas,"Continue",120,out var unused);
            var one=Button("LevelOne",canvas,"Level 1",10,out var oneLabel);
            var two=Button("LevelTwo",canvas,"Level 2",-100,out var twoLabel);
            var reset=Button("ResetSave",canvas,"Reset Save Data",-210,out unused);
            Text("Hint",canvas,"WASD move   •   Mouse orbit   •   Space double jump   •   LMB combo",new Vector2(0,-340),new Vector2(1400,60),25);
            var menu=canvas.gameObject.AddComponent<MainMenuUI>(); Ref(menu,"_continueButton",cont); Ref(menu,"_levelOneButton",one); Ref(menu,"_levelTwoButton",two); Ref(menu,"_resetButton",reset); Ref(menu,"_levelOneLabel",oneLabel); Ref(menu,"_levelTwoLabel",twoLabel);
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene(),"Assets/Scenes/MainMenu.unity");
        }
        private static GameObject Trigger(string name,Vector3 position,Vector3 size)
        {
            var obj=Object(name,typeof(BoxCollider),typeof(Rigidbody)); obj.transform.position=position;
            var collider=obj.GetComponent<BoxCollider>(); collider.isTrigger=true; collider.size=size;
            var body=obj.GetComponent<Rigidbody>(); body.isKinematic=true; body.useGravity=false; return obj;
        }
        private static void CheckpointZone(LevelSession session,Vector3 feet,float yaw=0f)
        {
            var zone=Trigger("Checkpoint",feet+Vector3.up,new Vector3(5,3,2));
            var checkpoint=zone.AddComponent<Checkpoint>(); Ref(checkpoint,"_session",session);
            Ref(checkpoint,"_respawnPoint",Pose("CheckpointSpawn",feet+Vector3.up*0.08f,yaw));
            Cube("CheckpointMarker",feet+Vector3.down*0.02f,new Vector3(4,0.08f,1),_green);
        }
        private static void BuildLevel(bool vertical)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single); CameraAndLight(out var camera);
            string scene=vertical?"Level_02":"Level_01";
            var player=Object("Player",typeof(CharacterController)); player.layer=2;
            var cc=player.GetComponent<CharacterController>(); cc.height=2f; cc.radius=0.4f; cc.center=new Vector3(0,1,0); cc.skinWidth=0.04f; cc.stepOffset=0.3f; cc.slopeLimit=55; cc.minMoveDistance=0f;
            var input=player.AddComponent<PlayerInputReader>(); var motor=player.AddComponent<PlayerController>(); var combat=player.AddComponent<PlayerCombat>();
            var body=GameObject.CreatePrimitive(PrimitiveType.Capsule); body.name="PlayerVisual"; _created(body); body.layer=2; _destroy(body.GetComponent<Collider>());
            body.transform.SetParent(player.transform,false); body.transform.localPosition=Vector3.up; body.transform.localScale=new Vector3(0.8f,1f,0.8f); body.GetComponent<MeshRenderer>().sharedMaterial=_blue;
            var slash=Cube("SlashVisual",Vector3.zero,new Vector3(1.7f,0.08f,0.35f),_gold); _destroy(slash.GetComponent<Collider>()); slash.layer=2; slash.transform.SetParent(player.transform,false); slash.SetActive(false); Ref(combat,"_slash",slash.transform);
            var orbit=camera.gameObject.AddComponent<ThirdPersonCamera>(); Ref(orbit,"_target",player.transform); Ref(orbit,"_input",input); Ref(motor,"_camera",camera.transform);
            var spawn=Pose("StartSpawn",new Vector3(0,0.08f,-9)); player.transform.position=spawn.position;
            var session=Object("LevelSession").AddComponent<LevelSession>(); Ref(session,"_player",motor); Ref(session,"_input",input); Ref(session,"_combat",combat); Ref(session,"_camera",orbit); Ref(session,"_spawn",spawn);
            Vector3 goal;
            if(!vertical)
            {
                Cube("Start_BHop_Runway",new Vector3(0,-0.5f,0),new Vector3(10,1,24),_white);
                Cube("Gap_Landing_1",new Vector3(0,-0.5f,20),new Vector3(7,1,8),_white);
                Cube("Gap_Landing_2",new Vector3(4,0.5f,33),new Vector3(7,1,10),_white);
                CheckpointZone(session,new Vector3(4,1f,31));
                var ramp=Cube("Momentum_Ramp",new Vector3(4,1.48f,42),new Vector3(7,1,10),_white); ramp.transform.rotation=Quaternion.Euler(-12,0,0);
                Cube("Upper_Runway",new Vector3(4,2.5f,54),new Vector3(7,1,16),_white);
                Cube("Final_DoubleJump_Gap",new Vector3(4,2.5f,72),new Vector3(8,1,10),_white);
                CheckpointZone(session,new Vector3(4,3f,69)); goal=new Vector3(4,3f,75);
                Cube("Camera_Test_Wall",new Vector3(-4.8f,2,3),new Vector3(0.4f,4,10),_white);
            }
            else
            {
                Cube("Start_Runway",new Vector3(0,-0.5f,-4),new Vector3(10,1,18),_white);
                Cube("Rise_1",new Vector3(0,1f,12),new Vector3(6,1,8),_white);
                Cube("Rise_2",new Vector3(4,2.5f,24),new Vector3(6,1,8),_white);
                CheckpointZone(session,new Vector3(4,3f,23));
                Cube("Corner_Landing",new Vector3(14,4f,30),new Vector3(7,1,7),_white);
                Cube("Strafe_Obstruction",new Vector3(8,5f,27),new Vector3(2,4,3),_white);
                Cube("Rise_4",new Vector3(25,5.5f,30),new Vector3(7,1,7),_white);
                CheckpointZone(session,new Vector3(25,6f,30),90);
                Cube("Corner_Upper_Runway",new Vector3(29,7f,43),new Vector3(7,1,12),_white);
                Cube("Final_Summit",new Vector3(29,8.5f,58),new Vector3(9,1,10),_white);
                CheckpointZone(session,new Vector3(29,9f,55)); goal=new Vector3(29,9f,61);
            }
            var kill=Trigger("KillPlane",new Vector3(10,-12,30),new Vector3(180,3,180)); Ref(kill.AddComponent<KillPlane>(),"_session",session);
            var finish=Trigger("GoalZone",goal+Vector3.up,new Vector3(5,3,2)); var goalZone=finish.AddComponent<GoalZone>(); Ref(goalZone,"_session",session); String(goalZone,"_nextScene",vertical?"MainMenu":"Level_02");
            Cube("GoalMarker",goal+Vector3.up*1.5f+Vector3.right*3,new Vector3(0.3f,3,0.3f),_gold);
            Cube("GoalMarker",goal+Vector3.up*1.5f-Vector3.right*3,new Vector3(0.3f,3,0.3f),_gold);
            var canvas=Canvas(); var speed=Text("SpeedReadout",canvas,"Horizontal speed: 0.0 m/s",new Vector2(0,490),new Vector2(1500,60),30);
            var readout=canvas.gameObject.AddComponent<PlayerSpeedReadout>(); Ref(readout,"_player",motor); Ref(readout,"_combat",combat); Ref(readout,"_label",speed);
            Text("Controls",canvas,scene+"   |   WASD / Mouse / Space / LMB   |   F5 save   |   Tab menu   |   Esc unlock",new Vector2(0,-490),new Vector2(1800,60),25);
            camera.transform.SetPositionAndRotation(spawn.position+new Vector3(0,3,-5),Quaternion.Euler(15,0,0));
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene(),"Assets/Scenes/"+scene+".unity");
        }
    }
}
