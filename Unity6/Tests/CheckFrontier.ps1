# Keep both the editor and the player off the interactive desktop, including their splash screens.
param(
    [switch]$Build,
    [switch]$MotionPreview,
    [string]$Editor = 'C:/Program Files/Unity/Hub/Editor/6000.4.4f1/Editor/Unity.exe'
)
$ErrorActionPreference = 'Stop'
$project = Split-Path -Parent $PSScriptRoot
$logs = (New-Item -ItemType Directory -Force "$project/Logs").FullName
$player = "$project/Builds/Frontier/Dry Creek.exe"
$quiet = "$PSScriptRoot/Quiet.ps1"
if ($Build) {
    & $quiet -Exe $Editor -Seconds 600 -Arguments "-batchmode -nographics -quit -projectPath `"$project`" -executeMethod DryCreekBuild.Windows -logFile `"$logs/frontier-build.log`""
    if ($LASTEXITCODE) { throw "Build failed. See $logs/frontier-build.log" }
}
$log = "$logs/frontier-check.log"
$preview = if ($MotionPreview) { '-motionPreview' } else { '' }
& $quiet -Exe $player -Seconds 240 -Arguments "-homeCheck $preview -screen-fullscreen 0 -screen-width 1440 -screen-height 810 -logFile `"$log`""
if ($LASTEXITCODE -or !(Select-String -LiteralPath $log -SimpleMatch 'Home route PASSED' -Quiet)) {
    throw "Gameplay check failed. See $log"
}
Write-Output "Home route PASSED. See $log"
