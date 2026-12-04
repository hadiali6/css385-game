using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PlayerWeapons.Tests.Editor
{
    public sealed class PlayerWeaponBuildTests
    {
        private static Type Game(string n) => Type.GetType("ActionPlatformer."+n+", Assembly-CSharp",true);
        private static object Get(object o,string n) => o.GetType().GetProperty(n).GetValue(o);
        private static object Call(object o,string n,params object[] args) => o.GetType().GetMethod(n).Invoke(o,args);
        private static float Stat(object o,string n) => (float)o.GetType().GetField(n).GetValue(o);
        [TestCase(0f,1f)]
        [TestCase(8f,1f)]
        [TestCase(14f,1.25f)]
        [TestCase(20f,1.5f)]
        [TestCase(40f,1.5f)]
        [TestCase(-5f,1f)]
        public void MomentumIsBoundedAndNeverReducesDamage(float speed,float expected)
        {
            var method=Game("PlayerCombat").GetMethod("CalculateMomentumMultiplier");
            Assert.AreEqual(expected,(float)method.Invoke(null,new object[]{speed,8f,20f,.5f}),.0001f);
            Assert.AreEqual(1f,(float)method.Invoke(null,new object[]{speed,20f,8f,.5f}));
        }
        [Test]
        public void FeedbackPrefabsUseWorldSpaceAndDoNotPlayOnAwake()
        {
            foreach(string name in new[]{"MeleeBloodBurst","AirDashWind"})
            {
                var go=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/VFX/"+name+".prefab");Assert.NotNull(go);
                var ps=go.GetComponent<ParticleSystem>();Assert.AreEqual(ParticleSystemSimulationSpace.World,ps.main.simulationSpace);
                Assert.IsFalse(ps.main.playOnAwake);Assert.LessOrEqual(ps.main.maxParticles,128);
                StringAssert.Contains("Universal Render Pipeline",ps.GetComponent<ParticleSystemRenderer>().sharedMaterial.shader.name);
            }
        }
        [Test]
        public void ShieldFaceIsUprightOnMasculineCombatIdle()
        {
            var scene=EditorSceneManager.NewPreviewScene();
            try
            {
                var go=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player/Player.prefab"),scene);
                var a=go.GetComponentInChildren<Animator>();a.Play("Locomotion0",0,0);a.Play("Hold0",1,0);a.SetLayerWeight(1,1);a.SetLayerWeight(2,0);a.Update(0);
                var shield=go.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="PlayerShield");
                Assert.Less(Mathf.Abs(Vector3.Dot(shield.forward,Vector3.up)),.1f);
                Assert.Greater(Vector3.Dot(shield.up,Vector3.up),.9f);
                Assert.NotNull(go.GetComponent(Game("PlayerCombatVFX")));
            }
            finally{EditorSceneManager.ClosePreviewScene(scene);}
        }
        [Test]
        public void FourProfilesContainTwelveExclusiveTradeoffs()
        {
            string[] names={"SwordShield","Greatsword","Warhammer","Polearm"};
            foreach(string name in names)
            {
                var w=AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/Data/Weapons/"+name+".asset");
                Assert.NotNull(w); Assert.AreEqual(3,Get(w,"PerkCount"));
                for(int i=0;i<3;i++)
                {
                    var stats=Call(w,"Stats",i); Assert.Greater(Stat(stats,"Damage"),0f);
                    Assert.That(Stat(stats,"Playback"),Is.InRange(.5f,2f));
                    Assert.That(Stat(stats,"ExtraReach"),Is.InRange(0f,.2f));
                    Assert.Less(Stat(stats,"GuardReduction"),1f);
                }
            }
        }
        [Test]
        public void ControllerContainsOnlyRealMasculineClips()
        {
            var controller=AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Models/Player/SkeletonPlayer.controller");
            Assert.Greater(controller.animationClips.Length,5);
            foreach(var clip in controller.animationClips)
            {
                StringAssert.StartsWith("HumanM@",clip.name); Assert.IsTrue(clip.humanMotion);
                Assert.IsFalse(clip.name.Contains("__preview__"));
                Assert.AreEqual(0,AnimationUtility.GetAnimationEvents(clip).Length);
                if(clip.name.Contains("Attack")) Assert.IsFalse(clip.isLooping);
            }
        }
        [Test]
        public void VersionOneMigratesWithoutLosingPoseOrProgress()
        {
            var data=JsonUtility.FromJson("{\"version\":1,\"lastActiveScene\":\"Level_02\",\"completedLevels\":[\"Level_01\"],\"playerPosition\":{\"x\":1,\"y\":2,\"z\":3},\"playerRotation\":{\"w\":1}}",Game("GameData"));
            Game("SaveSystem").GetMethod("NormalizeLoadout").Invoke(null,new[]{data});
            Assert.AreEqual(2,data.GetType().GetField("version").GetValue(data));
            Assert.AreEqual("sword-shield",data.GetType().GetField("weaponId").GetValue(data));
            Assert.AreEqual(new Vector3(1,2,3),data.GetType().GetField("playerPosition").GetValue(data));
            Assert.AreEqual("Level_02",data.GetType().GetField("lastActiveScene").GetValue(data));
            Assert.AreEqual(1,((System.Collections.IList)data.GetType().GetField("completedLevels").GetValue(data)).Count);
        }
        [Test]
        public void UnknownIdsFallBackAndVersionTwoRoundTrips()
        {
            var data=Activator.CreateInstance(Game("GameData"));
            data.GetType().GetField("weaponId").SetValue(data,"invalid");
            data.GetType().GetField("weaponPerkIds").SetValue(data,new[]{"bad"});
            Game("SaveSystem").GetMethod("NormalizeLoadout").Invoke(null,new[]{data});
            Assert.AreEqual("sword-shield",data.GetType().GetField("weaponId").GetValue(data));
            CollectionAssert.AreEqual(new[]{"duelist","sweeper","crusher","reach"},(string[])data.GetType().GetField("weaponPerkIds").GetValue(data));
            data.GetType().GetField("weaponId").SetValue(data,"warhammer");
            var clone=JsonUtility.FromJson(JsonUtility.ToJson(data),Game("GameData"));
            Assert.AreEqual("warhammer",clone.GetType().GetField("weaponId").GetValue(clone));
        }
        [Test]
        public void RepeatedEquipDoesNotStackAndRestoresRememberedPerks()
        {
            var scene=EditorSceneManager.NewPreviewScene();
            try
            {
                var go=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player/Player.prefab"),scene);
                var build=go.GetComponent(Game("PlayerWeaponBuild"));
                Call(build,"Select",1,1);float damage=Stat(Get(build,"Stats"),"Damage");
                for(int i=0;i<20;i++) Call(build,"Select",1,1);
                Assert.AreEqual(damage,Stat(Get(build,"Stats"),"Damage"));
                Call(build,"Select",3,2);Call(build,"Restore","greatsword",new[]{"bulwark","executioner","disruptor","impact"});
                Assert.AreEqual(1,Get(build,"Selected"));Assert.AreEqual(1,Call(build,"SelectedPerk",1));Assert.AreEqual(2,Call(build,"SelectedPerk",3));
            }
            finally{EditorSceneManager.ClosePreviewScene(scene);}
        }
        [TestCase("Level_01",4)]
        [TestCase("Level_02",5)]
        public void BothLevelsRetainPlayerAndHaveRepeatableLoadoutZones(string level,int count)
        {
            var scene=EditorSceneManager.OpenPreviewScene("Assets/Scenes/"+level+".unity");
            try
            {
                var all=scene.GetRootGameObjects().SelectMany(x=>x.GetComponentsInChildren<MonoBehaviour>(true)).ToArray();
                var player=all.Single(x=>x.GetType().Name=="PlayerController");
                Assert.IsNull(player.GetComponent(Game("SkeletonAnimatorBridge")));
                Assert.NotNull(player.GetComponent(Game("PlayerAnimatorBridge")));
                Assert.AreEqual(count,all.Count(x=>x.GetType().Name=="WeaponLoadoutZone"));
                var ui=all.Single(x=>x.GetType().Name=="WeaponLoadoutUI");
                var serialized=new SerializedObject(ui);Assert.NotNull(serialized.FindProperty("_build").objectReferenceValue);
                Assert.AreEqual(count,serialized.FindProperty("_zones").arraySize);
                foreach(var zone in all.Where(x=>x.GetType().Name=="WeaponLoadoutZone"))
                {var box=zone.GetComponent<BoxCollider>();Assert.IsTrue(box.isTrigger);Assert.Greater(box.size.x,1f);Assert.Greater(box.size.y,1f);}
                Assert.AreEqual(1,scene.GetRootGameObjects().SelectMany(x=>x.GetComponentsInChildren<UnityEngine.EventSystems.EventSystem>()).Count());
            }
            finally{EditorSceneManager.ClosePreviewScene(scene);}
        }
    }
}
