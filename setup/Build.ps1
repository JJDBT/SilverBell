param([switch]$Test,[switch]$ReuseWatcher)
$ErrorActionPreference="Stop"
Push-Location (Split-Path -Parent $PSScriptRoot)
try {
 if(!$ReuseWatcher){
 & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /optimize+ /define:WATCHER /out:plugins\silverbell\bin\SilverBellWindow.exe source\HostInfo.cs setup\WindowState.cs setup\WindowWatch.cs
 if($LASTEXITCODE){throw "watcher build failed"}
 }
 $params=@('/nologo','/optimize+','/r:System.Web.Extensions.dll')
 $bundle=@('.agents/plugins/marketplace.json','plugins/silverbell/.codex-plugin/plugin.json','plugins/silverbell/assets/silverbell.png','plugins/silverbell/bin/DragonDock.exe','plugins/silverbell/bin/SilverBellWindow.exe','plugins/silverbell/skills/silverbell/SKILL.md')
 foreach($item in $bundle){$params+="/resource:$($item.Replace('/','\')),pkg/$item"}
 if($Test){$params+=@('/target:exe','/main:Tester','/out:..\SetupCheck.exe','setup\SetupCheck.cs')}
 else{$params+=@('/target:winexe','/out:..\SilverBell-Setup.exe')}
 $params+=@('setup\Setup.cs','setup\Window.cs','setup\Activation.cs')
 & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" @params
 if($LASTEXITCODE){throw 'compile failed'}
}finally{Pop-Location}

