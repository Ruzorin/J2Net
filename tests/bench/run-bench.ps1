# J2Net benchmark on Windows: JVM, J2Net on the .NET JIT and (if it can be built) J2Net as native AOT, in turns.
#   powershell -ExecutionPolicy Bypass -File run-bench.ps1 -Java "C:\path\to\jdk-25\bin\java.exe" [-Passes 5]
# Needs a folder made by tests/bench/pack-windows.sh. Results: table.txt, <runtime>.<pass>.tsv, conditions.txt in -Out.
# Every task warms up for at least 3 s, then 9 rounds are timed. The run waits for a quiet computer, and stops itself
# (only its own processes) when somebody uses the computer, memory runs low, or a program named in -StopFor starts.
param([Parameter(Mandatory = $true)][string]$Java, [int]$Passes = 5, [string]$Out = "", [string[]]$StopFor = @(),
      [int]$IdleMinutes = 5, [double]$MinFreeGB = 5.8, [double]$LowFreeGB = 2.5, [int]$MaxOtherCpu = 12, [int]$WaitMinutes = 60, [switch]$NoAot)
$ErrorActionPreference = "Stop"
$D = Split-Path -Parent $MyInvocation.MyCommand.Path; if ($Out -eq "") { $Out = Join-Path $D "result" }
New-Item -ItemType Directory -Force $Out | Out-Null; $Cond = Join-Path $Out "conditions.txt"
Add-Type -TypeDefinition @"
using System; using System.Runtime.InteropServices;
public static class J2Idle { [StructLayout(LayoutKind.Sequential)] struct L { public uint s, t; } [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref L l);
  public static double Seconds() { var l = new L(); l.s = 8; return GetLastInputInfo(ref l) ? unchecked((uint)Environment.TickCount - l.t) / 1000.0 : 1e9; } }
"@
function Say([string]$t) { Write-Host $t; Add-Content -Path $Cond -Value $t -Encoding UTF8 }
function FreeGB() { $o = Get-CimInstance Win32_OperatingSystem; [Math]::Min($o.FreePhysicalMemory, $o.FreeVirtualMemory) / 1MB }
function Cpu() { $s = 0; for ($i = 0; $i -lt 4; $i++) { $s += (Get-CimInstance Win32_PerfFormattedData_PerfOS_Processor -Filter "Name='_Total'").PercentProcessorTime; Start-Sleep 1 }; $s / 4 }
function InUse() { foreach ($n in $StopFor) { if (Get-Process -Name $n -ErrorAction SilentlyContinue) { return "$n is running" } }; $null }
# waits until nobody has used the computer for a while, memory is free and other programs are quiet
function Quiet() {
    for ($m = 0; $m -le $WaitMinutes; $m++) {
        $why = InUse; $free = FreeGB; $idle = [J2Idle]::Seconds()
        if (-not $why -and $idle -lt 60 * $IdleMinutes) { $why = "last input {0:N0} s ago" -f $idle }
        if (-not $why -and $free -lt $MinFreeGB) { $why = "{0:N1} GB free" -f $free }
        if (-not $why) { $c = Cpu; if ($c -gt $MaxOtherCpu) { $why = "other programs use $c % of the CPUs" } else { Say ("  start {0}: other load {1:N0} %, {2:N1} GB free" -f (Get-Date -Format HH:mm:ss), $c, $free); return $true } }
        if ($m % 10 -eq 0) { Write-Host "  waiting: $why" }
        if ($m -lt $WaitMinutes) { Start-Sleep 60 }
    }
    Say "STOPPED: not quiet within $WaitMinutes minutes ($why)"; $false
}
# one process; stdout to a file. false = stopped or failed (the unfinished file is removed)
function Turn([string]$Exe, [string]$Arguments, [string]$File, [int]$Limit = 1200) {
    $p = Start-Process -FilePath $Exe -ArgumentList $Arguments -WorkingDirectory $D -NoNewWindow -PassThru -RedirectStandardOutput $File -RedirectStandardError "$File.err"; $null = $p.Handle; $why = $null
    $end = (Get-Date).AddSeconds($Limit)
    while (-not $p.WaitForExit(2000)) {
        $why = InUse; if (-not $why -and [J2Idle]::Seconds() -lt 30) { $why = "somebody uses the computer" }
        if (-not $why) { $f = FreeGB; if ($f -lt $LowFreeGB) { $why = "only {0:N1} GB free" -f $f } }
        if (-not $why -and (Get-Date) -gt $end) { $why = "longer than $Limit s" }
        if ($why) { if (-not $p.HasExited) { $p.Kill(); [void]$p.WaitForExit(10000) }; Say "STOPPED: $why"; Remove-Item $File -ErrorAction SilentlyContinue; return $false }
    }
    if ($p.ExitCode -ne 0) { Say "FAILED: $Exe $Arguments (exit $($p.ExitCode))"; Get-Content "$File.err" -TotalCount 5 | ForEach-Object { Say "  $_" }; Remove-Item $File; return $false }
    Remove-Item "$File.err"; $true
}
function Median([double[]]$x) { $s = @($x | Sort-Object); $n = $s.Count; if ($n % 2) { $s[($n - 1) / 2] } else { ($s[$n / 2 - 1] + $s[$n / 2]) / 2 } }

