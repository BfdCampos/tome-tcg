param([string]$Editor='C:\Program Files\Unity\Hub\Editor\6000.5.10f1\Editor\Unity.exe')
$ErrorActionPreference='Stop'
$stage=Join-Path $env:LOCALAPPDATA 'TomeTCG-Meadow'
New-Item -ItemType Directory -Force -Path $stage | Out-Null
foreach($folder in 'Assets','Packages','ProjectSettings'){
 Copy-Item "$PSScriptRoot\$folder" $stage -Recurse -Force
}
$res=New-Item -ItemType Directory -Force "$stage\Assets\Resources"
$public="$PSScriptRoot\..\apps\tome-web\public"
Copy-Item "$public\cards" $res.FullName -Recurse -Force
Copy-Item "$public\duel.png","$public\card-back.png" $res.FullName -Force
$process=Start-Process -WindowStyle Hidden -FilePath $Editor -ArgumentList "-batchmode -nographics -quit -projectPath `"$stage`" -executeMethod ExportGame.Build -logFile `"$stage\build.log`"" -Wait -PassThru
if($process.ExitCode -ne 0){Get-Content "$stage\build.log" -Tail 24; throw 'Unity build failed'}
if(Select-String -Path "$stage\build.log" -Pattern 'Shader error in' -Quiet){throw "Shader compilation failed. See $stage\build.log"}
Write-Output "$stage\Game\Tome.exe"
