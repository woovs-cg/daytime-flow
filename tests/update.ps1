$ErrorActionPreference = "Stop"
$compiler = Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$output = Join-Path $PSScriptRoot ("..\dist\update test " + [guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory -Path $output | Out-Null
$sources = @((Join-Path $PSScriptRoot '..\src\AppUpdate.cs'), (Join-Path $PSScriptRoot 'UpdateTests.cs'))
Push-Location $output
try {
    & $compiler /nologo /codepage:65001 /r:System.Runtime.Serialization.dll /define:CANDIDATE /target:winexe /out:candidate.exe @sources
    if ($LASTEXITCODE) { throw 'Candidate compilation failed' }
    & $compiler /nologo /codepage:65001 /r:System.Runtime.Serialization.dll /out:runner.exe @sources
    if ($LASTEXITCODE) { throw 'Test compilation failed' }
    & .\runner.exe
    if ($LASTEXITCODE) { throw 'Update tests failed' }
} finally { Pop-Location }