foreach ($v in "JAVA_TOOL_OPTIONS", "_JAVA_OPTIONS", "JDK_JAVA_OPTIONS") { [Environment]::SetEnvironmentVariable($v, $null, "Process") }
Remove-Item $Cond -ErrorAction SilentlyContinue
$cs = Get-CimInstance Win32_Processor | Select-Object -First 1
Say ("J2Net benchmark, " + (Get-Date -Format "yyyy-MM-dd HH:mm"))
Say ("processor: " + $cs.Name.Trim() + ", " + $env:NUMBER_OF_PROCESSORS + " logical")
Say ("Windows " + [Environment]::OSVersion.Version + ", power plan: " + ((powercfg /getactivescheme) -replace '^.*\((.*)\).*$', '$1'))
$jv = Join-Path $Out "java-version.txt"; $q = Start-Process $Java "-version" -NoNewWindow -Wait -PassThru -RedirectStandardError $jv -RedirectStandardOutput "$jv.o"; Remove-Item "$jv.o"
Say ("JVM: " + (Get-Content $jv | Select-Object -Last 2 | Select-Object -First 1))
Say (".NET: " + ((dotnet --list-runtimes | Where-Object { $_ -match '^Microsoft\.NETCore\.App 10\.' } | Select-Object -Last 1) -replace ' \[.*', ''))
if (Test-Path "$D\COMMIT.txt") { Say ("J2Net commit " + (Get-Content "$D\COMMIT.txt" -TotalCount 1)) }

$run = [ordered]@{ jvm = @($Java, "-cp bench.jar;gson-2.13.2.jar Bench"); jit = @("dotnet", "jit\app.dll") }
if (-not $NoAot) {
    if (-not (Test-Path "$D\aot\app.exe")) {
        $env:DOTNET_CLI_TELEMETRY_OPTOUT = "1"; $env:MSBUILDDISABLENODEREUSE = "1"; $env:NuGetAudit = "false"
        $ErrorActionPreference = "Continue"; $log = & dotnet publish "$D\src\app.csproj" -nologo -v q -c Release -r win-x64 -p:PublishAot=true -p:UseSharedCompilation=false -o "$D\aot" 2>&1; $ErrorActionPreference = "Stop"
    }
    if (Test-Path "$D\aot\app.exe") { $run.aot = @("$D\aot\app.exe", "") } else { Say "native AOT not built, so it is left out:"; $log | Select-Object -First 4 | ForEach-Object { Say ("  " + ("$_" -replace '\[.*', '')) } }
}
Get-ChildItem $Out -Filter *.tsv | Remove-Item
$done = 0
:all for ($r = 1; $r -le $Passes; $r++) {
    foreach ($k in $run.Keys) {
        Say "pass $r, $k"
        if (-not (Quiet)) { break all }
        $a = $run[$k][1]; if ($a -eq "") { $a = "all" }   # Start-Process wants an argument
        if (-not (Turn $run[$k][0] $a "$Out\$k.$r.tsv")) { break all }
    }
    $done = $r
}
# only complete passes count
foreach ($k in $run.Keys) { for ($r = $done + 1; $r -le $Passes; $r++) { Remove-Item "$Out\$k.$r.tsv" -ErrorAction SilentlyContinue } }
Say "complete passes: $done of $Passes"
if ($done -eq 0) { exit 2 }

