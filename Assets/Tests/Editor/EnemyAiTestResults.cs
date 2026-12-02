using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using System.Text;

namespace EnemyAI.Tests.Editor
{
    [InitializeOnLoad]
    internal static class EnemyAiTestResults
    {
        static EnemyAiTestResults() { TestRunnerApi.RegisterTestCallback(new Listener()); }
        private sealed class Listener : ICallbacks
        {
            private readonly StringBuilder _details = new StringBuilder();
            public void RunStarted(ITestAdaptor testsToRun)
            {
                _details.Clear(); SessionState.SetString("EnemyAI.Tests.State", "Running");
                SessionState.EraseString("EnemyAI.Tests.Result");
            }
            public void TestStarted(ITestAdaptor test) { }
            public void TestFinished(ITestResultAdaptor result)
            {
                if (result.Test.IsSuite) return;
                _details.AppendLine(result.Test.FullName + ": " + result.ResultState);
                if (result.ResultState != "Passed") _details.AppendLine(result.Message + "\n" + result.StackTrace);
            }
            public void RunFinished(ITestResultAdaptor result)
            {
                SessionState.SetString("EnemyAI.Tests.Result", "Passed=" + result.PassCount + " Failed=" + result.FailCount + " Skipped=" + result.SkipCount + "\n" + _details);
                SessionState.SetString("EnemyAI.Tests.State", "Done");
            }
        }
    }
}
