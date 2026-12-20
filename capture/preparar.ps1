$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$dest=Join-Path $PSScriptRoot 'dist'
dotnet publish TigerStream.csproj -c Release -r win-x64 --self-contained true -o $dest
if($LASTEXITCODE -ne 0){throw 'Falha na compilacao .NET'}
# Download the official FFmpeg build only for local testing. No separate installer.
$url='https://github.com/GyanD/codexffmpeg/releases/download/8.1.2/ffmpeg-8.1.2-full_build.zip'
$zip=Join-Path $env:TEMP ('TigerStream-ffmpeg-'+[guid]::NewGuid()+'.zip')
$folder=$zip+'.dir'
try{
 if(!(Test-Path "$dest\ffmpeg.exe")){
  Invoke-WebRequest -UseBasicParsing $url -OutFile $zip
  Expand-Archive $zip -DestinationPath $folder
  $exe=Get-ChildItem $folder -Recurse -Filter ffmpeg.exe | Select-Object -First 1
  if(!$exe){throw 'FFmpeg ausente'}
  Copy-Item $exe.FullName $dest
 }
 $filters=(& "$dest\ffmpeg.exe" -hide_banner -filters | Out-String)
 if($filters -notmatch 'gfxcapture'){throw 'FFmpeg sem captura nativa gfxcapture'}
 Write-Host "Teste: $dest\TigerStream.exe" -ForegroundColor Green
}finally{Remove-Item $zip,$folder -Force -Recurse -ErrorAction SilentlyContinue}
