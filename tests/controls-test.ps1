$ErrorActionPreference='Stop'
$core=(Resolve-Path "$env:LC2_GAME_DIR/BepInEx/core/BepInEx.Core.dll").Path
[void][Reflection.Assembly]::LoadFrom($core)
$source=Get-Content "$PSScriptRoot/../src/Integration/EntryControl.cs" -Raw -Encoding utf8
$test=@'
public static class EntryControlTest {
    enum Mode { A=0, Alias=0, B=5, C=9 }
    [Flags] enum Flags { A=1, B=2 }
    static int checks;
    static void Check(bool condition,string name){
        if(!condition)throw new Exception(name);
        checks++;
    }
    static void Invalid(ConfigEntryBase entry,double step=0,string unit=null){
        try{EntryControl.Create(entry,step,unit);}
        catch(ArgumentException){checks++;return;}
        throw new Exception("Accepted invalid input: "+entry?.Definition.Key);
    }
    public static int Run(string path){
        var file=new ConfigFile(path,false){SaveOnConfigSet=false};
        ConfigEntry<T> Bind<T>(string key,T value,AcceptableValueBase limits=null)
            => file.Bind("Example",key,value,new ConfigDescription(key,limits));
        var e=Bind("Enabled",false);
        int changes=0;
        e.SettingChanged+=(_,_)=>changes++;
        var c=EntryControl.Create(e,0,null);
        Check(c.Entry==e&&c.Toggle&&c.Display()=="关闭"&&c.Ratio()==0,"bool");
        c.Apply(1);Check(e.Value&&c.Display()=="开启"&&changes==1,"change");
        c.Apply(0);Check(!e.Value&&changes==2,"reset");
        var i=Bind("Count",2,new AcceptableValueRange<int>(0,4));
        c=EntryControl.Create(i,3," px");
        Check(!c.Toggle&&c.Ratio()==.5f&&c.Display()=="2 px","range");
        c.Apply(1);Check(i.Value==4&&c.Ratio()==1,"cap");
        c.Apply(-1);c.Apply(-1);Check(i.Value==0&&c.Ratio()==0,"floor");
        c.Apply(0);Check(i.Value==2,"integer reset");
        var j=Bind("Overflow",int.MaxValue);
        c=EntryControl.Create(j,0,null);c.Apply(1);Check(j.Value==int.MaxValue,"int max");
        j.Value=int.MinValue;c.Apply(-1);Check(j.Value==int.MinValue,"int min");
        var f=Bind("Scale",1f,new AcceptableValueRange<float>(.1f,1.5f));
        c=EntryControl.Create(f,.05,"%");
        c.Apply(1);Check(f.Value==1.05f&&c.Display()=="105%","percentage");
        for(int k=0;k<20;k++)c.Apply(-1);
        Check(f.Value==.1f&&c.Display()=="10%","float floor");
        for(int k=0;k<20;k++)c.Apply(1);
        Check(f.Value==1.1f&&c.Display()=="110%","float increments");
        var d=Bind("Rate",0d); c=EntryControl.Create(d,0,null);
        for(int k=0;k<10;k++)c.Apply(1);
        Check(d.Value==1d&&c.Display()=="1"&&c.Ratio()==0,"default double step");
        var wide=Bind("Wide",0d,new AcceptableValueRange<double>(double.MinValue,double.MaxValue));
        c=EntryControl.Create(wide,double.MaxValue,"");
        Check(c.Ratio()==.5f,"wide ratio");c.Apply(1);c.Apply(1);
        Check(wide.Value==double.MaxValue&&c.Ratio()==1,"double clamp");
        var mode=Bind("Selection",Mode.A);
        c=EntryControl.Create(mode,0,null);c.Apply(-1);
        Check(mode.Value==Mode.C&&c.Display()=="C","enum wrap");
        c.Apply(1);c.Apply(1);Check(mode.Value==Mode.B,"enum alias");
        var s=Bind("Strings","蓝",new AcceptableValueList<string>("红","蓝","蓝","绿"));
        c=EntryControl.Create(s,0,null);c.Apply(1);
        Check(s.Value=="绿"&&c.Display()=="绿","string list");
        c.Apply(1);Check(s.Value=="红","string wrap");c.Apply(0);Check(s.Value=="蓝","string reset");
        var l=Bind("Numbers",7,new AcceptableValueList<int>(7,2,5));
        c=EntryControl.Create(l,0,null);c.Apply(1);Check(l.Value==2&&c.Ratio()==0,"int list");
        var fl=Bind("Floats",.5f,new AcceptableValueList<float>(.5f,.7f));
        c=EntryControl.Create(fl,0,"%");c.Apply(-1);Check(c.Display()=="70%","float list");
        var dl=Bind("Doubles",.3d,new AcceptableValueList<double>(.3d,.1d));
        c=EntryControl.Create(dl,0,null);c.Apply(1);Check(dl.Value==.1d,"double list");
        Invalid(null);Invalid(Bind("Raw","free"));Invalid(Bind("Mask",Flags.A));
        Invalid(i,.5);Invalid(s,1);Invalid(e,0,"x");Invalid(d,-1);Invalid(d,double.NaN);
        Invalid(f,double.MaxValue);Invalid(d,double.PositiveInfinity);
        Invalid(Bind("Bad",double.NaN));Invalid(Bind("BadRange",.5f,new AcceptableValueRange<float>(0,float.PositiveInfinity)));
        return checks;
    }
}
'@
Add-Type -TypeDefinition ($source+"`n"+$test) -ReferencedAssemblies @("$PSHOME/ref/netstandard.dll","$PSHOME/ref/System.Collections.dll",$core)
$cfg=Join-Path $PSScriptRoot ('controls-'+[guid]::NewGuid().ToString('N')+'.cfg')
$count=[ModSettings.EntryControlTest]::Run($cfg)
if(Test-Path -LiteralPath $cfg){throw 'Unexpected direct save'}
"PASS $count BepInEx control checks, updates, reset, validation and no explicit save"
