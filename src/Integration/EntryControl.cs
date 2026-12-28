using System;
using System.Collections.Generic;
using System.Globalization;
using BepInEx.Configuration;

namespace ModSettings;

// Registered pages keep their original BepInEx entries and SettingChanged events.
internal sealed class EntryControl {
    internal ConfigEntryBase Entry {get;}
    internal bool Toggle => Entry.SettingType==typeof(bool);
    readonly object[] choices;
    readonly double low,high,step;
    readonly bool ranged;
    readonly string unit;

    internal static EntryControl Create(ConfigEntryBase entry,double step,string unit)
        => new EntryControl(entry,step,unit);

    EntryControl(ConfigEntryBase entry,double increment,string suffix){
        Entry=entry??throw new ArgumentNullException(nameof(entry));
        var type=entry.SettingType;
        var limits=entry.Description?.AcceptableValues;
        bool numeric=type==typeof(int)||type==typeof(float)||type==typeof(double);
        unit=suffix??"";
        if(!double.IsFinite(increment)||increment<0)
            throw new ArgumentException("Step must be finite and non-negative.");
        if(!numeric && (unit.Length!=0||increment!=0))
            throw new ArgumentException("Units and steps require a numeric setting.");
        if(!type.IsInstanceOfType(entry.DefaultValue)||!type.IsInstanceOfType(entry.BoxedValue)||
           !Finite(entry.DefaultValue)||!Finite(entry.BoxedValue))
            throw new ArgumentException("Missing or non-finite configuration value.");
        if(limits!=null && (!limits.IsValid(entry.DefaultValue)||!limits.IsValid(entry.BoxedValue)))
            throw new ArgumentException("The current or default value is outside the declared limits.");

        Array list=null;
        switch(limits){
            case AcceptableValueList<bool> b:
                if(!b.IsValid(true)||!b.IsValid(false))throw new ArgumentException("A toggle must allow both values.");
                return;
            case AcceptableValueList<string> l: list=l.AcceptableValues;break;
            case AcceptableValueList<int> l: list=l.AcceptableValues;break;
            case AcceptableValueList<float> l: list=l.AcceptableValues;break;
            case AcceptableValueList<double> l: list=l.AcceptableValues;break;
            case AcceptableValueRange<int> r: low=r.MinValue;high=r.MaxValue;ranged=true;break;
            case AcceptableValueRange<float> r: low=r.MinValue;high=r.MaxValue;ranged=true;break;
            case AcceptableValueRange<double> r: low=r.MinValue;high=r.MaxValue;ranged=true;break;
            case null:
                if(Toggle)return;
                if(type.IsEnum && !type.IsDefined(typeof(FlagsAttribute),false))list=Enum.GetValues(type);
                else if(!numeric)throw new ArgumentException("Expected bool, number, non-flags enum or a string list.");
                else if(type==typeof(int)){low=int.MinValue;high=int.MaxValue;}
                else if(type==typeof(float)){low=float.MinValue;high=float.MaxValue;}
                else{low=double.MinValue;high=double.MaxValue;}
                break;
            default:throw new ArgumentException("Unsupported configuration constraint.");
        }
        if(list!=null){
            if(increment!=0)throw new ArgumentException("Lists use a zero step.");
            // Keep declaration order, skipping duplicate values and enum aliases.
            var distinct=new List<object>();
            var seen=new HashSet<object>();
            foreach(object value in list){
                if(!type.IsInstanceOfType(value)||!Finite(value))
                    throw new ArgumentException("Invalid choice.");
                if(seen.Add(value))distinct.Add(value);
            }
            if(!seen.Contains(entry.DefaultValue)||!seen.Contains(entry.BoxedValue))
                throw new ArgumentException("The current or default value is not among the choices.");
            choices=distinct.ToArray();
            return;
        }
        if(!double.IsFinite(low)||!double.IsFinite(high)||low>=high)
            throw new ArgumentException("Invalid numeric range.");
        step=increment==0?(type==typeof(int)?1:.1):increment;
        if(type==typeof(int) && (step!=Math.Truncate(step)||step>int.MaxValue))
            throw new ArgumentException("Integer step must be a positive Int32.");
        if(type==typeof(float) && (step>float.MaxValue||(float)step==0))
            throw new ArgumentException("Step is outside the Float32 range.");
    }

    static bool Finite(object v)=>v switch {
        float f=>float.IsFinite(f), double d=>double.IsFinite(d), _=>true
    };

    internal string Display()=>DisplayFor(false);
    internal string DisplayFor(bool english){
        object value=Entry.BoxedValue;
        if(value is bool on)return english?(on?"On":"Off"):(on?"开启":"关闭");
        if(value is not (float or double or int))return value?.ToString()??"—";
        if(!Finite(value))return "—";
        double n=Convert.ToDouble(value);
        if(unit=="%"){
            if(Math.Abs(n)>double.MaxValue/100)return n.ToString("G15",CultureInfo.InvariantCulture)+"×";
            n*=100;
        }
        return n.ToString(value is float?"G7":"G15",CultureInfo.InvariantCulture)+unit;
    }

    internal float Ratio(){
        if(!ranged)return 0;
        double n=Convert.ToDouble(Entry.BoxedValue);
        if(!double.IsFinite(n))return 0;
        double span=high-low;
        double ratio=double.IsFinite(span)?(n-low)/span:(n/2-low/2)/(high/2-low/2);
        return (float)Math.Clamp(ratio,0,1);
    }

    internal void Apply(int dir){
        if(dir==0){Entry.BoxedValue=Entry.DefaultValue;return;}
        if(dir!=1&&dir!=-1)throw new ArgumentOutOfRangeException(nameof(dir));
        object value=Entry.BoxedValue;
        if(Toggle){Entry.BoxedValue=!(bool)value;return;}
        if(choices!=null){
            int i=Array.IndexOf(choices,value);
            if(i<0)i=dir>0?-1:0;
            Entry.BoxedValue=choices[(i+dir+choices.Length)%choices.Length];
            return;
        }
        if(!Finite(value)){Entry.BoxedValue=Entry.DefaultValue;return;}
        double n=Convert.ToDouble(value);
        double next=n+dir*step;
        // Avoid accumulated rounding errors on common decimal slider increments.
        if(value is not int && (n==0||Math.Abs(n)>=1e-12)&&Math.Abs(n)<1e20&&step>=1e-12&&step<1e20){
            var culture=CultureInfo.InvariantCulture;
            var current=decimal.Parse(((IFormattable)value).ToString("R",culture),NumberStyles.Float,culture);
            var increment=decimal.Parse(step.ToString("R",culture),NumberStyles.Float,culture);
            next=(double)(current+dir*increment);
        }
        next=Math.Clamp(next,low,high);
        if(value is int)Entry.BoxedValue=(int)next;
        else if(value is float)Entry.BoxedValue=(float)next;
        else Entry.BoxedValue=next;
    }
}
