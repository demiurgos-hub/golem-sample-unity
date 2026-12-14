# PowerShell 7, Unity CLI and a licensed 6000.3.13f1 Editor. Run with the project closed.
$ErrorActionPreference = 'Stop'
Push-Location (Join-Path $PSScriptRoot '..')
$oldAddress, $oldURL, $oldWork = $env:GOLEM_ADDR, $env:ROOST_URL, $env:GOWORK
$server = $null
function Assert-RoostExit([string] $operation) {
    if ($LASTEXITCODE -ne 0) { throw "$operation exited with $LASTEXITCODE" }
}
try {
    $env:GOWORK = 'off'
    $dir = New-Item -ItemType Directory -Force -Path "$PWD/.work/unity-check"
    go tool golem-bake --check
    Assert-RoostExit 'Generation check'
    go build -o "$dir/server.exe" ./cmd/server
    Assert-RoostExit 'Server build'

    unity run ./unity --log-file "$dir/scribe.log" --no-tail -- -nographics -executeMethod GolemEngine.Unity.Editor.GolemScribeCI.ExportAllAndValidate
    Assert-RoostExit 'Scribe CI'
    # RegistryTests also validates the separately selected content set.
    unity test ./unity --mode EditMode --output "$dir/edit.xml" -- -logFile "$dir/edit.log"
    Assert-RoostExit 'EditMode'

    $probe = [Net.Sockets.TcpListener]::new([Net.IPAddress]::Loopback, 0)
    $probe.Start()
    try { $port = $probe.LocalEndpoint.Port } finally { $probe.Stop() }
    $env:GOLEM_ADDR = "127.0.0.1:$port"
    $env:ROOST_URL = "ws://$env:GOLEM_ADDR/api/ws"
    $server = Start-Process -FilePath "$dir/server.exe" -WindowStyle Hidden -PassThru -RedirectStandardError "$dir/server.log"
    if ($server.WaitForExit(900)) { throw "Server failed to start. See $dir/server.log" }
    unity test ./unity --mode PlayMode --output "$dir/play.xml" -- -logFile "$dir/play.log"
    Assert-RoostExit 'PlayMode'
    foreach ($suite in 'edit', 'play') {
        $result = ([xml](Get-Content -Raw "$dir/$suite.xml")).'test-run'
        if ($result.result -ne 'Passed' -or [int]$result.passed -lt 1) { throw "No passing $suite result" }
        Write-Output "$suite passed $($result.passed) tests"
    }
}
finally {
    if ($server -and !$server.HasExited) { Stop-Process -InputObject $server }
    $env:GOLEM_ADDR, $env:ROOST_URL, $env:GOWORK = $oldAddress, $oldURL, $oldWork
    Pop-Location
}
