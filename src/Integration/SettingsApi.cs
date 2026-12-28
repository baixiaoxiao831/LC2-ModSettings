using System;
using System.Collections.Generic;
using System.Threading;
using BepInEx.Configuration;

namespace ModSettings;

/// <summary>Opt-in BepInEx settings pages. Registration never creates or rewrites a config entry.</summary>
public static class SettingsApi {
    public static int ApiVersion => 1;
    [ThreadStatic] static string lastError;
    public static string LastError => lastError ?? "";
    internal static Action<string> Warning;
    const int PerPage=7;
    static readonly object gate=new();
    static readonly List<Group[]> pages=new();
    static readonly Group empty=new("模组设置","","尚未加载提供设置的模组。");
    static readonly Group emptyEnglish=new("Mod Settings","","No mods with settings are loaded.");
    static int revision;
    internal static int Revision=>Volatile.Read(ref revision);

    public static bool RegisterPage(string pluginGuid,string pageId,string title,string description,
        params ConfigEntryBase[] entries) =>
        RegisterPageEx(pluginGuid,pageId,title,description,entries,null,null,null);

    public static bool RegisterPageEx(string pluginGuid,string pageId,string title,string description,
        ConfigEntryBase[] entries,string[] labels,double[] steps,string[] units){
        lastError="";
        try {
            ValidateId(pluginGuid,nameof(pluginGuid));
            ValidateId(pageId,nameof(pageId));
            title=OneLine(title);
            if(title.Length==0)throw new ArgumentException("Missing page title.");
            if(entries==null || entries.Length==0)throw new ArgumentException("Provide at least one bound entry.");
            int n=entries.Length;
            if((labels!=null && labels.Length!=n)||(steps!=null && steps.Length!=n)||(units!=null && units.Length!=n))
                throw new ArgumentException("Metadata arrays must be null or match the entry count.");
            string info=OneLine(description);
            var blocks=new Group[1+(n-1)/PerPage];
            var keys=new HashSet<ConfigDefinition>();
            ConfigFile file=null;
            for(int part=0;part<blocks.Length;part++){
                int start=part*PerPage;
                var rows=new Option[Math.Min(PerPage,n-start)];
                for(int j=0;j<rows.Length;j++){
                    int i=start+j;
                    var entry=entries[i]??throw new ArgumentException($"Missing entry at index {i}.");
                    file??=entry.ConfigFile;
                    if(file==null || !ReferenceEquals(file,entry.ConfigFile) ||
                        !file.ContainsKey(entry.Definition) || !ReferenceEquals(file[entry.Definition],entry))
                        throw new ArgumentException($"Entry {i} is unbound or belongs to another config file.");
                    if(!keys.Add(entry.Definition))throw new ArgumentException($"Duplicate entry at index {i}.");
                    var label=OneLine(labels?[i]);
                    if(label.Length==0)label=OneLine(entry.Definition.Key);
                    var control=EntryControl.Create(entry,steps?[i]??0,OneLine(units?[i],false));
                    rows[j]=new Option(entry.Definition.Section,entry.Definition.Key,label,
                        OneLine(entry.Description?.Description)){Control=control};
                }
                var name=blocks.Length==1?title:$"{title}  {part+1}/{blocks.Length}";
                blocks[part]=new Group(name,pluginGuid,info,rows){PageId=pageId,Part=part};
            }
            // Publish all subpages together. A failed replacement leaves the previous registration intact.
            lock(gate){
                int i=IndexOf(pluginGuid,pageId);
                if(i<0)pages.Add(blocks);else pages[i]=blocks;
                Interlocked.Increment(ref revision);
            }
            return true;
        } catch(Exception ex){
            lastError=ex.Message;
            try{ Warning?.Invoke("Mod settings page rejected ("+OneLine(pluginGuid)+"/"+OneLine(pageId)+"): "+lastError); }catch{}
            return false;
        }
    }
    public static bool UnregisterPage(string pluginGuid,string pageId){
        lastError="";
        lock(gate){
            int i=IndexOf(pluginGuid,pageId);
            if(i<0){lastError="Page not registered.";return false;}
            pages.RemoveAt(i);
            Interlocked.Increment(ref revision);
            return true;
        }
    }
    static void ValidateId(string id,string name){
        if(string.IsNullOrWhiteSpace(id)||id.Trim()!=id)throw new ArgumentException("Invalid "+name);
        foreach(char c in id)if(char.IsControl(c))throw new ArgumentException("Invalid "+name);
    }
    static string OneLine(string value,bool trim=true){
        var line=(value??"").Replace('\r',' ').Replace('\n',' ').Replace('\t',' ');
        return trim?line.Trim():line;
    }
    static int IndexOf(string owner,string id) => pages.FindIndex(p=>p[0].Id==owner && p[0].PageId==id);
    internal static Group[] Snapshot(bool dps,bool lens,out int version)=>SnapshotFor(dps,lens,false,out version);
    internal static Group[] SnapshotFor(bool dps,bool lens,bool english,out int version){
        lock(gate){
            var output=new List<Group>();
            foreach(var g in english?Catalog.EnglishGroups:Catalog.Groups)
                if(g.Id=="dps" && dps || g.Id=="lootlens" && lens)output.Add(g);
            foreach(var block in pages)output.AddRange(block);
            if(output.Count==0)output.Add(english?emptyEnglish:empty);
            version=revision;
            return output.ToArray();
        }
    }
}

// A fixed number of Unity widgets is reused however many mods are registered.
internal static class PageNav {
    public const int Slots=9;
    public static int Wrap(int index,int length)=>(index%length+length)%length;
    public static int First(int index)=>index/Slots*Slots;
    public static int Count(int length)=>1+(length-1)/Slots;
    public static int Turn(int index,int direction,int length)=>Wrap(index/Slots+direction,Count(length))*Slots;
    public static int Find(Group[] groups,Group prior,int fallback){
        if(prior!=null)for(int i=0;i<groups.Length;i++)if(groups[i].SamePage(prior))return i;
        return Math.Clamp(fallback,0,groups.Length-1);
    }
}
