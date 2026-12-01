$ErrorActionPreference='Stop'
$practiceMsbuild='C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe'
if(-not(Test-Path -LiteralPath $practiceMsbuild)){throw 'Нужна Visual Studio 2022 с разработкой классических приложений .NET.'}
& $practiceMsbuild (Join-Path $PSScriptRoot 'WhiteLily.Working.sln') /t:Build /p:Configuration=Debug /nologo /v:minimal
if($LASTEXITCODE -ne 0){throw 'Сборка не завершена.'}
$practiceLocalDb='C:\Program Files\Microsoft SQL Server\160\Tools\Binn\SqlLocalDB.exe'
if(-not(Test-Path -LiteralPath $practiceLocalDb)){throw 'Нужен SQL Server 2022 LocalDB.'}
& $practiceLocalDb start PracticePM03
if($LASTEXITCODE -ne 0){throw 'Запустите SQL\Setup.ps1 для первичного создания учебных баз.'}
& (Join-Path $PSScriptRoot 'WhiteLily.App\bin\Debug\WhiteLily.App.exe')
