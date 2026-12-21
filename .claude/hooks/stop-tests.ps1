# Stop 훅: Core·Data·Tests가 바뀌었으면 재컴파일하고 EditMode 테스트를 돌린다.
# exit 0 = 통과(멈춰도 됨), exit 2 + stderr = Claude에게 실패를 돌려주고 멈추지 못하게 함.
# 판정 규칙은 CLAUDE.md 「테스트 실행」 절을 따른다.

$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8

$root = if ($env:CLAUDE_PROJECT_DIR) { $env:CLAUDE_PROJECT_DIR } else { (Get-Location).Path }
Set-Location $root

function Pass([string]$message) {
    # exit 0에서 stdout의 systemMessage는 사용자 화면에만 보인다
    if ($message) { @{ systemMessage = "Stop 훅: $message" } | ConvertTo-Json -Compress | Write-Output }
    exit 0
}

function Block([string]$message) {
    [Console]::Error.WriteLine($message)
    exit 2
}

# unity CLI를 부르고 JSON을 객체로 돌려준다. 연결 실패 등은 $null
function Invoke-UnityJson([string[]]$cliArgs) {
    try {
        $raw = & unity @cliArgs 2>$null | Out-String
        if (-not $raw.Trim()) { return $null }
        return $raw | ConvertFrom-Json
    } catch { return $null }
}

# ① 훅이 막은 뒤 다시 멈추는 중이면 통과 (무한 반복 방지)
$hookInput = $null
try { $hookInput = [Console]::In.ReadToEnd() | ConvertFrom-Json } catch { }
if ($hookInput -and $hookInput.stop_hook_active) { Pass $null }

# ② Core·Data·Tests 변경이 없으면 통과
$changed = git status --porcelain -- Assets/02_Scripts/Core Assets/02_Scripts/Data Assets/02_Scripts/Tests
if (-not $changed) { Pass $null }

# ②-1 Orca 워커가 작업 중이면 통과 (에디터 하나를 같이 쓰면 테스트 job이 멈춤)
$orca = if ($env:ORCA_CLI_COMMAND) { $env:ORCA_CLI_COMMAND } else { "$env:LOCALAPPDATA\Programs\orca\resources\bin\orca.exe" }
if (Test-Path $orca) {
    try {
        $tasks = (& $orca orchestration task-list --json 2>$null | Out-String | ConvertFrom-Json).result.tasks
        $done = @('completed', 'failed', 'cancelled', 'canceled', 'abandoned')
        $active = @($tasks | Where-Object { $_.dispatchId -and $_.status -notin $done })
        if ($active.Count -gt 0) { Pass ("Orca 워커 작업 중이라 테스트를 건너뜀: {0}" -f (($active | ForEach-Object { $_.title }) -join ', ')) }
    } catch { }
}

# ③ 에디터가 연결되지 않으면 알리고 통과
$status = Invoke-UnityJson @('status', '--json')
$editor = $null
if ($status) { $editor = $status.data.instances | Where-Object { $_.state -eq 'ready' } | Select-Object -First 1 }
if (-not $editor) { Pass 'Unity 에디터가 ready가 아니라 테스트를 확인하지 못했습니다' }

# ④ 재컴파일하고 끝날 때까지 기다린다 (도메인 리로드 중 연결 실패는 다시 시도)
$null = Invoke-UnityJson @('command', 'script', 'recompile', '--result-only')
$compile = $null
for ($i = 0; $i -lt 60; $i++) {
    Start-Sleep -Seconds 2
    $compile = Invoke-UnityJson @('command', 'script', 'recompile_status', '--result-only')
    if ($compile -and $compile.status -in @('completed', 'up_to_date', 'idle')) { break }
    $compile = $null
}
if (-not $compile) { Pass '재컴파일이 120초 안에 끝나지 않아 테스트를 확인하지 못했습니다' }
if ($compile.failed -or $compile.compilationFailed) {
    $errors = ($compile.errors | ForEach-Object { if ($_ -is [string]) { $_ } else { $_ | ConvertTo-Json -Compress } }) -join "`n"
    Block "컴파일 오류가 있습니다. 고친 뒤 다시 멈추세요.`n$errors"
}

# ⑤ EditMode 테스트를 detach로 시작하고 결과를 기다린다
$run = Invoke-UnityJson @('command', 'test', 'run', '--detach', '--json')
$jobId = if ($run) { $run.data.jobId }
if (-not $jobId) { Pass '테스트 실행을 시작하지 못했습니다' }

$job = $null
for ($i = 0; $i -lt 120; $i++) {
    Start-Sleep -Seconds 2
    $job = Invoke-UnityJson @('job', 'status', $jobId, '--json')
    if ($job -and $job.data.state -in @('completed', 'failed', 'cancelled')) { break }
    $job = $null
}
if (-not $job) { Pass "테스트가 240초 안에 끝나지 않았습니다 (job $jobId)" }

# ⑥ 판정
$data = $job.data
if ($data.state -eq 'completed') { Pass $null }
if ("$($data.error) $($data.errorDetails)" -match 'No EditMode tests found') { Pass $null }

$failed = @($data.result | Where-Object { $_.status -eq 'Failed' })
if ($failed.Count -eq 0) { Block "테스트 job이 $($data.state)로 끝났습니다: $($data.error) $($data.errorDetails)" }
# 실패가 모두 stub의 NotImplementedException이면 TDD RED 단계라 통과
$notStub = @($failed | Where-Object { "$($_.message)" -notmatch 'NotImplementedException' })
if ($notStub.Count -eq 0) { Pass ("RED 상태: {0}개 테스트가 미구현(NotImplementedException)으로 실패 중" -f $failed.Count) }

$lines = $failed | ForEach-Object { "- $($_.fullName): $($_.message)" }
Block ("EditMode 테스트 {0}개 중 {1}개 실패. 고친 뒤 다시 멈추세요.`n{2}" -f @($data.result).Count, $failed.Count, ($lines -join "`n"))
