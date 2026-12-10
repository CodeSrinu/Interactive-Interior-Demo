param(
    [Parameter(Mandatory=$true)][string]$Method,
    [string]$Tag = "",
    [switch]$NoGraphics
)
$ErrorActionPreference = 'Stop'
$proj = "C:\Agni Dynamics Projects\Interactive Interior Demo"
$unity = "C:\Program Files\Unity\Hub\Editor\6000.3.17f1\Editor\Unity.exe"
$logDir = Join-Path $proj "Tools\logs"
New-Item -ItemType Directory -Force -Path $logDir | Out-Null
$name = if ($Tag) { "$Tag" } else { ($Method -replace '[^A-Za-z0-9_.-]','_') }
$log = Join-Path $logDir "$name.log"

$parts = @('-batchmode','-projectPath',('"' + $proj + '"'),'-executeMethod',$Method,
           '-logFile',('"' + $log + '"'),'-accept-apiupdate','-quit')
if ($NoGraphics) { $parts += '-nographics' }
$argLine = $parts -join ' '

$sw = [Diagnostics.Stopwatch]::StartNew()
$proc = Start-Process -FilePath $unity -ArgumentList $argLine -PassThru -Wait -NoNewWindow
$sw.Stop()
Write-Output ("EXIT=" + $proc.ExitCode + "  in " + [math]::Round($sw.Elapsed.TotalSeconds,1) + "s  log=" + $log)

if (Test-Path $log) {
    $errs = Select-String -Path $log -Pattern 'error CS|Shader error|Exception:|\[DEMO\].*FAIL|NullReference' -ErrorAction SilentlyContinue
    if ($errs) {
        Write-Output "--- ERRORS ---"
        $errs | Select-Object -First 40 | ForEach-Object { $_.Line }
    }
    Write-Output "--- [DEMO] OUTPUT ---"
    Select-String -Path $log -Pattern '\[DEMO\]' -ErrorAction SilentlyContinue | ForEach-Object { $_.Line }
}