$data = @{}; $names = @()
foreach ($k in $run.Keys) { for ($r = 1; $r -le $done; $r++) { foreach ($l in [IO.File]::ReadAllLines("$Out\$k.$r.tsv")) {
    $f = $l.Split("`t"); if ($f.Length -ne 5) { continue }; $id = $k + "|" + $f[0]; if ($k -eq "jvm" -and $names -notcontains $f[0]) { $names += $f[0] }
    if (-not $data.ContainsKey($id)) { $data[$id] = @{ med = @(); min = 1e99; max = 0.0; sum = @() } }
    $inv = [Globalization.CultureInfo]::InvariantCulture; $e = $data[$id]; $e.med += [double]::Parse($f[1], $inv); $e.min = [Math]::Min($e.min, [double]::Parse($f[2], $inv)); $e.max = [Math]::Max($e.max, [double]::Parse($f[3], $inv)); if ($e.sum -notcontains $f[4]) { $e.sum += $f[4] } } } }
[Threading.Thread]::CurrentThread.CurrentCulture = [Globalization.CultureInfo]::InvariantCulture
$t = @("Milliseconds per round: median of $done passes (fastest to slowest round); x = time divided by the JVM's time", ""); $head = "{0,-30} {1,26}" -f "task", "JVM"
foreach ($k in $run.Keys) { if ($k -ne "jvm") { $head += " {0,26} {1,7}" -f ("J2Net " + $k.ToUpper()), "x" } }; $t += $head
$logs = @{}
foreach ($n in $names) {
    $b = $data["jvm|$n"]; $mb = Median $b.med; $line = "{0,-30} {1,26}" -f $n, ("{0:N3} ({1:N2} to {2:N2})" -f $mb, $b.min, $b.max)
    foreach ($k in $run.Keys) { if ($k -eq "jvm") { continue }; $e = $data["$k|$n"]; if ($null -eq $e) { $line += "  missing"; continue }
        $m = Median $e.med; if ($mb -ge 0.05) { $x = $m / $mb; $logs[$k] += @([Math]::Log($x)); $xs = "{0:N2}x" -f $x } else { $xs = "n/a" }
        $line += " {0,26} {1,7}" -f ("{0:N3} ({1:N2} to {2:N2})" -f $m, $e.min, $e.max), $xs; if ("$($e.sum)" -ne "$($b.sum)") { $line += "  CHECKSUM DIFFERS" } }
    $t += $line
}
$t += ""; foreach ($k in $run.Keys) { if ($k -ne "jvm") { $t += "geometric mean {0}: {1:N2}x over {2} tasks" -f $k.ToUpper(), [Math]::Exp(($logs[$k] | Measure-Object -Average).Average), $logs[$k].Count } }
# start-up: 15 process starts each
if (Quiet) { foreach ($s in @("JVM", $Java, "-cp bench.jar Hello"), @("J2Net JIT", "dotnet", "jit\app.dll hello"), @("J2Net AOT", "$D\aot\app.exe", "hello")) {
    if ($s[0] -eq "J2Net AOT" -and -not $run.Contains("aot")) { continue }
    $ms = @(); for ($i = 0; $i -lt 16; $i++) { $w = [Diagnostics.Stopwatch]::StartNew(); $p = Start-Process -FilePath $s[1] -ArgumentList $s[2] -WorkingDirectory $D -NoNewWindow -PassThru -RedirectStandardOutput "$Out\hello.txt"; $p.WaitForExit(); if ($i -gt 0) { $ms += $w.Elapsed.TotalMilliseconds } }
    $l = "start-up {0}`t{1:N0}`t{2:N0}`t{3:N0}" -f $s[0], (Median $ms), ($ms | Measure-Object -Minimum).Minimum, ($ms | Measure-Object -Maximum).Maximum; $t += $l.Replace("`t", "  ") } }
[IO.File]::WriteAllLines("$Out\table.txt", [string[]]$t); $t | ForEach-Object { Write-Host $_ }
Say ("end " + (Get-Date -Format "HH:mm"))
