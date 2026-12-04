using System;
using System.IO;
using GameSystem.CardSystem.Card.So;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DeckCycleSandbox.Editor
{
    [InitializeOnLoad]
    public static class DeckCycleBuilder
    {
        public const string Root = "Assets/DeckCycleSandbox";
        public const string ScenePath = Root + "/Scenes/DeckCycleSandbox.unity";
        private const string Pending = "DeckCycleSandbox.Pending";
        private static int _frames;
        private static int _captureFrame;
        private static bool _checked;
        private static bool _failed;
        private static double _started;
        private static string _report;
        static DeckCycleBuilder()
        {
            EditorApplication.update += Tick;
        }

        [MenuItem("Tools/Deck Cycle Sandbox/Create or rebuild scene")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode before rebuilding.");
            foreach (var path in new[] { Root + "/Scenes", Root + "/Samples", Root + "/Results" }) Directory.CreateDirectory(path);
            AssetDatabase.Refresh();
            var previous = SceneManager.GetActiveScene();
            if (!Application.isBatchMode && string.IsNullOrEmpty(previous.path))
                throw new InvalidOperationException("Save the current untitled scene before building the sandbox.");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,
                Application.isBatchMode ? NewSceneMode.Single : NewSceneMode.Additive);
            var go = new GameObject("DeckCycleSandbox"); SceneManager.MoveGameObjectToScene(go, scene);
            var screen = go.AddComponent<DeckCycleScreen>();
            for (int i = 0; i < 3; i++)
            {
                string path = Root + "/Samples/SandboxCard" + (i + 1) + ".asset";
                var card = AssetDatabase.LoadAssetAtPath<CardSo>(path);
                if (card == null)
                {
                    card = ScriptableObject.CreateInstance<CardSo>();
                    var serialized = new SerializedObject(card);
                    serialized.FindProperty("cardId").stringValue = "sandbox_" + (i + 1).ToString("000");
                    serialized.FindProperty("cardName").stringValue = new[] { "Strike", "Guard", "Spark" }[i];
                    serialized.FindProperty("cost").intValue = i + 1;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                    AssetDatabase.CreateAsset(card, path);
                }
                screen.Templates.Add(card);
            }
            var camera = new GameObject("SandboxCamera", typeof(Camera)); SceneManager.MoveGameObjectToScene(camera, scene);
            camera.GetComponent<Camera>().clearFlags = CameraClearFlags.SolidColor;
            camera.GetComponent<Camera>().backgroundColor = new Color(.035f,.055f,.09f);
            EditorSceneManager.SaveScene(scene, ScenePath);
            if (!Application.isBatchMode)
            {
                EditorSceneManager.CloseScene(scene, true);
                if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("Deck Cycle Sandbox scene saved: " + ScenePath);
        }

        [MenuItem("Tools/Deck Cycle Sandbox/Run Play Mode verification")]
        public static void RunVerification()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode before verification.");
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null) Build();
            EditorSceneManager.OpenScene(ScenePath);
            SessionState.SetBool(Pending, true);
            SessionState.SetFloat("DeckCycleSandbox.StartTime", (float)EditorApplication.timeSinceStartup);
            EditorApplication.isPlaying = true;
        }

        public static void RunBatch()
        {
            Build();
            RunVerification();
        }

        private static void Tick()
        {
            if (!SessionState.GetBool(Pending, false)) return;
            if (_started == 0) _started = EditorApplication.timeSinceStartup;
            if (EditorApplication.timeSinceStartup - _started > 120) { Finish("FAIL: Play Mode timeout.", true); return; }
            if (!EditorApplication.isPlaying) return;
            var screen = UnityEngine.Object.FindFirstObjectByType<DeckCycleScreen>();
            if (screen == null) return;
            if (!_checked)
            {
                _frames++;
                if (Time.frameCount < 4 || _frames < 4) return;
                _checked = true;
                try
                {
                    _report = "Deck Cycle Sandbox - Unity Play Mode\nUTC: " + DateTime.UtcNow.ToString("O") + "\n";
                    _report += DeckCycleChecks.Run(screen.Templates[0]) + "\n";
                    _report += screen.RunUiSmoke() + "\n";
                    Canvas.ForceUpdateCanvases();
                    var canvas = screen.GetComponentInChildren<Canvas>();
                    var button = screen.GetComponentInChildren<UnityEngine.UI.Button>();
                    var events = UnityEngine.EventSystems.EventSystem.current;
                    if (canvas == null || button == null || canvas.GetComponent<UnityEngine.UI.GraphicRaycaster>() == null || events == null || events.currentInputModule == null)
                        throw new Exception("Missing UI input/render components.");
                    var hits = new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
                    events.RaycastAll(new UnityEngine.EventSystems.PointerEventData(events) {
                        position = RectTransformUtility.WorldToScreenPoint(null, button.GetComponent<RectTransform>().TransformPoint(button.GetComponent<RectTransform>().rect.center))
                    }, hits);
                    if (!hits.Exists(hit => hit.gameObject == button.gameObject)) throw new Exception("Button cannot receive a pointer raycast.");
                    _report += "PASS: Canvas, GraphicRaycaster, " + events.currentInputModule.GetType().Name + "; pointer raycast reaches a button; Time.frameCount=" + Time.frameCount + "\n";
                    if (UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline == null) CapturePreview(screen);
                    else ScreenCapture.CaptureScreenshot(Path.GetFullPath(Root + "/Results/PlayMode.png"));
                    _captureFrame = Time.frameCount;
                }
                catch (Exception error) { Finish((_report ?? "") + "FAIL: " + error, true); }
            }
            else if (Time.frameCount > _captureFrame + 8)
            {
                bool screenshot = File.Exists(Root + "/Results/PlayMode.png");
                Finish(_report + "Screenshot: " + (screenshot ? "saved" : "not produced by this graphics environment") + "\n", false);
            }
        }

        private static void CapturePreview(DeckCycleScreen screen)
        {
            var canvas = screen.GetComponentInChildren<Canvas>();
            var camera = UnityEngine.Object.FindFirstObjectByType<Camera>();
            var target = new RenderTexture(1600, 900, 24);
            var image = new Texture2D(1600, 900, TextureFormat.RGB24, false);
            var oldMode = canvas.renderMode; var oldCamera = canvas.worldCamera;
            var oldTarget = camera.targetTexture; var oldActive = RenderTexture.active;
            try
            {
                camera.targetTexture = target; canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera; canvas.planeDistance = 1;
                Canvas.ForceUpdateCanvases(); camera.Render(); RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); image.Apply();
                File.WriteAllBytes(Root + "/Results/PlayMode.png", image.EncodeToPNG());
                _report += "Preview: real uGUI rendered to 1600x900 RenderTexture (batch-mode visual check).\n";
            }
            finally
            {
                canvas.renderMode = oldMode; canvas.worldCamera = oldCamera; camera.targetTexture = oldTarget; RenderTexture.active = oldActive;
                target.Release(); UnityEngine.Object.Destroy(target); UnityEngine.Object.Destroy(image);
            }
        }

        private static void Finish(string report, bool failed)
        {
            SessionState.SetBool(Pending, false);
            _failed = failed;
            Directory.CreateDirectory(Root + "/Results");
            File.WriteAllText(Root + "/Results/PlayModeReport.txt", report);
            Debug.Log(report);
            EditorApplication.isPlaying = false;
            _checked = false; _frames = 0; _started = 0;
            if (Application.isBatchMode) EditorApplication.delayCall += () => EditorApplication.Exit(_failed ? 1 : 0);
        }
    }
}
