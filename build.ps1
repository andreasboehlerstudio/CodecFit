param([switch]$Test)
$ErrorActionPreference = 'Stop'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $compiler)) { throw 'C# compiler for .NET Framework 4.x not found.' }

function Invoke-SpurCheckTool {
    param([string]$Path, [string[]]$Arguments)
    & $Path @Arguments
    if ($LASTEXITCODE -ne 0) { throw "$Path failed ($LASTEXITCODE)" }
}

Push-Location -LiteralPath $PSScriptRoot
try {
    New-Item -ItemType Directory -Force -Path 'build' | Out-Null
    $core = @('/nologo','/codepage:65001','/optimize+','/r:System.Web.Extensions.dll',
        '/r:System.Drawing.dll','/r:System.Windows.Forms.dll','/win32manifest:src\app.manifest',
        '/win32icon:src\film.ico','src\App.cs','src\Engine.cs')
    Invoke-SpurCheckTool $compiler (@('/target:winexe','/out:build\SpurCheck.exe') + $core)
    Write-Output 'Built build\SpurCheck.exe'

    if ($Test) {
        New-Item -ItemType Directory -Force -Path 'work' | Out-Null
        & .\tests\make-fixtures.ps1
        if ($LASTEXITCODE -ne 0) {throw 'Fixture creation failed.'}
        foreach ($suite in @('VerifyAuto','Verify')) {
            Invoke-SpurCheckTool $compiler @('/nologo','/codepage:65001','/target:exe',
                '/r:build\SpurCheck.exe',"/out:build\$suite.exe","tests\$suite.cs")
            Invoke-SpurCheckTool ".\build\$suite.exe"
        }
        Invoke-SpurCheckTool $compiler (@('/target:exe','/out:build\CheckUI.exe','/main:CheckUI') + $core + 'tests\CheckUI.cs')
        Invoke-SpurCheckTool '.\build\CheckUI.exe'
    }
}
finally { Pop-Location }
