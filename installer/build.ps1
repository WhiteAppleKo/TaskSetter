# TaskSetter 설치 파일을 만든다: publish → Inno Setup 컴파일 → installer\output\TaskSetter-Setup-<버전>.exe
# 버전은 TaskSetter.csproj의 <Version>을 쓴다.
$ErrorActionPreference = 'Stop'

$project = Join-Path $PSScriptRoot '..\TaskSetter\TaskSetter.csproj'
$publish = Join-Path $PSScriptRoot 'publish'

$version = ([xml](Get-Content $project -Raw -Encoding UTF8)).SelectSingleNode('//Version').InnerText
if ($version -notmatch '^\d+\.\d+\.\d+$') { throw "csproj의 Version은 1.2.3 형식이어야 합니다: '$version'" }

# Inno Setup 7을 먼저 찾고, 없으면 6을 쓴다.
$iscc = foreach ($major in 7, 6) {
    foreach ($root in $env:ProgramFiles, ${env:ProgramFiles(x86)}, "$env:LOCALAPPDATA\Programs") {
        Join-Path $root "Inno Setup $major\ISCC.exe"
    }
}
$iscc = $iscc | Where-Object { Test-Path $_ } | Select-Object -First 1

# 이전 버전의 파일이 섞이지 않도록 비우고 다시 만든다.
if (Test-Path $publish) { Remove-Item $publish -Recurse -Force }
dotnet publish $project -c Release -r win-x64 --self-contained true -o $publish
if ($LASTEXITCODE -ne 0) { throw 'publish에 실패했습니다.' }

if (-not $iscc) { throw 'Inno Setup이 없습니다. https://jrsoftware.org/isdl.php 에서 설치한 뒤 다시 실행하세요.' }
& $iscc "/DAppVersion=$version" (Join-Path $PSScriptRoot 'TaskSetter.iss')
if ($LASTEXITCODE -ne 0) { throw '설치 파일을 만들지 못했습니다.' }

Write-Host "완료: $(Join-Path $PSScriptRoot "output\TaskSetter-Setup-$version.exe")"
Write-Host "GitHub Releases에 태그 v$version 으로 올리세요."
