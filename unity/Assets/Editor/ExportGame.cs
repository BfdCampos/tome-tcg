using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
public static class ExportGame {
 public static void Build(){
  PlayerSettings.companyName="Tome";
  PlayerSettings.productName="Tome";
  PlayerSettings.defaultInterfaceOrientation=UIOrientation.Portrait;
  PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
  PlayerSettings.defaultScreenWidth=432;
  PlayerSettings.defaultScreenHeight=864;
  PlayerSettings.resizableWindow=true;
  var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
  new GameObject("Camera",typeof(Camera));
  EditorSceneManager.SaveScene(scene,"Assets/Duel.unity");
  var report=BuildPipeline.BuildPlayer(new[]{"Assets/Duel.unity"},"Game/Tome.exe",BuildTarget.StandaloneWindows64,BuildOptions.None);
  if(report.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded) throw new System.Exception("Build failed");
 }
}
