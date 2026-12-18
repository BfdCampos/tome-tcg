using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System;
using System.IO;
using System.Text.RegularExpressions;
public static class ExportGame {
 static string OutputPath(){
  var args=Environment.GetCommandLineArgs();
  int index=Array.IndexOf(args,"-tomeOutput");
  string folder=index<0?"Game":index+1<args.Length?args[index+1]:"";
  if(!Regex.IsMatch(folder,@"\A(?:Game|Play[0-9]*)\z"))
   throw new ArgumentException("Use Game, Play or Play followed by digits for -tomeOutput.");
  if(Directory.Exists(folder)&&(File.GetAttributes(folder)&FileAttributes.ReparsePoint)!=0)
   throw new IOException("The build target must not be a linked folder.");
  return folder+"/Tome.exe";
 }
 public static void Build(){
  string output=OutputPath();
  PlayerSettings.companyName="Tome";
  PlayerSettings.productName="Tome";
  PlayerSettings.defaultInterfaceOrientation=UIOrientation.Portrait;
  PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
  PlayerSettings.defaultScreenWidth=393;
  PlayerSettings.defaultScreenHeight=852;
  PlayerSettings.resizableWindow=true;
  var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
  new GameObject("Camera",typeof(Camera));
  EditorSceneManager.SaveScene(scene,"Assets/Duel.unity");
  var report=BuildPipeline.BuildPlayer(new[]{"Assets/Duel.unity"},output,BuildTarget.StandaloneWindows64,BuildOptions.None);
  if(report.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded) throw new System.Exception("Build failed");
 }
}
