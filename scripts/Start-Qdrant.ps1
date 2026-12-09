# Start the local Windows x64 vector database in this terminal. No AWS credentials are used.
$ErrorActionPreference = 'Stop'
$root = Join-Path (Split-Path $PSScriptRoot -Parent) 'LocalRagRuntime'
$bin = Join-Path $root 'qdrant'
$zip = Join-Path $root 'qdrant-windows.zip'
New-Item -ItemType Directory -Force $bin | Out-Null
$exe = Get-ChildItem -LiteralPath $bin -Recurse -Filter qdrant.exe -File | Select-Object -First 1
if (!$exe) {
    $url = 'https://github.com/qdrant/qdrant/releases/download/v1.18.3/qdrant-x86_64-pc-windows-msvc.zip'
    Invoke-WebRequest -Uri $url -OutFile $zip
    Expand-Archive -LiteralPath $zip -DestinationPath $bin -Force
    $exe = Get-ChildItem -LiteralPath $bin -Recurse -Filter qdrant.exe -File | Select-Object -First 1
    if (!$exe) { throw 'Qdrant executable not found in the downloaded archive.' }
}
$storage = Join-Path $root 'storage'
New-Item -ItemType Directory -Force $storage | Out-Null
$env:QDRANT__SERVICE__HOST = '127.0.0.1'
$env:QDRANT__SERVICE__HTTP_PORT = '6333'
$env:QDRANT__STORAGE__STORAGE_PATH = $storage
Push-Location $exe.DirectoryName
try { & $exe.FullName } finally { Pop-Location }
