$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
if (!(Get-Command dotnet -ErrorAction SilentlyContinue)) { throw 'Install the .NET 10 SDK (x64) first.' }
dotnet publish MediaArchivist.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish
if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
$inno = Join-Path ${env:ProgramFiles(x86)} 'Inno Setup 6\ISCC.exe'
if (!(Test-Path $inno)) { $inno = Join-Path $env:LOCALAPPDATA 'Programs\Inno Setup 6\ISCC.exe' }
if (!(Test-Path $inno)) { throw 'Install Inno Setup 6 to create the installer. The portable build is in publish.' }
& $inno setup.iss
if ($LASTEXITCODE -ne 0) { throw 'Installer build failed' }
