using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace PlayerWeapons.Tests.PlayMode
{
    public sealed class PlayerWeaponBuildTests
    {
        private byte[] _save;
        private string _path;
        private float _scale;
        private static Type Game(string n)=>Type.GetType("ActionPlatformer."+n+", Assembly-CSharp",true);
        private static object Get(object o,string n)=>o.GetType().GetProperty(n).GetValue(o);
        private static object Call(object o,string n,params object[] args)=>o.GetType().GetMethod(n).Invoke(o,args);
        [SetUp]
        public void Backup()
        {
            _path=(string)Game("SaveSystem").GetProperty("FilePath").GetValue(null);
            _save=File.Exists(_path)?File.ReadAllBytes(_path):null;_scale=Time.timeScale;
        }
        [TearDown]
        public void Restore()
        {
            Time.timeScale=_scale;
            if(_save!=null) File.WriteAllBytes(_path,_save);else if(File.Exists(_path)) File.Delete(_path);
        }
        [UnityTest]
        public IEnumerator AllPrimaryWeaponsAttackInAirAndKeepTheirMomentumSnapshot()
        {
            SceneManager.LoadScene("Level_01");yield return null;yield return null;
            var player=SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(x=>x.GetComponentsInChildren<MonoBehaviour>()).Single(x=>x.GetType().Name=="PlayerController");
            var build=player.GetComponent(Game("PlayerWeaponBuild"));var combat=player.GetComponent(Game("PlayerCombat"));
            var floor=new GameObject("Isolated aerial test floor",typeof(BoxCollider));floor.transform.position=new Vector3(1000,-.5f,0);floor.GetComponent<BoxCollider>().size=new Vector3(100,1,100);
            try
            {
                for(int i=0;i<4;i++)
                {
                    Call(combat,"CancelAttack");Call(player,"Teleport",new Vector3(1000,6,0),Quaternion.identity);Call(build,"Select",i,0);
                    Call(player,"AddHorizontalImpulse",Vector3.forward*14f);
                    Assert.IsFalse((bool)Get(player,"IsGrounded"));Assert.IsTrue((bool)Call(combat,"TryAttack",false));
                    Assert.AreEqual(1.25f,(float)Get(combat,"AttackDamageMultiplier"),.001f);
                    float snapshot=(float)Get(combat,"AttackDamage");
                    Assert.IsFalse((bool)Call(combat,"TryAttack",true));Call(combat,"SetGuarding",true);Assert.IsFalse((bool)Get(combat,"Guarding"));
                    yield return new WaitForSeconds(.2f);
                    Assert.IsTrue((bool)Get(combat,"IsSwinging"));Assert.AreEqual(1f,player.GetComponentInChildren<Animator>().speed);
                    Assert.AreEqual(snapshot,(float)Get(combat,"AttackDamage"),.001f);
                    float deadline=Time.time+4f;while((bool)Get(combat,"IsSwinging")&&Time.time<deadline)yield return null;
                    Assert.IsFalse((bool)Get(combat,"IsSwinging"));Assert.IsFalse((bool)Get(combat,"IsActive"));
                }
            }
            finally{UnityEngine.Object.Destroy(floor);}
        }
        [UnityTest]
        public IEnumerator LoadoutAndAttacksRemainSafeAcrossRespawn()
        {
            SceneManager.LoadScene("Level_01");yield return null;yield return null;
            var all=SceneManager.GetActiveScene().GetRootGameObjects();
            var player=all.SelectMany(x=>x.GetComponentsInChildren<MonoBehaviour>()).Single(x=>x.GetType().Name=="PlayerController");
            var build=player.GetComponent(Game("PlayerWeaponBuild"));var combat=player.GetComponent(Game("PlayerCombat"));
            var ui=all.SelectMany(x=>x.GetComponentsInChildren<MonoBehaviour>()).Single(x=>x.GetType().Name=="WeaponLoadoutUI");
            Call(player,"Teleport",new Vector3(0,.08f,-10),Quaternion.identity);yield return null;yield return null;
            Assert.IsTrue((bool)Get(player,"IsGrounded"));
            Call(ui,"Open");Assert.IsTrue((bool)Get(ui,"IsOpen"));Assert.AreEqual(0f,Time.timeScale);
            Assert.IsFalse((bool)Call(combat,"TryAttack",false));
            Call(ui,"ChooseWeapon",2);Call(ui,"ChoosePerk",1);Call(ui,"Close");Assert.AreNotEqual(2,Get(build,"Selected"));
            Call(build,"Select",2,1);Assert.IsTrue((bool)Call(combat,"TryAttack",false));
            yield return new WaitForSeconds(.7f);Assert.IsTrue((bool)Get(combat,"IsSwinging"));
            Call(combat,"CancelAttack");Assert.IsFalse((bool)Get(combat,"IsActive"));
            var session=all.SelectMany(x=>x.GetComponentsInChildren<MonoBehaviour>()).Single(x=>x.GetType().Name=="LevelSession");
            Call(session,"Respawn");yield return null;Assert.AreEqual(2,Get(build,"Selected"));
            Assert.IsFalse((bool)Get(combat,"IsSwinging"));
        }
    }
}
