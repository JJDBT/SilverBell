@echo off
cd /d "%~dp0"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /optimize+ /target:exe /main:ScreenTest /out:ScreenTest.exe ScreenTest.cs /r:System.Web.Extensions.dll /resource:pet.png,pet.png /resource:extra.png,extra.png /resource:blink.png,blink.png /resource:half.png,half.png Cels.cs KeyRhythm.cs Blink.cs Dragon.cs Usage.cs Dock.cs Speech.cs Motion.cs BubbleEase.cs Limits.cs Extras.cs SelectedChat.cs RateWindow.cs Meter.cs Companion.cs Home.cs BondBook.cs GreetingClock.cs Capsule.cs Surprises.cs Bond.cs Journal.cs Presence.cs Chimes.cs Stage.cs Studio.cs /resource:atlas.png,atlas.png Originals.cs  /resource:Album\10.png,orig10 /resource:Album\11.png,orig11 /resource:Album\12.png,orig12 /resource:Album\13.png,orig13 /resource:Album\14.png,orig14 /resource:Album\15.png,orig15 /resource:Album\2.png,orig2 /resource:Album\3.png,orig3 /resource:Album\4.png,orig4 /resource:Album\5.png,orig5 /resource:Album\7.png,orig7 /resource:Album\8.png,orig8 /resource:Album\9.png,orig9 CelTiming.cs Reactions.cs Plugin.cs HostInfo.cs Recall.cs Composer.cs BellLayout.cs /r:"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\WPF\WindowsBase.dll" /r:"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\WPF\UIAutomationClient.dll" /r:"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\WPF\UIAutomationTypes.dll"




