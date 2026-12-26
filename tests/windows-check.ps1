# J2Net check on Windows: builds the packages, runs the package test and the conformance suite, writes one summary file.
#   powershell -ExecutionPolicy Bypass -File tests\windows-check.ps1 -Jdk "C:\path\to\jdk-25"
# Needs: .NET 10 SDK (dotnet on PATH) and a JDK 25. Nothing is downloaded. gson-2.13.2.jar and fastutil-8.5.12.jar in tests\libs
# are optional (package test and two library tests are skipped without them).
# Writes only inside -Work (default: windows-check in the repository folder) and the build folders of the repository.
param([Parameter(Mandatory = $true)][string]$Jdk, [string]$Work = "", [int]$TimeoutSec = 300, [switch]$IgnoreLineEnds)
$ErrorActionPreference = "Stop"
$Root = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
if ($Work -eq "") { $Work = Join-Path $Root "windows-check" }
if (Test-Path $Work) { Remove-Item -Recurse -Force $Work }
New-Item -ItemType Directory -Force $Work | Out-Null
$Work = (Resolve-Path $Work).Path
$Summary = Join-Path $Work "summary.txt"
$Utf8 = New-Object System.Text.UTF8Encoding($false)
foreach ($v in "JAVA_TOOL_OPTIONS", "_JAVA_OPTIONS", "JDK_JAVA_OPTIONS") { [Environment]::SetEnvironmentVariable($v, $null, "Process") }
$env:NuGetAudit = "false"; $env:DOTNET_CLI_TELEMETRY_OPTOUT = "1"; $env:DOTNET_NOLOGO = "1"; $env:MSBUILDDISABLENODEREUSE = "1"; $env:UseSharedCompilation = "false"
$env:NUGET_PACKAGES = Join-Path $Work "packages"

