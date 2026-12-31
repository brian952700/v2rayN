param([Parameter(Mandatory)][ValidatePattern('^8\.1\.\d{1,5}$')][string]$Version)
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
Set-Location (Split-Path $PSScriptRoot)
$work = Join-Path ([IO.Path]::GetTempPath()) ("tsubasa-" + [guid]::NewGuid())
$app = Join-Path $work 'v2rayN-windows-64'
$bin = Join-Path $app 'bin'
$dest = Join-Path $PWD 'dist'
New-Item -ItemType Directory -Path $work,$dest -Force | Out-Null
dotnet run --project v2rayN/ServiceLib.Tests -c Release -- --treenode-filter '/*/*/(Tsubasa*)|(ConfigDbHandlerSortServersTests)|(ProfileExManager*Tests)|(ProfileItemModelTests)|(SpeedtestService*Tests)|(AddServerViewModelTests)/*'
dotnet publish v2rayN/v2rayN.Windows -c Release -r win-x64 --self-contained true -p:Version=$Version -p:PublishSingleFile=false -o $app
dotnet publish v2rayN/AmazTool -c Release -r win-x64 --self-contained true -p:Version=$Version -p:PublishAot=false -p:PublishSingleFile=true -p:PublishTrimmed=true -o "$work/tool"
Copy-Item "$work/tool/AmazTool.exe",LICENSE,TSUBASA.md $app

function Download-File([string]$Url, [string]$Destination) {
    $headers = @{ 'User-Agent' = 'v2rayN-windows-packager'; 'Accept' = 'application/octet-stream' }
    for ($attempt = 1; $attempt -le 3; $attempt++) {
        try {
            Invoke-WebRequest -Uri $Url -Headers $headers -MaximumRedirection 10 -OutFile $Destination -ErrorAction Stop
            if (-not (Test-Path -LiteralPath $Destination -PathType Leaf) -or (Get-Item -LiteralPath $Destination).Length -eq 0) {
                throw "Empty download: $Url"
            }
            return
        } catch {
            if ($attempt -eq 3) { throw }
            Start-Sleep -Seconds (2 * $attempt)
        }
    }
}
function Download-RuleAssets([string]$Target) {
    $srss = Join-Path $Target 'srss'
    New-Item -ItemType Directory -Force -Path $Target, $srss | Out-Null
    $rules = [ordered]@{
        'geosite.dat' = 'https://github.com/Loyalsoldier/V2ray-rules-dat/releases/latest/download/geosite.dat'
        'geoip.dat' = 'https://github.com/Loyalsoldier/V2ray-rules-dat/releases/latest/download/geoip.dat'
        'geoip-only-cn-private.dat' = 'https://raw.githubusercontent.com/Loyalsoldier/geoip/release/geoip-only-cn-private.dat'
        'Country.mmdb' = 'https://raw.githubusercontent.com/Loyalsoldier/geoip/release/Country.mmdb'
        'geoip.metadb' = 'https://github.com/MetaCubeX/meta-rules-dat/releases/latest/download/geoip.metadb'
    }
    foreach ($fileName in $rules.Keys) { Download-File $rules[$fileName] (Join-Path $Target $fileName) }
    foreach ($f in @('geoip-private.srs','geoip-cn.srs','geoip-facebook.srs','geoip-fastly.srs','geoip-google.srs','geoip-netflix.srs','geoip-telegram.srs','geoip-twitter.srs')) {
        Download-File "https://raw.githubusercontent.com/2dust/sing-box-rules/refs/heads/rule-set-geoip/$f" (Join-Path $srss $f)
    }
    foreach ($f in @('geosite-cn.srs','geosite-gfw.srs','geosite-google.srs','geosite-greatfire.srs','geosite-geolocation-cn.srs','geosite-category-ads-all.srs','geosite-private.srs')) {
        Download-File "https://raw.githubusercontent.com/2dust/sing-box-rules/refs/heads/rule-set-geosite/$f" (Join-Path $srss $f)
    }
}

function Add-Core($Folder,$Url,$Hash,$Files) {
    $zip = "$work/$Folder.zip"
    Download-File $Url $zip
    if ((Get-FileHash $zip).Hash -ne $Hash) { throw "SHA-256 mismatch for $Folder" }
    Expand-Archive $zip "$work/$Folder"
    New-Item -ItemType Directory "$bin/$Folder" -Force | Out-Null
    foreach ($name in $Files) {
        $items = @(Get-ChildItem "$work/$Folder" -Recurse -Filter $name -File)
        if ($items.Count -ne 1) { throw "Unexpected archive layout for $name" }
        Copy-Item -LiteralPath $items[0].FullName -Destination "$bin/$Folder/"
    }
}
Add-Core 'xray' 'https://github.com/XTLS/Xray-core/releases/download/v26.12.22/Xray-windows-64.zip' '911102b2e68f91e38c44a54081657c25c586a1f4119a809b68e24c2e382a369d' @('xray.exe','wintun.dll','LICENSE','LICENSE-Wintun')
Add-Core 'sing_box' 'https://github.com/SagerNet/sing-box/releases/download/v1.14.11/sing-box-1.14.11-windows-amd64.zip' '8cccfc8e6c8f1fe5c52095f62140b86c0b507a94b94010db4281b7dec7c27405' @('sing-box.exe','libcronet.dll','LICENSE')
Add-Core 'yamabiko' 'https://github.com/AFK-in-RL/yamabiko/releases/download/v314.03/yamabiko-314.03-windows-amd64.zip' '8ad461232522a2600f8fe2ac428c5fa6a69ff6666349b742f524193dc37a36c2' @('yamabiko.exe','wintun.dll','LICENSE','NOTICE','THIRD-PARTY-LICENSES.txt')
if ((& "$bin/yamabiko/yamabiko.exe" -version 2>&1 | Out-String) -notmatch '^yamabiko 314\.03 \(wire protocol 2;[^\r\n]*windows/amd64\b') { throw 'Unexpected wire version' }
Download-RuleAssets $bin
foreach ($required in 'v2rayN.exe','v2rayN.dll','ServiceLib.dll','AmazTool.exe','bin/xray/xray.exe','bin/sing_box/sing-box.exe','bin/yamabiko/yamabiko.exe') {
    if ((Get-Item -LiteralPath (Join-Path $app $required)).Length -le 0) { throw "Empty $required" }
}
if ((Get-Item -LiteralPath "$app/v2rayN.exe").VersionInfo.FileVersion -ne "$Version.0") {
    throw "Unexpected Windows version for $Version"
}
Remove-Item -LiteralPath (Join-Path $app 'libSkiaSharp.pdb') -ErrorAction SilentlyContinue
if (Get-ChildItem $app -Recurse -Force | Where-Object Name -Match '^(guiConfigs|binConfigs|guiLogs|guiTemps|guiBackups|guiFonts)$|\.(db|toml|log)$') { throw 'User files in build' }
$package = "$dest/v2rayN-windows-64.zip"
[IO.Compression.ZipFile]::CreateFromDirectory($app,$package,[IO.Compression.CompressionLevel]::Fastest,$true)
"$((Get-FileHash $package).Hash)  v2rayN-windows-64.zip" | Set-Content "$package.sha256" -Encoding ascii
