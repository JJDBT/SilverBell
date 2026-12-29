$ErrorActionPreference='Stop'
$work=Join-Path ([IO.Path]::GetTempPath()) ('SilverBell-test-'+[guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory -Path $work|Out-Null
foreach($inputFile in 'source/*.cs','source/*.cmd','source/pet.png','source/extra.png','fixtures/session.json','fixtures/frames.json'){
 Copy-Item (Join-Path $PSScriptRoot $inputFile) $work
}
Push-Location $work
function Invoke-TestStep([string]$tool,[string[]]$parameters=@()){
 & $tool @parameters
 if($LASTEXITCODE -ne 0){throw "$tool exited $LASTEXITCODE"}
}
try {
 $compiler="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
 Invoke-TestStep $compiler @('/nologo','/r:System.Web.Extensions.dll','CapsuleTest.cs','Capsule.cs')
 Invoke-TestStep '.\CapsuleTest.exe'
 Invoke-TestStep $compiler @('/nologo','BellLayoutTest.cs','BellLayout.cs')
 Invoke-TestStep '.\BellLayoutTest.exe'
 Invoke-TestStep $compiler @('/nologo','GreetingClockTest.cs','GreetingClock.cs')
 Invoke-TestStep '.\GreetingClockTest.exe'
 Invoke-TestStep $compiler @('/nologo','/r:System.Web.Extensions.dll','FramePlayerTests.cs','FramePlayer.cs')
 Invoke-TestStep '.\FramePlayerTests.exe'
 $sample=Get-Content (Join-Path $PSScriptRoot 'fixtures/frames.json') -Raw|ConvertFrom-Json
 $pack=New-Item -ItemType Directory (Join-Path $work 'synthetic-pack')
 foreach($png in $sample.files.psobject.Properties){
  [IO.File]::WriteAllBytes((Join-Path $pack.FullName $png.Name),[Convert]::FromBase64String($png.Value))
 }
 $sample.manifest|ConvertTo-Json -Depth 10|Set-Content (Join-Path $pack.FullName 'manifest.json') -Encoding Ascii
 & (Join-Path $PSScriptRoot 'tools/Test-Animation.ps1') -Pack $pack.FullName
 $checker=Join-Path $PSScriptRoot 'tools/Test-Animation.ps1'
 $to=Join-Path $work 'LocalAppData\SilverBell\animations\v1'
 $digest=(Get-FileHash (Join-Path $pack.FullName 'manifest.json')).Hash
 Set-Content (Join-Path $pack.FullName 'unlisted.txt') 'not a frame'
 & $checker -Pack $pack.FullName -ImportTo $to -ExpectedManifestSha256 $digest
 if((Test-Path "$to\unlisted.txt") -or (Get-FileHash "$to\manifest.json").Hash -ne $digest){throw 'Invalid staged pack'}
 function Expect-Rejection($target,$hash){
  try{& $checker -Pack $pack.FullName -ImportTo $target -ExpectedManifestSha256 $hash}
  catch{return}
  throw "Import accepted invalid case $target"
 }
 Expect-Rejection $to $digest
 Expect-Rejection "$to-bad" ('0'*64)
 New-Item -ItemType HardLink -Path "$work\duplicate.png" -Target "$($pack.FullName)\a.png"|Out-Null
 Expect-Rejection "$to-bad" $digest
 [IO.File]::WriteAllBytes("$($pack.FullName)\b.png",@(0))
 if((Get-FileHash "$to\b.png").Hash -eq (Get-FileHash "$($pack.FullName)\b.png").Hash){throw 'Linked rather than copied'}
 if(Test-Path "$to-bad"){throw 'Partial import exposed'}
 Write-Host 'PASS pinned private import, whitelist, hard links rejected, no overwrite'
 Invoke-TestStep '.\build.cmd'
 $lab=Join-Path $work 'SilverBellHostTest'
 New-Item -ItemType Directory $lab | Out-Null
 $testBuild=([IO.File]::ReadAllText((Join-Path $work 'build.cmd'))).Replace('/target:winexe','/target:winexe /define:SILVER_HOST_TEST').Replace('/out:DragonDock.exe','/out:SilverBellHostTest\DragonDock.exe')
 if(!$testBuild.Contains('SILVER_HOST_TEST') -or !$testBuild.Contains('SilverBellHostTest\DragonDock.exe')){throw 'Test-only compile flag missing'}
 [IO.File]::WriteAllText((Join-Path $work 'host-test.cmd'), $testBuild)
 Invoke-TestStep '.\host-test.cmd'
 Invoke-TestStep 'python' @((Join-Path $PSScriptRoot 'tools/check-lifetime.py'),(Join-Path $lab 'DragonDock.exe'))
 $assembly=[Reflection.Assembly]::Load([IO.File]::ReadAllBytes((Join-Path $work 'DragonDock.exe')))
 $resources=$assembly.GetManifestResourceNames()
 if($resources.Count -ne 2 -or 'pet.png' -notin $resources -or 'extra.png' -notin $resources){
  throw 'Unexpected embedded character resources'
 }
 Invoke-TestStep '.\check.cmd'
 Invoke-TestStep '.\Check.exe'
 Invoke-TestStep '.\screen.cmd'
 Invoke-TestStep '.\ScreenTest.exe'
 Invoke-TestStep '.\probe.cmd'
 Invoke-TestStep '.\Probe.exe'
 Invoke-TestStep '.\limits.cmd'
 Invoke-TestStep '.\LimitTests.exe'
 Invoke-TestStep $compiler @('/nologo','RateTest.cs','RateWindow.cs')
 Invoke-TestStep '.\RateTest.exe'
 Invoke-TestStep $compiler @('/nologo','TimingTest.cs','CelTiming.cs')
 Invoke-TestStep '.\TimingTest.exe'
 & (Join-Path $PSScriptRoot 'setup/Build.ps1') -Test -Output (Join-Path $work 'dist')
}finally{Pop-Location;Write-Host "Test files: $work"}

