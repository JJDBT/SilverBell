param([switch]$Test,[string]$Output,[string]$Animations)
$ErrorActionPreference='Stop'
$repo=Split-Path -Parent $PSScriptRoot
$work=Join-Path ([IO.Path]::GetTempPath()) ("SilverBell-build-"+[guid]::NewGuid().ToString('N'))
$stage=Join-Path $work 'stage'
$plugin=Join-Path $stage 'plugins\silverbell'
$version=[regex]::Match((Get-Content "$repo\source\Release.cs" -Raw),'Version="(\d+\.\d+\.\d+)"').Groups[1].Value
if(!$version){throw 'Missing release version'}
if($Animations){$Animations=(Resolve-Path -LiteralPath $Animations -ErrorAction Stop).Path}
if(!$Output){$Output=Join-Path $repo 'dist'}
New-Item -Type Directory -Path "$plugin\bin" -Force|Out-Null
New-Item -Type Directory -Path $Output -Force|Out-Null
$Output=(Resolve-Path $Output).Path
$target=Join-Path $Output "SilverBell-$version-windows-x64.exe"
if(Test-Path -LiteralPath $target){throw "Use a fresh output directory: $target"}
$cc="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
function Compile([string[]]$arguments){
 & $cc /nologo /optimize+ @arguments
 if($LASTEXITCODE){throw 'Compiler failed'}
}
Push-Location $repo
try{
 # Never sweep unreviewed files into an installer from a developer checkout.
 foreach($name in '.agents/plugins/marketplace.json','plugins/silverbell/.codex-plugin/plugin.json',
                  'plugins/silverbell/.mcp.json','plugins/silverbell/assets/silverbell.png','plugins/silverbell/skills/silverbell/SKILL.md'){
  $dest=Join-Path $stage $name
  New-Item -Type Directory -Path (Split-Path $dest) -Force|Out-Null
  Copy-Item -LiteralPath (Join-Path $repo $name) -Destination $dest
 }
 $metadata="$plugin\.codex-plugin\plugin.json"
 $json=Get-Content $metadata -Raw -Encoding UTF8|ConvertFrom-Json
 $json.version=$version
 [IO.File]::WriteAllText($metadata,($json|ConvertTo-Json -Depth 15),(New-Object Text.UTF8Encoding($false)))
 # No tracked or previously built executable enters this directory.
 New-Item -Type Directory "$work\src"|Out-Null
 Copy-Item source\*.cs,source\build.cmd,source\pet.png,source\extra.png "$work\src"
 & "$work\src\build.cmd"
 if($LASTEXITCODE){throw 'Pet build failed'}
 Copy-Item "$work\src\DragonDock.exe" "$plugin\bin"
 & .\Verify.ps1 -Root $stage -ExpectedVersion $version
 if($LASTEXITCODE){throw 'Staged verification failed'}
 $params=@('/r:System.Web.Extensions.dll','source\Release.cs','setup\Setup.cs','setup\Window.cs','setup\Activation.cs','setup\Follow.cs','/r:Microsoft.CSharp.dll')
 $bundle=Get-ChildItem -LiteralPath $stage -File -Recurse -Force
 foreach($item in $bundle){
  $relative=$item.FullName.Substring($stage.Length+1).Replace('\','/')
  $params+="/resource:$($item.FullName),pkg/$relative"
 }
 if($Test){
  Compile (@('/target:exe','/define:SETUP_TEST','/main:Tester',"/out:$work\SetupCheck.exe",'setup\SetupCheck.cs')+$params)
  & "$work\SetupCheck.exe"
  if($LASTEXITCODE){throw 'Isolated setup check failed'}
 }
 if($Animations){
  $frames=Join-Path $plugin 'bin\animations'
  python tools/runtime-pack.py $Animations $frames
  if($LASTEXITCODE){throw 'Release animation digest mismatch'}
  $assets=@(Get-ChildItem -LiteralPath $frames -File -Recurse)
  if($assets.Count -ne 995){throw 'Unexpected runtime pack'}
  $marker=Join-Path $plugin 'bin\use-bundled-art'
  [IO.File]::WriteAllText($marker,'R2-P5b')
  $assets+=Get-Item -LiteralPath $marker
  $bundle=@($bundle)+$assets
  # The compiler response file avoids the command-line length limit.
  $rows=foreach($item in $assets){
   $relative=$item.FullName.Substring($stage.Length+1).Replace('\','/')
   '/resource:"'+$item.FullName+'",pkg/'+$relative
  }
  $rsp=Join-Path $work 'frames.rsp'
  [IO.File]::WriteAllLines($rsp,[string[]]$rows,[Text.Encoding]::UTF8)
  $params+="@$rsp"
 }
 Compile (@('/target:winexe','/platform:x64',"/out:$work\Setup.exe")+$params)
 $exe=[Reflection.Assembly]::Load([IO.File]::ReadAllBytes("$work\Setup.exe"))
 if($exe.GetName().Version.ToString(3) -ne $version -or $exe.GetManifestResourceNames().Count -ne $bundle.Count){throw 'Invalid installer metadata'}
 $extract=Join-Path $work 'extracted'
 foreach($item in $bundle){
  $rel=$item.FullName.Substring($stage.Length+1)
  $path=Join-Path $extract $rel
  New-Item -Type Directory -Path (Split-Path $path) -Force|Out-Null
  $src=$exe.GetManifestResourceStream('pkg/'+$rel.Replace('\','/'))
  $dst=[IO.File]::Create($path)
  try{$src.CopyTo($dst)}finally{$dst.Dispose();$src.Dispose()}
  if((Get-FileHash $path).Hash -ne (Get-FileHash $item.FullName).Hash){throw "Embedded file mismatch $rel"}
 }
 if($Animations){
  $bin=Join-Path $extract 'plugins\silverbell\bin'
  python tools/runtime-pack.py "$bin\animations"
  if($LASTEXITCODE){throw 'Extracted animations mismatch'}
  & .\tools\Test-Animation.ps1 -Pack "$bin\animations"
  if($env:GITHUB_ACTIONS -eq 'true'){
   python tools/check-bridge.py (Join-Path $extract 'plugins\silverbell')
   if($LASTEXITCODE){throw 'Packaged MCP endpoint failed'}
   if(!(Test-Path "$bin\use-bundled-art")){throw 'Missing bundled art preference'}
   $env:SILVERBELL_ANIMATIONS=$null
   $env:CODEX_HOME=Join-Path $work 'empty-profile'
   $preview=Start-Process -FilePath "$bin\DragonDock.exe" -ArgumentList '--preview' -WorkingDirectory $work -WindowStyle Hidden -PassThru
   if(!$preview.WaitForExit(30000) -or $preview.ExitCode -ne 0 -or !(Test-Path "$work\preview.png")){throw 'Packaged Windows preview failed'}
   Write-Host 'PASS packaged Windows preview'
  }
  Write-Host "PASS full payload ($($bundle.Count) files) at $extract"
 }
 & .\Verify.ps1 -Root $extract -ExpectedVersion $version
 if($LASTEXITCODE){throw 'Extracted verification failed'}
 Copy-Item "$work\Setup.exe" $target
 $hash=(Get-FileHash $target).Hash
 "$hash  $(Split-Path $target -Leaf)"|Set-Content "$target.sha256" -Encoding Ascii
 Write-Host "PASS fresh Windows installer $target $hash"
}finally{Pop-Location}
