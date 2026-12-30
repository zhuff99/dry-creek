# Keep both the editor and the player off the interactive desktop, including their splash screens.
param(
    [switch]$Build,
    [switch]$MotionPreview,
    [switch]$WeatherPreview,
    [ValidatePattern('^[A-Za-z0-9_-]+$')][string]$Folder = 'Frontier',
    [string]$Editor = 'C:/Program Files/Unity/Hub/Editor/6000.4.4f1/Editor/Unity.exe'
)
$ErrorActionPreference = 'Stop'
$project = Split-Path -Parent $PSScriptRoot
$logs = (New-Item -ItemType Directory -Force "$project/Logs").FullName
$player = "$project/Builds/$Folder/Dry Creek.exe"
$quiet = "$PSScriptRoot/Quiet.ps1"
if ($Build) {
    & $quiet -Exe $Editor -Seconds 600 -Arguments "-batchmode -nographics -quit -projectPath `"$project`" -executeMethod DryCreekBuild.Windows -buildFolder Builds/$Folder -logFile `"$logs/frontier-build.log`""
    # A player can still be emitted with a broken shader.
    if ($LASTEXITCODE -or (Select-String -LiteralPath "$logs/frontier-build.log" -Pattern '^Shader error in ' -Quiet)) {
        throw "Build or shader compilation failed. See $logs/frontier-build.log"
    }
}
$log = "$logs/frontier-check.log"
$preview = if ($MotionPreview) { '-motionPreview' } else { '' }
if ($WeatherPreview) { $preview += ' -weatherPreview' }
& $quiet -Exe $player -Seconds 240 -Arguments "-homeCheck $preview -screen-fullscreen 0 -screen-width 1440 -screen-height 810 -logFile `"$log`""
if ($LASTEXITCODE -or !(Select-String -LiteralPath $log -SimpleMatch 'Home route PASSED' -Quiet) -or
    (Select-String -LiteralPath $log -Pattern '^ERROR: Shader DryCreek/' -Quiet)) {
    throw "Gameplay check failed. See $log"
}
Write-Output "Home route PASSED. See $log"
