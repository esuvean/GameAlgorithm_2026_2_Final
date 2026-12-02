using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Kkeutbal.EditorTools
{
    /// <summary>
    /// 메뉴 한 번으로 씬 만들기·빌드하기. (교수님 강의의 SceneBuilder 방식)
    ///   상단 메뉴 [끗발] → 1. 게임 씬 만들기 / 2. 윈도우 빌드
    /// </summary>
    public static class KkeutbalSceneBuilder
    {
        private const string SceneFolder = "Assets/Kkeutbal/Scenes";
        private const string ScenePath = SceneFolder + "/Kkeutbal.unity";
        private const string ArtFolder = "Assets/Kkeutbal/Resources/Art";

        [MenuItem("끗발/1. 게임 씬 만들기", priority = 1)]
        public static void BuildScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            ReimportArt();

            if (!Directory.Exists(SceneFolder)) Directory.CreateDirectory(SceneFolder);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.06f, 0.06f, 0.1f);
            camGo.transform.position = new Vector3(0, 0, -10);
            camGo.AddComponent<AudioListener>();

            new GameObject("KkeutbalGame").AddComponent<KkeutbalGame>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

            PlayerSettings.productName = "끗발";
            PlayerSettings.companyName = "2024137020 이수빈";
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;

            Debug.Log("[끗발] 씬을 만들었습니다: " + ScenePath + "  ▶ Play 버튼을 누르면 게임이 시작됩니다.");
        }

        [MenuItem("끗발/2. 윈도우 빌드 (Builds 폴더)", priority = 2)]
        public static void BuildWindows()
        {
            if (!File.Exists(ScenePath)) BuildScene();

            string output = Path.GetFullPath(Path.Combine(Application.dataPath, "../Builds/Kkeutbal/Kkeutbal.exe"));
            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = output,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            var report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded)
            {
                Debug.Log("[끗발] 빌드 성공: " + output);
                EditorUtility.RevealInFinder(output);
            }
            else
            {
                Debug.LogError("[끗발] 빌드 실패: " + report.summary.result);
            }
        }

        [MenuItem("끗발/3. 웹 빌드 (폰·링크 공유용)", priority = 3)]
        public static void BuildWeb()
        {
            if (!File.Exists(ScenePath)) BuildScene();

            // itch.io 같은 어떤 웹사이트에 올려도 열리도록 압축 해제 기능을 같이 넣습니다.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            // 폰 화면에 꽉 차는 끗발 전용 웹 페이지 (Assets/WebGLTemplates/Kkeutbal)
            PlayerSettings.WebGL.template = "PROJECT:Kkeutbal";
            PlayerSettings.productName = "끗발";

            string output = Path.GetFullPath(Path.Combine(Application.dataPath, "../Builds/KkeutbalWeb"));
            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = output,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };

            var report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded)
            {
                Debug.Log("[끗발] 웹 빌드 성공: " + output + "  → 이 폴더 안의 파일들을 zip으로 묶어서 itch.io에 올리세요.");
                EditorUtility.RevealInFinder(Path.Combine(output, "index.html"));
            }
            else
            {
                Debug.LogError("[끗발] 웹 빌드 실패: " + report.summary.result + "  (Unity Hub에서 Web Build Support 모듈이 설치됐는지 확인하세요)");
            }
        }

        [MenuItem("끗발/0. 그림 설정 다시 적용", priority = 0)]
        public static void ReimportArt()
        {
            if (AssetDatabase.IsValidFolder(ArtFolder))
                AssetDatabase.ImportAsset(ArtFolder, ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
        }
    }
}
