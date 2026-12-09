$ErrorActionPreference = 'Continue'
$report = "# Build status`n`n- compile: $env:BUILD_OUTCOME`n- installer: $env:SETUP_OUTCOME`n- smoke test: $env:SMOKE_OUTCOME`n- run: $env:GITHUB_SERVER_URL/$env:GITHUB_REPOSITORY/actions/runs/$env:GITHUB_RUN_ID`n"
foreach ($f in 'build.log', 'setup.log', 'smoke.log') {
  if (Test-Path $f) {
    $tail = (Get-Content $f -Tail 100) -join "`n"
    $report += "`n## $f (last 100 lines)`n`n~~~text`n$tail`n~~~`n"
  }
}
$tmp = Join-Path $env:RUNNER_TEMP 'status'
New-Item -ItemType Directory -Force -Path $tmp | Out-Null
Set-Content -Path (Join-Path $tmp 'STATUS.md') -Value $report -Encoding utf8

git config user.name 'gamevis-ci'
git config user.email 'ci@users.noreply.github.com'
git checkout --orphan build-status
git rm -rf . | Out-Null
Copy-Item (Join-Path $tmp 'STATUS.md') .
git add STATUS.md
git commit -m "build status: compile=$env:BUILD_OUTCOME installer=$env:SETUP_OUTCOME smoke=$env:SMOKE_OUTCOME"
git push -f origin build-status
