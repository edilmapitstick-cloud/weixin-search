[CmdletBinding()]
param(
    [string]$InstallDir = (Join-Path $env:LOCALAPPDATA 'Programs\WeixinSearch'),
    [string]$ShortcutDir = [Environment]::GetFolderPath('DesktopDirectory'),
    [string]$WheelDir,
    [switch]$NoShortcut,
    [switch]$NoWinget
)
$ErrorActionPreference='Stop'
$env:PYTHONUTF8='1'
$env:PYTHONNOUSERSITE='1'
if(-not [Environment]::Is64BitOperatingSystem){throw '需要 64 位 Windows。'}
if(-not (Test-Path "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe")){throw '请先启用 .NET Framework 4.x 开发及运行组件。'}
$InstallDir=[IO.Path]::GetFullPath($InstallDir)
$marker=Join-Path $InstallDir '.weixin-search-install'
if((Test-Path -LiteralPath $InstallDir) -and !(Test-Path -LiteralPath $marker) -and (Get-ChildItem -Force -LiteralPath $InstallDir|Select-Object -First 1)){throw '请使用空目录或本工具原有安装目录。'}
function Find-Python311 {
    $candidates=@("$env:LOCALAPPDATA\Programs\Python\Python311\python.exe","$env:ProgramFiles\Python311\python.exe")
    if(Get-Command py.exe -ErrorAction SilentlyContinue){
        $path=& py.exe -3.11 -c 'import sys;print(sys.executable)' 2>$null
        if($path){$candidates+=$path}
    }
    $candidates+=@(Get-Command python.exe -All -ErrorAction SilentlyContinue|Where-Object {$_.Source -notmatch 'WindowsApps'}|ForEach-Object {$_.Source})
    foreach($candidate in $candidates){
        if($candidate -and (Test-Path -LiteralPath $candidate)){
            & $candidate -c 'import struct,sys;sys.exit(0 if sys.version_info[:2]==(3,11) and sys.maxsize>2**32 else 1)'
            if(!$LASTEXITCODE){return $candidate}
        }
    }
}
$python=Find-Python311
if(!$python -and !$NoWinget -and (Get-Command winget.exe -ErrorAction SilentlyContinue)){
    & winget.exe install --id Python.Python.3.11 -e --source winget --scope user --architecture x64 --silent
    $python=Find-Python311
}
if(!$python){throw '未找到 Python 3.11 x64，请先安装后重试。'}
New-Item -ItemType Directory -Path $InstallDir -Force|Out-Null
Set-Content -LiteralPath $marker -Value 'weixin-search' -Encoding ASCII
$venv=Join-Path $InstallDir '.venv'
$py=Join-Path $venv 'Scripts\python.exe'
if(!(Test-Path -LiteralPath $py)){
    & $python -m venv $venv
    if($LASTEXITCODE){throw '创建 Python 环境失败。'}
}
$opts=@('install','--disable-pip-version-check','--only-binary=:all:','--timeout','45','-r',(Join-Path $PSScriptRoot 'requirements.txt'))
if($WheelDir){$opts+=@('--no-index','--find-links',(Resolve-Path -LiteralPath $WheelDir).Path)}
& $py -m pip @opts
if($LASTEXITCODE){throw 'OCR 依赖安装失败。请检查网络或使用离线依赖目录。'}
& $py -m pip check
if($LASTEXITCODE){throw 'Python 依赖校验失败。'}
$app=Join-Path $InstallDir 'app'
New-Item -ItemType Directory -Path $app -Force|Out-Null
Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'app') -File | Where-Object {$_.Extension -in '.cs','.py','.html','.cmd'} |ForEach-Object {
    Copy-Item -LiteralPath $_.FullName -Destination $app -Force
}
foreach($name in '关键词.txt','详情标题.txt'){
    $file=Join-Path $app $name
    if(!(Test-Path -LiteralPath $file)){[IO.File]::WriteAllText($file,'',[Text.Encoding]::UTF8)}
}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'README.md') -Destination $InstallDir -Force
$entry=Join-Path $app 'start.cmd'
Push-Location -LiteralPath $app
try{
    & .\buildrun.cmd
    if($LASTEXITCODE){throw '编译失败，请关闭正在运行的采集任务。'}
    & $py -u selftest.py
    if($LASTEXITCODE){throw '离线自检未通过。'}
    & $entry --check
    if($LASTEXITCODE){throw '启动菜单检查失败。'}
}finally{Pop-Location}
if(!$NoShortcut){
    New-Item -ItemType Directory -Path $ShortcutDir -Force|Out-Null
    $lnk=Join-Path $ShortcutDir '微信搜一搜采集器.lnk'
    $shell=New-Object -ComObject WScript.Shell
    $link=$shell.CreateShortcut($lnk)
    if((Test-Path -LiteralPath $lnk) -and $link.TargetPath -ne $entry){throw '同名快捷方式已指向其他程序，未覆盖。'}
    $link.TargetPath=$entry
    $link.WorkingDirectory=$app
    $link.Description='微信搜一搜采集器'
    $link.Save()
    $saved=$shell.CreateShortcut($lnk)
    if($saved.TargetPath -ne $entry -or $saved.WorkingDirectory -ne $app){throw '快捷方式校验失败。'}
    Write-Host "快捷方式已核对 $lnk"
}
Write-Host "安装成功 $entry"
