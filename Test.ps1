$ErrorActionPreference='Stop'
$work=Join-Path ([IO.Path]::GetTempPath()) ('SilverBell-test-'+[guid]::NewGuid().ToString("N"))
Copy-Item (Join-Path $PSScriptRoot 'source') $work -Recurse
Push-Location $work
function Invoke-TestStep([string]$tool,[string[]]$parameters=@()){
 & $tool @parameters
 if($LASTEXITCODE -ne 0){throw "$tool exited $LASTEXITCODE"}
}
try {
 $compiler="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
 Copy-Item (Join-Path $PSScriptRoot 'setup\WindowState*.cs') $work
 Invoke-TestStep $compiler @('/nologo','WindowStateTest.cs','WindowState.cs')
 Invoke-TestStep '.\WindowStateTest.exe'
 Invoke-TestStep $compiler @('/nologo','/r:System.Web.Extensions.dll','CapsuleTest.cs','Capsule.cs')
 Invoke-TestStep '.\CapsuleTest.exe'
 Invoke-TestStep $compiler @('/nologo','BellLayoutTest.cs','BellLayout.cs')
 Invoke-TestStep '.\BellLayoutTest.exe'
 Invoke-TestStep $compiler @('/nologo','GreetingClockTest.cs','GreetingClock.cs')
 Invoke-TestStep '.\GreetingClockTest.exe'
 Invoke-TestStep '.\build.cmd'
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
 & (Join-Path $PSScriptRoot 'Verify.ps1') -Root $PSScriptRoot
}finally{Pop-Location;Write-Host "Test files: $work"}

