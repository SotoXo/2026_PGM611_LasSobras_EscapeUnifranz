using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using EscapeUNIFRANZ.EditorTools;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace EscapeUNIFRANZ.Tests.EditMode
{
    // Local, narrowly scoped editor connection. No desktop input or arbitrary command execution.
    [InitializeOnLoad]
    public static class UpperFloorUsbBombValidationBridge
    {
        [Serializable] private sealed class Request { public string id; }
        [Serializable] private sealed class Failure { public string test, message, stack; }
        [Serializable] private sealed class Status
        {
            public string id, phase, message;
            public int passed, failed, skipped;
            public Failure[] failures;
        }
        private static readonly string Reports = Path.Combine(Path.GetDirectoryName(Application.dataPath), "reports");
        private static readonly string RequestPath = Path.Combine(Reports, "upper-floor-usb-bomb.request.json");
        private static readonly string ResultPath = Path.Combine(Reports, "upper-floor-usb-bomb.result.json");
        private static readonly TestRunnerApi Api;
        private static string currentId;
        private static bool running;
        private static double nextCheck;

        static UpperFloorUsbBombValidationBridge()
        {
            Api = ScriptableObject.CreateInstance<TestRunnerApi>();
            Api.RegisterCallbacks(new Callbacks());
            EditorApplication.update += Tick;
        }
        private static void Write(Status status)
        {
            Directory.CreateDirectory(Reports);
            File.WriteAllText(ResultPath, JsonUtility.ToJson(status, true));
        }
        private static void Tick()
        {
            if (running || EditorApplication.timeSinceStartup < nextCheck) return;
            nextCheck = EditorApplication.timeSinceStartup + .5;
            if (!File.Exists(RequestPath) || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            AssetDatabase.Refresh();
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            var request = JsonUtility.FromJson<Request>(File.ReadAllText(RequestPath));
            if (request == null || string.IsNullOrEmpty(request.id)) return;
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            { Write(new Status { id = request.id, phase = "waiting", message = "Unity is in Play mode. Waiting without changing it." }); return; }
            for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
            {
                var scene = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);
                if (scene.isDirty)
                { Write(new Status { id = request.id, phase = "waiting", message = "An open scene has unsaved edits. Waiting without discarding them." }); return; }
            }
            currentId = request.id; running = true;
            File.Delete(RequestPath);
            try
            {
                Write(new Status { id = currentId, phase = "configuring", message = "Configuring USB servers and five-second bomb through Unity APIs." });
                UpperFloorUsbBombSetup.Build();
                Write(new Status { id = currentId, phase = "testing", message = "Running EditMode tests in the connected editor." });
                Api.Execute(new ExecutionSettings(new Filter
                {
                    testMode = TestMode.EditMode,
                    groupNames = new[] { "^EscapeUNIFRANZ.Tests.EditMode.(WorkshopUsbBombTests|MetalFactoryTests|BombInteractionDamageTests|BombArtTests|BombMineSeparationTests)" }
                }));
            }
            catch (Exception error)
            {
                running = false;
                Write(new Status { id = currentId, phase = "error", message = error.ToString() });
            }
        }
        private sealed class Callbacks : ICallbacks
        {
            public void RunStarted(ITestAdaptor testsToRun) { }
            public void TestStarted(ITestAdaptor test) { }
            public void TestFinished(ITestResultAdaptor result) { }
            public void RunFinished(ITestResultAdaptor result)
            {
                if (!running) return;
                var failures = new List<Failure>();
                Collect(result, failures);
                TestRunnerApi.SaveResultToFile(result, Path.Combine(Reports, "upper-floor-usb-bomb-tests.xml"));
                Write(new Status
                {
                    id = currentId, phase = result.FailCount == 0 ? "passed" : "failed",
                    message = result.ResultState, passed = result.PassCount, failed = result.FailCount,
                    skipped = result.SkipCount, failures = failures.ToArray()
                });
                running = false;
            }
            private static void Collect(ITestResultAdaptor result, List<Failure> failures)
            {
                if (result.HasChildren) foreach (var child in result.Children) Collect(child, failures);
                else if (result.ResultState.StartsWith("Failed", StringComparison.Ordinal))
                    failures.Add(new Failure { test = result.FullName, message = result.Message, stack = result.StackTrace });
            }
        }
    }
}
