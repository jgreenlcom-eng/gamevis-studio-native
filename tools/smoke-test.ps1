$ErrorActionPreference = 'Continue'
$log = 'smoke.log'
function L($m) { $m | Tee-Object -FilePath $log -Append }
$fail = $false

$setup = Get-ChildItem dist -Filter 'GameVis-Studio-Setup.exe' | Select-Object -First 1
if (-not $setup) { L 'FAIL: no installer in dist'; exit 1 }
L ("Installer: {0} ({1} MB)" -f $setup.Name, [math]::Round($setup.Length / 1MB, 1))

$p = Start-Process -FilePath $setup.FullName -ArgumentList '/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART' -Wait -PassThru
L ("Installer exit code: {0}" -f $p.ExitCode)
if ($p.ExitCode -ne 0) { $fail = $true }
Start-Sleep -Seconds 5

$exe = Join-Path $env:LOCALAPPDATA 'Programs\GameVis Studio\GameVis Studio.exe'
if (-not (Test-Path $exe)) {
  $found = Get-ChildItem "$env:LOCALAPPDATA\Programs" -Recurse -Filter 'GameVis Studio.exe' -ErrorAction SilentlyContinue | Select-Object -First 1
  if ($found) { $exe = $found.FullName }
}
if (-not (Test-Path $exe)) { L 'FAIL: installed executable not found'; exit 1 }
L ("Installed exe: {0}" -f $exe)

$lnk = Join-Path ([Environment]::GetFolderPath('Desktop')) 'GameVis Studio.lnk'
if (Test-Path $lnk) {
  $sh = (New-Object -ComObject WScript.Shell).CreateShortcut($lnk)
  L ("Desktop shortcut OK -> {0}" -f $sh.TargetPath)
  if ($sh.TargetPath -ne $exe) { L 'FAIL: shortcut target mismatch'; $fail = $true }
} else { L 'FAIL: desktop shortcut missing'; $fail = $true }

$res = Join-Path $env:RUNNER_TEMP 'smoke.json'
Remove-Item $res -ErrorAction SilentlyContinue
$proc = Start-Process -FilePath $exe -ArgumentList '--smoke-test', $res -PassThru
$deadline = (Get-Date).AddSeconds(90)
while (-not (Test-Path $res) -and (Get-Date) -lt $deadline) { Start-Sleep -Seconds 1 }

if (Test-Path $res) {
  $json = Get-Content $res -Raw
  L ("Launch result: {0}" -f $json)
  if (-not ((ConvertFrom-Json $json).ok)) { $fail = $true }
} else {
  L 'FAIL: the application produced no result file (it did not start)'
  $fail = $true
}
Stop-Process -Id $proc.Id -Force -ErrorAction SilentlyContinue

if ($fail) { L 'SMOKE TEST FAILED'; exit 1 }
L 'SMOKE TEST PASSED'
exit 0
