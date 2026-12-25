# Native AOT check on Windows: the conformance programs in one native executable against the JVM, byte for byte.
#   powershell -ExecutionPolicy Bypass -File run-aot.ps1 -Java "C:\path\to\jdk-25\bin\java.exe" -Folder <folder> [-Out <folder>]
# -Folder: tests/out/aot after "PREPARE_ONLY=1 tests/run-aot.sh", with conformance.jar and expected.txt next to p and dll.
# Needs the .NET 10 SDK, its native AOT compiler package and the Visual C++ linker. Result: summary.txt in -Out.
param([Parameter(Mandatory = $true)][string]$Java, [Parameter(Mandatory = $true)][string]$Folder, [string]$Out = "")
$ErrorActionPreference = "Continue"
if ($Out -eq "") { $Out = Join-Path $Folder "result" }; New-Item -ItemType Directory -Force $Out | Out-Null; $S = Join-Path $Out "summary.txt"
function Say([string]$t) { Write-Host $t; Add-Content -Path $S -Value $t -Encoding UTF8 }
foreach ($v in "JAVA_TOOL_OPTIONS", "_JAVA_OPTIONS", "JDK_JAVA_OPTIONS") { [Environment]::SetEnvironmentVariable($v, $null, "Process") }
$env:DOTNET_CLI_TELEMETRY_OPTOUT = "1"; $env:MSBUILDDISABLENODEREUSE = "1"; $env:NuGetAudit = "false"
Remove-Item $S -ErrorAction SilentlyContinue; Say ("J2Net native AOT check " + (Get-Date -Format "yyyy-MM-dd HH:mm") + ", Windows " + [Environment]::OSVersion.Version)
$log = Join-Path $Out "publish.log"
& dotnet publish "$Folder\p\app.csproj" -nologo -v q -c Release -r win-x64 -p:UseSharedCompilation=false -o "$Folder\exe" *> $log
$exe = "$Folder\exe\app.exe"
if (-not (Test-Path $exe)) { Say "FAILED  dotnet publish (exit $LASTEXITCODE)"; Get-Content $log -TotalCount 8 | ForEach-Object { Say "  $_" }; exit 1 }
Say ("built, {0:N1} MB" -f ((Get-Item $exe).Length / 1MB))
function Run([string]$File, [string]$Arguments, [string]$To) {
    $p = Start-Process -FilePath $File -ArgumentList $Arguments -WorkingDirectory $Out -NoNewWindow -PassThru -RedirectStandardOutput $To -RedirectStandardError "$To.err"; $null = $p.Handle
    if (-not $p.WaitForExit(300000)) { $p.Kill(); return -1 }; $p.ExitCode
}
function Same([string]$a, [string]$b) { (Test-Path $a) -and (Test-Path $b) -and ((Get-FileHash $a).Hash -eq (Get-FileHash $b).Hash) }
$same = 0; $diff = 0
$list = [regex]::Matches([IO.File]::ReadAllText("$Folder\p\Program.cs"), 'j2net\.conformance\.(\w+)\.main') | ForEach-Object { $_.Groups[1].Value }
$env:J2NET_LOCALE = "en-US"
foreach ($c in $list) {
    $jl = ""; foreach ($k in "", ".format", ".display") { $jl += "-Duser.language$k=en -Duser.country$k=US " }
    $r1 = Run $Java ($jl + "-Dstdout.encoding=UTF-8 -Dstderr.encoding=UTF-8 -cp `"$Folder\conformance.jar`" j2net.conformance.$c") "$Out\$c.jvm.txt"
    $r2 = Run $exe $c "$Out\$c.txt"
    if ($r1 -eq 0 -and $r2 -eq 0 -and (Same "$Out\$c.jvm.txt" "$Out\$c.txt")) { $same++; Say "SAME  $c" }
    else {
        $diff++; Say "DIFF  $c (JVM exit $r1, native exit $r2; -1 = timeout)"
        $a = @(Get-Content "$Out\$c.jvm.txt" -Encoding UTF8); $b = @(Get-Content "$Out\$c.txt" -Encoding UTF8); $n = 0
        for ($i = 0; $i -lt [Math]::Max($a.Count, $b.Count) -and $n -lt 6; $i++) { if ("$($a[$i])" -cne "$($b[$i])") { $n++; Say ("  line " + ($i + 1)); Say ("    JVM:    " + $a[$i]); Say ("    native: " + $b[$i]) } }
        Get-Content "$Out\$c.txt.err" -TotalCount 3 | ForEach-Object { Say "  $_" }
    }
}
[void](Run $exe "AotLimits" "$Out\AotLimits.txt")
if ("$(Get-Content "$Out\AotLimits.txt")" -ceq "$(Get-Content "$Folder\expected.txt")") { Say "limits: as documented" } else { $diff++; Say "limits differ from the documentation:"; Get-Content "$Out\AotLimits.txt" | ForEach-Object { Say "  $_" } }
Say "native AOT on Windows: $same same, $diff different"
