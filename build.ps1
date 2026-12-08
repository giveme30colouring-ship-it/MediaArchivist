$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$dotnet = Get-Command dotnet -ErrorAction SilentlyContinue
$exe = if($dotnet){$dotnet.Source}else{"$env:ProgramFiles\dotnet\dotnet.exe"}
if (!(Test-Path $exe)) { throw 'Install .NET 8 SDK x64.' }
& $exe publish NewShit.csproj -c Release -r win-x64 --self-contained true -o publish
if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
$inno = @("$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe",([Environment]::GetFolderPath('ProgramFilesX86')+'\Inno Setup 6\ISCC.exe'),"$env:ProgramFiles\Inno Setup 6\ISCC.exe") | Where-Object { Test-Path $_ } | Select-Object -First 1
if (!$inno) { throw 'Install Inno Setup 6; portable build is in publish.' }
& $inno setup.iss
if ($LASTEXITCODE -ne 0) { throw 'Installer build failed.' }