function Say([string]$t) { Write-Host $t; [IO.File]::AppendAllText($Summary, $t + "`r`n", $Utf8) }
function Q([string]$a) { if ($a -match '[\s;]') { '"' + $a + '"' } else { $a } }
# runs a program, stdout to a file, stderr to <file>.err; returns the exit code (-1 = timeout)
function Run([string]$Exe, [string[]]$Arguments, [string]$Out, [string]$Dir = $Work) {
    $i = New-Object System.Diagnostics.ProcessStartInfo
    $i.FileName = $Exe; $i.Arguments = (($Arguments | ForEach-Object { Q $_ }) -join " "); $i.WorkingDirectory = $Dir
    $i.UseShellExecute = $false; $i.RedirectStandardOutput = $true; $i.RedirectStandardError = $true; $i.CreateNoWindow = $true
    $p = [System.Diagnostics.Process]::Start($i)
    $fs = [IO.File]::Create($Out); $copy = $p.StandardOutput.BaseStream.CopyToAsync($fs); $err = $p.StandardError.ReadToEndAsync()
    $ok = $p.WaitForExit($TimeoutSec * 1000)
    if (-not $ok) { try { $p.Kill() } catch { } }
    [void]$copy.Wait(10000); $fs.Dispose()
    if ($err.Wait(10000)) { [IO.File]::WriteAllText("$Out.err", $err.Result, $Utf8) }
    if ($ok) { return $p.ExitCode } else { return -1 }
}
# file content without carriage returns, for showing lines
function Text([string]$f) { if (Test-Path $f) { [IO.File]::ReadAllText($f, $Utf8).Replace("`r", "") } else { "" } }
function Tail([string]$f, [int]$n = 6) { foreach ($x in $f, "$f.err") { if (Test-Path $x) { Get-Content $x -Tail $n | ForEach-Object { Say ("    " + $_) } } } }
# shows the first differing lines, at most 15 (Java and J2Net side by side)
function ShowDiff([string]$a, [string]$b) {
    $x = (Text $a).Split("`n"); $y = (Text $b).Split("`n"); $n = [Math]::Max($x.Length, $y.Length); $shown = 0
    for ($k = 0; $k -lt $n; $k++) {
        if ($x[$k] -ceq $y[$k]) { continue }
        if ($shown -eq 15) { Say "    (more lines differ)"; return }
        $shown++; Say ("    line " + ($k + 1)); Say ("      JVM:   " + $x[$k]); Say ("      J2Net: " + $y[$k])
    }
    if ($shown -eq 0) { Say "    only the line ends differ" }
}
# byte for byte, line ends included; -IgnoreLineEnds is for 0.1.x, which writes LF everywhere
function SameFile([string]$a, [string]$b) {
    if ($IgnoreLineEnds) { return (Test-Path $a) -and (Test-Path $b) -and ((Text $a) -ceq (Text $b)) }
    (Test-Path $a) -and (Test-Path $b) -and ([Convert]::ToBase64String([IO.File]::ReadAllBytes($a)) -ceq [Convert]::ToBase64String([IO.File]::ReadAllBytes($b)))
}
function Must([string]$What, [int]$Code, [string]$Log) { if ($Code -ne 0) { Say "FAILED  $What (exit $Code)"; Tail $Log 15; Say "STOPPED"; exit 1 } else { Say "ok      $What" } }
# javac/jar argument file with every .java file below the given folders
function Sources([string]$Name, [string[]]$Folders) {
    $f = Join-Path $Work $Name
    $l = Get-ChildItem -Recurse -Filter *.java $Folders | ForEach-Object { '"' + $_.FullName.Replace('\', '/') + '"' }
    [IO.File]::WriteAllLines($f, [string[]]$l, $Utf8); return "@" + $f
}
function Load() { try { "{0}% CPU load" -f (Get-CimInstance Win32_Processor | Measure-Object -Property LoadPercentage -Average).Average } catch { "CPU load unknown" } }

$javac = Join-Path $Jdk "bin\javac.exe"; $java = Join-Path $Jdk "bin\java.exe"; $jar = Join-Path $Jdk "bin\jar.exe"
foreach ($x in $javac, $java, $jar) { if (-not (Test-Path $x)) { Say "FAILED  not found: $x"; exit 1 } }
Say ("J2Net Windows check " + (Get-Date -Format "yyyy-MM-dd HH:mm"))
Say ("Windows " + [Environment]::OSVersion.Version + ", " + $env:NUMBER_OF_PROCESSORS + " logical CPUs, " + (Load))
$o = Join-Path $Work "versions.txt"
Must "dotnet --version" (Run "dotnet" @("--version") $o) $o; Say ("        .NET SDK " + (Text $o).Trim())
Must "javac -version" (Run $javac @("-version") $o) $o; Say ("        " + (Text $o).Trim())
$c = Join-Path $Root "COMMIT.txt"; if (Test-Path $c) { Say ("        commit " + (Text $c).Trim()) }

# --- packages
foreach ($p in "J2Net.Runtime", "J2Net.Translator", "J2Net.Cli", "J2Net.MSBuild") { $o = Join-Path $Work "pack-$p.txt"; Must "pack $p" (Run "dotnet" @("pack", "-c", "Release", "-nologo", "-v", "q", (Join-Path $Root "src\$p")) $o $Root) $o }
$j2 = Join-Path $Root "src\J2Net.Cli\bin\Release\net10.0\j2net.dll"
$gson = Join-Path $Root "tests\libs\gson-2.13.2.jar"; $fast = Join-Path $Root "tests\libs\fastutil-8.5.12.jar"

# --- package test: fresh project, local folder feed only
if (Test-Path $gson) {
    $w = Join-Path $Work "package"; New-Item -ItemType Directory -Force "$w\libs" | Out-Null; $t = Join-Path $Root "tests\package"
    Copy-Item $gson "$w\libs"; Copy-Item "$t\app.csproj.txt" "$w\app.csproj"; Copy-Item "$t\Program.cs" $w
    $o = "$w\javac.txt"; Must "package test: compile Java" (Run $javac @("-cp", $gson, "-d", "$w\c", "$t\java\Conf.java") $o) $o
    $o = "$w\jar.txt"; Must "package test: jar" (Run $jar @("--create", "--file", "$w\libs\conf.jar", "-C", "$w\c", "demo") $o) $o
    [IO.File]::WriteAllText("$w\nuget.config", '<configuration><packageSources><clear /><add key="local" value="' + (Join-Path $Root "artifacts") + '" /></packageSources></configuration>', $Utf8)
    $o = "$w\jvm.txt"; Must "package test: JVM run" (Run $java @("-Duser.language=en", "-Duser.country=US", "-Dstdout.encoding=UTF-8", "-cp", "$w\libs\conf.jar;$w\libs\gson-2.13.2.jar", "$t\java\Ref.java") $o) $o
    $o = "$w\build.txt"; Must "package test: dotnet build" (Run "dotnet" @("build", "-nologo", "-v", "m") $o $w) $o
    $o = "$w\net.txt"; $rc = Run "dotnet" @("$w\bin\Debug\net10.0\app.dll") $o
    if ($rc -eq 0 -and (SameFile "$w\jvm.txt" $o)) { Say "SAME    package test output" } else { Say "DIFF    package test (exit $rc)"; ShowDiff "$w\jvm.txt" $o; Tail $o }
    $o = "$w\build2.txt"; [void](Run "dotnet" @("build", "-nologo", "-v", "m") $o $w)
    if ((Text $o).Contains("J2Net: translating")) { Say "NOTE    second build translated the jars again" } else { Say "ok      second build did not translate again" }
} else { Say "skipped package test (tests\libs\gson-2.13.2.jar is missing)" }

# --- conformance suite (same steps as tests/run-conformance.sh)
$C1 = Join-Path $Root "tests\conformance"; $cls = Join-Path $Work "classes"; $lnk = Join-Path $Work "link1"; $lcl = Join-Path $Work "libclasses"
New-Item -ItemType Directory -Force $cls, $lnk, $lcl | Out-Null; $o = Join-Path $Work "javac.txt"
Must "compile link API v1" (Run $javac @("--release", "25", "-encoding", "UTF-8", "-g", "-d", $lnk, (Sources "s1.txt" @("$C1\src_link\v1"))) $o) $o
Must "compile tests" (Run $javac @("--release", "25", "-encoding", "UTF-8", "-g", "-cp", $lnk, "-d", $cls, (Sources "s2.txt" @("$C1\src"))) $o) $o
Must "compile link API v2" (Run $javac @("--release", "25", "-encoding", "UTF-8", "-g", "-d", $cls, (Sources "s3.txt" @("$C1\src_link\v2"))) $o) $o
Must "compile MissCheck" (Run $javac @("-encoding", "UTF-8", "-g", "--patch-module", "java.base=$C1\src_miss\patch", "-d", $cls, "$C1\src_miss\j2net\conformance\MissCheck.java") $o) $o
if (Test-Path "$cls\java") { Remove-Item -Recurse -Force "$cls\java" }
$tj = Join-Path $Work "conformance.jar"; Must "jar tests" (Run $jar @("--create", "--file", $tj, "-C", $cls, ".") $o) $o
$list = "OpsCheck InterruptCheck VolatileCheck ExcCheck EnumCheck PatternCheck MapCheck MapFuzz ConcCheck FmtCheck LangCheck LinkCheck ReflCheck BridgeCheck TransCheck MissCheck HashFuzz ChmFuzz PqFuzz RandomFuzz WeakFuzz TreeFuzz AnnCheck FuncCheck TokenCheck SortCheck FileOpsCheck StreamCheck LineCheck LocaleCheck@en-US LocaleCheck@tr-TR LocaleCheck@de-DE LocaleCheck@computer".Split(" ")
# a test whose source this version does not have is left out
$list = @($list | Where-Object { Test-Path "$C1\src\j2net\conformance\$($_.Split('@')[0]).java" -PathType Leaf } ) + @("MissCheck")
$list = @($list | Select-Object -Unique)
$libs = ""
if ((Test-Path $gson) -and (Test-Path $fast)) {
    $libs = "$fast;$gson"; $lj = Join-Path $Work "libtests.jar"
    Must "compile library tests" (Run $javac @("--release", "25", "-encoding", "UTF-8", "-g", "-cp", $libs, "-d", $lcl, (Sources "s4.txt" @("$C1\src_libs"))) $o) $o
    Must "jar library tests" (Run $jar @("--create", "--file", $lj, "-C", $lcl, ".") $o) $o
    $list += "GsonCheck", "FastutilCheck"; $env:J2NET_LIBCACHE = Join-Path $Work "libcache"
}
# DupCheck: eight small libraries, and an application jar that brings its own copies of their classes; @again: second start, out of the translation cache
if (Test-Path "$C1\src_dup\app") {
    $dw = Join-Path $Work "dup"; New-Item -ItemType Directory -Force "$dw\app" | Out-Null; $dl = @(); $dc = @()
    foreach ($i in 0..7) {
        New-Item -ItemType Directory -Force "$dw\src$i", "$dw\copy$i", "$dw\c$i" | Out-Null
        foreach ($f in "Shape", "Maker") { [IO.File]::WriteAllText("$dw\src$i\$f.java", (Text "$C1\src_dup\lib\$f.java").Replace("dup.l0", "dup.l$i"), $Utf8) }
        [IO.File]::WriteAllText("$dw\copy$i\Shape.java", (Text "$dw\src$i\Shape.java").Replace('"library"', '"application"'), $Utf8)
        Must "compile DupCheck library $i" (Run $javac @("--release", "25", "-encoding", "UTF-8", "-g", "-d", "$dw\c$i", "$dw\src$i\Shape.java", "$dw\src$i\Maker.java") $o) $o
        Must "jar DupCheck library $i" (Run $jar @("--create", "--file", "$dw\dup$i.jar", "-C", "$dw\c$i", ".") $o) $o
        $dl += "$dw\dup$i.jar"; $dc += "$dw\copy$i\Shape.java"
    }
    Must "compile DupCheck" (Run $javac (@("--release", "25", "-encoding", "UTF-8", "-g", "-d", "$dw\app") + $dc + @("$C1\src_dup\app\j2net\conformance\DupCheck.java")) $o) $o
    Must "jar DupCheck" (Run $jar @("--create", "--file", "$dw\app.jar", "-C", "$dw\app", ".") $o) $o
    $dlibs = $dl -join ";"; $list += "DupCheck", "DupCheck@again"
}
$same = 0; $diff = 0; $env:J2NET_LIBLOG = "0"
# LocaleCheck@tr-TR: with that default locale; @computer: both sides take the default of this computer
foreach ($t in $list) {
    $n = $t.Split("@")[0]; $loc = "en-US"; if ($t.Contains("@") -and $t -ne "DupCheck@again") { $loc = $t.Split("@")[1] }
    $a = Join-Path $Work "$($t.Replace('@', '-')).jvm.txt"; $b = Join-Path $Work "$($t.Replace('@', '-')).net.txt"; $main = "j2net.conformance.$n"
    $jl = @(); $env:J2NET_LOCALE = $null
    if ($loc -ne "computer") { $env:J2NET_LOCALE = $loc; $la, $co = $loc.Split("-")
        # Windows keeps a language for the display and another one for formats; each needs its own property
        foreach ($k in "", ".format", ".display") { $jl += "-Duser.language$k=$la"; $jl += "-Duser.country$k=$co" } }
    if ($n -eq "GsonCheck" -or $n -eq "FastutilCheck") { $cp = "$lj;$libs"; $na = @($j2, "run", $lj, "--main", $main, "--lib", $libs) } elseif ($n -eq "DupCheck") { $cp = "$dlibs;$dw\app.jar"; $na = @($j2, "run", "$dw\app.jar", "--main", $main, "--lib", $dlibs, "--cache", "$dw\cache") }
    else { $cp = $tj; $na = @($j2, "run", $tj, "--main", $main) }
    $r1 = Run $java ($jl + @("-Dstdout.encoding=UTF-8", "-Dstderr.encoding=UTF-8", "-cp", $cp, $main)) $a
    $r2 = Run "dotnet" $na $b
    if ($r1 -eq 0 -and $r2 -eq 0 -and (SameFile $a $b)) { $same++; Say "SAME    $t" }
    else { $diff++; Say "DIFF    $t (JVM exit $r1, J2Net exit $r2; -1 = timeout)"; ShowDiff $a $b; if ($r2 -ne 0) { Tail $b } }
}
Say "conformance: $same same, $diff different ($(if ($IgnoreLineEnds) { "line ends ignored" } else { "byte for byte" }))"
Say ("end " + (Get-Date -Format "HH:mm") + ", " + (Load))
Write-Host ""; Write-Host "Summary: $Summary"
