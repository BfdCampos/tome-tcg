param(
 [string]$Editor='C:\Program Files\Unity\Hub\Editor\6000.5.10f1\Editor\Unity.exe',
 [ValidateScript({$_ -cmatch '\A(?:Game|Play[0-9]*)\z'})]
 [string]$OutputName='Game'
)
$ErrorActionPreference='Stop'
$stage=Join-Path $env:LOCALAPPDATA 'TomeTCG'
New-Item -ItemType Directory -Force -Path $stage | Out-Null
foreach($folder in 'Assets','Packages','ProjectSettings'){
 Copy-Item "$PSScriptRoot\$folder" $stage -Recurse -Force
}
$res=New-Item -ItemType Directory -Force "$stage\Assets\Resources"
$public="$PSScriptRoot\..\apps\tome-web\public"
Copy-Item "$public\cards" $res.FullName -Recurse -Force

$process=Start-Process -WindowStyle Hidden -FilePath $Editor -ArgumentList "-batchmode -nographics -quit -projectPath `"$stage`" -executeMethod ExportGame.Build -tomeOutput $OutputName -logFile `"$stage\build.log`"" -Wait -PassThru
if($process.ExitCode -ne 0){Get-Content "$stage\build.log" -Tail 24; throw 'Unity build failed'}
if(Select-String -Path "$stage\build.log" -Pattern 'Shader error in' -Quiet){throw "Shader compilation failed. See $stage\build.log"}
$player=Join-Path $stage "$OutputName\Tome.exe"
if(-not (Test-Path -LiteralPath $player -PathType Leaf)){throw "Missing Unity player at $player"}
Write-Output $player
