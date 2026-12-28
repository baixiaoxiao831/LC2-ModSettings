$ErrorActionPreference="Stop"
$s=Get-Content "$PSScriptRoot/../src/Menu/Settings.cs" -Raw
$nav=(Get-Content "$PSScriptRoot/../src/Menu/Catalog.cs" -Raw).Split("internal static class TabNav")[1]
$shoulder=$s.Substring($s.IndexOf("        int shoulderFrame"),$s.IndexOf("        public void Frame")-$s.IndexOf("        int shoulderFrame"))
Add-Type -TypeDefinition @"
using System;
internal static class TabNav $nav
public class CheckPad{
 static class Time{public static int frameCount;}
 static class Application{public static bool isFocused=true;}
 static class logger{public static void LogInfo(string s){}}
 bool ready=true,open,allowed=true;
 int count=4,blockFrame=-1;
 class UI{public int CurSelectMainTag;}
 UI ui=new UI();
 bool Available()=>allowed;
 void Enter(){open=true;}
 void Leave(int n){open=false;ui.CurSelectMainTag=n;}
 $shoulder
 int Active=>open?count:ui.CurSelectMainTag;
 void Run(){
   foreach(int d in new[]{1,-1})for(int i=0;i<50;i++){
     Time.frameCount++;
     int expected=(Active+d+5)%5;
     if(!Shoulder(d))ui.CurSelectMainTag+=d;
     if(!Shoulder(d)||Active!=expected)throw new Exception("double input");
   }
   allowed=false;Time.frameCount++;
   if(Shoulder(-1)||open)throw new Exception("guard");
   allowed=true;Application.isFocused=false;Time.frameCount++;
   if(Shoulder(-1)||open)throw new Exception("focus");
   var pos=TabNav.Place(1600,900,406,1193,134,190,60,9);
   if(pos.x!=1202||pos.y!=104)throw new Exception("position");
 }
 public static string Test(){new CheckPad().Run();return "PASS 100 transitions, duplicate events, guards, alignment";}
}
"@
[CheckPad]::Test()
