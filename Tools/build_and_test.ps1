# Builds the Unity version of NEON BREACH hidden, then runs the hidden self-test and prints its results.
# Usage: powershell -NoProfile -File C:\Projects\NeonBreach\Tools\build_and_test.ps1 [-SkipBuild] [-Tag name] [-Speed 3]
# Output: C:\Projects\NeonBreach\TestRuns\<Tag>\ (build.log, player.log, autotest_log.txt, screenshots)
# Nothing opens on screen: Unity and the game both run with -batchmode in hidden windows.
param([switch]$SkipBuild, [string]$Tag = "run", [string]$Speed = "3")
$root = "C:\Projects\NeonBreach"
$unity = "C:\Program Files\Unity\Hub\Editor\6000.2.6f2\Editor\Unity.exe"
$proj = "$root\Game"
$exe = "$root\Build\NeonBreach.exe"
$out = "$root\TestRuns\$Tag"
if (Test-Path $out) { Get-ChildItem $out -File | ForEach-Object { $_.Delete() } }
New-Item -ItemType Directory -Force $out | Out-Null

if (-not $SkipBuild) {
    $blog = "$out\build.log"
    $buildProj = $proj
    # If the project is open in the Unity editor, build from a mirror copy instead (TestRuns\_mirror, ignored by git).
    $open = Get-CimInstance Win32_Process -Filter "Name='Unity.exe'" | Where-Object { $_.CommandLine -match 'NeonBreach[\\/]Game' -and $_.CommandLine -notmatch '(?i)-batchmode' }
    if ($open) {
        $buildProj = "$root\TestRuns\_mirror\Game"
        "editor has the project open (PID $(@($open)[0].ProcessId)): building from mirror $buildProj"
        foreach ($sub in @('Assets','Packages','ProjectSettings')) { robocopy "$proj\$sub" "$buildProj\$sub" /MIR /NFL /NDL /NJH /NJS /NP | Out-Null }
    }
    $p = Start-Process -FilePath $unity -ArgumentList @('-batchmode','-nographics','-projectPath',"`"$buildProj`"",'-executeMethod','NeonBreach.EditorTools.BuildScript.BuildWindows','-buildOut',"`"$root\Build`"",'-logFile',"`"$blog`"") -PassThru -WindowStyle Hidden
    if (-not $p.WaitForExit(2400000)) { "build timed out, stopping PID $($p.Id)"; Stop-Process -Id $p.Id -Force; exit 1 }
    $res = Select-String -Path $blog -Pattern "BUILD RESULT" | Select-Object -Last 1
    "build: $($res.Line)"
    Select-String -Path $blog -Pattern "error CS\d+" | Select-Object -First 20 | ForEach-Object { $_.Line }
    if (-not $res -or $res.Line -notmatch "Succeeded") { "build failed, see $blog"; exit 1 }
}

$plog = "$out\player.log"
$argList = @('-batchmode','-screen-fullscreen','0','-screen-width','1280','-screen-height','720','-autotest',"`"$out`"",'-testspeed',$Speed,'-logFile',"`"$plog`"")
$t = Start-Process -FilePath $exe -ArgumentList $argList -PassThru -WindowStyle Hidden
if (-not $t.WaitForExit(900000)) { "test timed out, stopping PID $($t.Id)"; Stop-Process -Id $t.Id -Force }
"== test exit code: $($t.ExitCode)"
if (Test-Path "$out\autotest_log.txt") { Get-Content "$out\autotest_log.txt" } else { "no autotest log"; Get-Content $plog -Tail 40 }
"shots: " + ((Get-ChildItem $out -Filter *.png | ForEach-Object { $_.Name }) -join ", ")
exit $t.ExitCode
