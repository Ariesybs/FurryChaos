using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace FurryChaos.Tests
{
    public static class FrameworkTestMenu
    {
        private static TestRunnerApi s_Api;

        [MenuItem("GameTools/自动化测试/运行全部框架测试")]
        public static void RunAll() => Run(null);

        [MenuItem("GameTools/自动化测试/运行规则单元测试")]
        public static void RunUnit() => Run("Framework.Unit");

        [MenuItem("GameTools/自动化测试/运行系统契约测试")]
        public static void RunContracts() => Run("Framework.Contracts");

        [MenuItem("GameTools/自动化测试/运行真实联网集成测试")]
        public static void RunNetwork() => Run("Framework.Network");

        private static void Run(string category)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            {
                Debug.LogWarning("请停止播放并等待编译完成，再运行框架测试。");
                return;
            }
            s_Api ??= ScriptableObject.CreateInstance<TestRunnerApi>();
            s_Api.Execute(new ExecutionSettings(new Filter
            {
                testMode = TestMode.EditMode,
                groupNames = new[] { "^FurryChaos\\.Tests\\." },
                categoryNames = category == null ? null : new[] { category }
            }));
        }
    }
}
