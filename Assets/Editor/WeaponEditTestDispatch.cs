using System.Collections.Generic;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

internal sealed class WeaponEditTestDispatch : ICallbacks
{
    private readonly List<string> _failures = new List<string>();
    private static TestRunnerApi _api;
    public static void Run()
    {
        SessionState.SetString("Weapons.EditResults", "RUNNING");
        _api=ScriptableObject.CreateInstance<TestRunnerApi>();
        _api.RegisterCallbacks(new WeaponEditTestDispatch());
        _api.Execute(new ExecutionSettings(new Filter { testMode=TestMode.EditMode, assemblyNames=new[]{"PlayerWeapons.EditorTests","EnemyAI.EditorTests"} }));
    }
    public void RunStarted(ITestAdaptor test) { }
    public void TestStarted(ITestAdaptor test) { }
    public void TestFinished(ITestResultAdaptor result)
    {
        if(result.TestStatus==TestStatus.Failed) _failures.Add(result.Test.FullName+": "+result.Message);
    }
    public void RunFinished(ITestResultAdaptor result)
    {
        string summary="Passed="+result.PassCount+", Failed="+result.FailCount+", Skipped="+result.SkipCount+"\n"+string.Join("\n",_failures);
        SessionState.SetString("Weapons.EditResults",summary);Debug.Log("WEAPON_EDIT_TEST_RESULTS "+summary);
    }
}
