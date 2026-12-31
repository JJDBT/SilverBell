@echo off
cd /d "%~dp0"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /optimize+ /define:SILVER_TEST /target:exe /main:Check /out:Check.exe Release.cs Check.cs ThinkTest.cs Behavior.cs BondTests.cs /r:System.Web.Extensions.dll /resource:pet.png,pet.png /resource:extra.png,extra.png FramePlayer.cs Character.cs Dragon.cs Usage.cs Dock.cs Speech.cs Motion.cs BubbleEase.cs Limits.cs Extras.cs SelectedChat.cs RateWindow.cs Meter.cs Companion.cs Home.cs BondBook.cs GreetingClock.cs Capsule.cs Surprises.cs Bond.cs Journal.cs Presence.cs Chimes.cs Stage.cs Studio.cs CelTiming.cs Reactions.cs Plugin.cs HostInfo.cs LocalBridge.cs Recall.cs Composer.cs BellLayout.cs /r:"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\WPF\WindowsBase.dll" /r:"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\WPF\UIAutomationClient.dll" /r:"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\WPF\UIAutomationTypes.dll"



