using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using Il2CppInterop.Runtime;
using LC2;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using Obj=UnityEngine.Object;
namespace ModSettings;

[BepInPlugin("lc2.local.modsettings","LC2 Mod Settings","0.1.11")]
[BepInProcess("LostCastle2.exe")]
public sealed class Plugin:BasePlugin {
    static readonly Harmony patches=new("lc2.local.modsettings");
    static BepInEx.Logging.ManualLogSource logger;
    static Page page;
    static int blockFrame=-1;
    static Action openTape,closeTape,position;
    static Func<bool> viewing;
    static void BindReplay(){
        if(viewing!=null||!IL2CPPChainloader.Instance.Plugins.TryGetValue("lc2.local.dps",out var p))return;
        var obj=p.Instance;var t=obj.GetType();
        position=t.GetMethod("OpenPlacement")?.CreateDelegate<Action>(obj);
        openTape=t.GetMethod("OpenReplay")?.CreateDelegate<Action>(obj);
        closeTape=t.GetMethod("CloseReplay")?.CreateDelegate<Action>(obj);
        viewing=t.GetMethod("InReplay")?.CreateDelegate<Func<bool>>(obj);
    }
    public override void Load(){
        logger=Log;
        SettingsApi.Warning=message=>logger.LogWarning(message);
        void Hook(string name,string fn,bool before=false){
            var m=AccessTools.DeclaredMethod(typeof(PauseSettingUI),name)??throw new MissingMethodException(name);
            var h=new HarmonyMethod(typeof(Plugin),fn);
            patches.Patch(m,before?h:null,before?null:h);
        }
        try{
            Hook("Hide",nameof(Hidden),true);
            Hook("UpdateMenuInput",nameof(InputAllowed),true);

            Hook("Update",nameof(Tick));
            Hook("Show",nameof(Shown));
            Log.LogInfo("Mod tab ready");
        }catch(Exception e){Log.LogError(e);}
    }
    static bool Own(PauseSettingUI u)=>page!=null&&page.ui.Pointer==u.Pointer;
    static void Clear(){
        if(page?.open==true&&viewing?.Invoke()==true)closeTape?.Invoke();
        var old=page;page=null;
        old?.ReleaseCards();
        if(old?.root){old.root.gameObject.SetActive(false);Obj.Destroy(old.root.gameObject);}
    }
    internal static void Fail(Exception ex){Clear();logger.LogError(ex);}
    public static void Shown(PauseSettingUI __instance){
        try{Clear();page=new Page(__instance);}catch(Exception e){Fail(e);}
    }
    public static void Hidden(PauseSettingUI __instance){if(Own(__instance))Clear();}
    public static bool InputAllowed(PauseSettingUI __instance,MenuKeyType __0,Hunter.Input.KeyState __1){
        if(!Own(__instance))return true;
        try{
            if(viewing?.Invoke()==true||Time.frameCount==blockFrame)return false;
            if(__1==Hunter.Input.KeyState.PressDown&&(__0==MenuKeyType.RB||__0==MenuKeyType.LB))
                return !page.Shoulder(__0==MenuKeyType.RB?1:-1);
            return !page.open;
        }catch(Exception e){Fail(e);return true;}
    }
    public static void Tick(PauseSettingUI __instance){
        if(!Own(__instance))return;
        try{if(viewing?.Invoke()!=true)page.Frame();}catch(Exception e){Fail(e);}
    }
    sealed class Page {
        public readonly PauseSettingUI ui;
        public RectTransform root;
        RectTransform host,body,tab;
        TMP_FontAsset font;
        public int count;
        public bool ready,open;
        int group,row,entered;
        float width,height;
        string status="";
        readonly List<(Image bg,TextMeshProUGUI label)> categories=new();
        readonly List<(Image bg,TextMeshProUGUI label,TextMeshProUGUI value,Image fill,RectTransform minus,RectTransform plus,Image toggle)> rows=new();
        TextMeshProUGUI heading,subtitle,hint,feedback;
        static readonly Color dark=new(.085f,.074f,.122f,.99f),pink=new(1,.69f,.79f),ink=new(.18f,.095f,.15f),normal=new(.19f,.17f,.23f),muted=new(.78f,.76f,.82f);
        Group[] groups=Array.Empty<Group>();
        int revision=-1;
        Group Current=>groups[group];
        RectTransform pageTurn;
        TextMeshProUGUI pageNumber;
        ConfigFile file;
        ConfigEntryBase[] entries;
        readonly bool english;
        string L(string zh,string en)=>english?en:zh;
        public Page(PauseSettingUI u){
            ui=u;
            try{
                var data=LC2.GameSettingsMgr.Instance?.SettingsData;
                if(data!=null){
                    var lang=data.mLanguage;
                    english=lang!=Hunter.Utils.Language.SimplifiedChinese&&lang!=Hunter.Utils.Language.TraditionalChinese;
                }
            }catch(Exception e){logger.LogWarning("Could not read game language. "+e.Message);}
        }
        void ReadPages(){
            Group prior=groups.Length==0?null:Current;
            var plugins=IL2CPPChainloader.Instance.Plugins;
            groups=SettingsApi.SnapshotFor(plugins.ContainsKey("lc2.local.dps"),plugins.ContainsKey("lc2.local.lootlens"),english,out revision);
            group=PageNav.Find(groups,prior,group);
        }
        bool PagesChanged(){
            if(revision==SettingsApi.Revision)return false;
            ReadPages();Select(group);
            return true;
        }
        public bool Available()=>!ui.mIsChangingKey&&(!ui._keyPresetRename||!ui._keyPresetRename.gameObject.activeInHierarchy)&&(!ui._warningTipsGo||!ui._warningTipsGo.activeInHierarchy);
        static RectTransform Box(Transform parent,string name,float x,float y,float w,float h){
            var go=new GameObject(name,new Il2CppSystem.Type[]{Il2CppType.Of<RectTransform>()});
            var r=go.transform.Cast<RectTransform>();r.SetParent(parent,false);
            r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);
            r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);
            return r;
        }
        Image Block(RectTransform r,Color c,Action click=null){
            var i=r.gameObject.AddComponent<Image>();i.color=c;i.raycastTarget=true;
            if(click!=null){
                var b=r.gameObject.AddComponent<Button>();b.targetGraphic=i;
                var nav=b.navigation;nav.mode=Navigation.Mode.None;b.navigation=nav;
                b.onClick.AddListener((UnityEngine.Events.UnityAction)(Action)(()=>{
                    if(page!=this)return;
                    try{click();}catch(Exception ex){Fail(ex);}
                }));
            }
            return i;
        }
        TextMeshProUGUI Text(RectTransform r,string s,float size,Color c,bool left=false){
            var t=r.gameObject.AddComponent<TextMeshProUGUI>();t.font=font;t.raycastTarget=false;
            t.richText=false;t.textWrappingMode=TextWrappingModes.NoWrap;t.overflowMode=TextOverflowModes.Ellipsis;
            t.alignment=left?TextAlignmentOptions.MidlineLeft:TextAlignmentOptions.Midline;
            t.fontSizeMax=t.fontSize=size;t.fontSizeMin=12;t.enableAutoSizing=true;t.color=c;t.text=s;
            return t;
        }
        RectTransform ButtonAt(RectTransform p,string s,float x,float y,float w,float h,Action act,bool accent=false){
            var r=Box(p,s,x,y,w,h);Block(r,accent?pink:normal,act);
            Text(Box(r,"Text",4,0,w-8,h),s,24,accent?ink:Color.white);
            return r;
        }
        void Layout(){
            host=ui.transform.TryCast<RectTransform>();
            if(!host||host.rect.width<100||host.rect.height<100)host=ui._title.canvas.transform.Cast<RectTransform>();
            var titles=ui._mainTagTitleText;
            count=ui._mainTagButton.Length;
            if(count<1||count!=ui._content.Length||titles.Length<1||!titles[0])throw new InvalidOperationException("Unsupported settings tab layout");
            font=titles[0].font;
            width=host.rect.width;height=host.rect.height;
            if(!font||width<100||height<100)return;
            root=Box(host,"LC2 Mod Settings",0,0,width,height);
            float scale=Math.Min(width/1600,height/900);
            root.localScale=new Vector3(scale,scale,1);
            float w=width/scale,h=height/scale;
            root.sizeDelta=new Vector2(w,h);
            tab=NativeTab(root,L("模组设置","Mod Settings"),0,0,190,60,Enter,false);
            PlaceTab();
            ready=true;
            logger.LogInfo($"Settings {width}x{height}, native tabs={count}, mod tab={tab.anchoredPosition}");
        }
        RectTransform NativeTab(RectTransform parent,string label,float x,float y,float w,float h,Action action,bool selected){
            var slot=Box(parent,label,x,y,w,h);
            var source=ui._mainTagButton[count-1];
            GameObject visual=null;
            try{
                visual=Obj.Instantiate(source.gameObject,slot,false);
                var rect=visual.transform.Cast<RectTransform>();
                rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;
                rect.offsetMin=rect.offsetMax=Vector2.zero;rect.localScale=Vector3.one;
                var copy=visual.GetComponent<CommonSelectedComponent>();
                var group=visual.GetComponent<CanvasGroup>();
                if(!group)group=visual.AddComponent<CanvasGroup>();
                group.blocksRaycasts=false;
                var titles=visual.GetComponentsInChildren<TextMeshProUGUI>(true);
                if(titles.Length==0)throw new InvalidOperationException("No tab label");
                visual.SetActive(true);
                copy.Init();copy.SetSelectState(selected);
                var labels=ui._mainTagTitleText;
                int current=ui.CurSelectMainTag;
                int sample=selected?current:current==0?1:0;
                foreach(var t in titles){
                    t.text=label;t.raycastTarget=false;
                    if(sample>=0&&sample<labels.Length&&labels[sample])t.color=labels[sample].color;
                }
                foreach(var b in visual.GetComponentsInChildren<Selectable>(true)){
                    var nav=b.navigation;nav.mode=Navigation.Mode.None;b.navigation=nav;
                }
            }catch(Exception ex){
                if(visual){visual.SetActive(false);Obj.Destroy(visual);}
                logger.LogWarning("Tab fallback "+ex.Message);
                Block(slot,Color.black);
                var face=Box(slot,"Surface",3,3,w-6,h-6);
                face.anchorMax=Vector2.one;face.anchorMin=Vector2.zero;
                face.offsetMin=new Vector2(3,3);face.offsetMax=new Vector2(-3,-3);
                Block(face,selected?new Color(.78f,.4f,.29f):new Color(.31f,.24f,.23f));
                Text(face,label,24,selected?Color.white:new Color(.76f,.41f,.32f));
            }
            var hit=Box(slot,"Click",0,0,0,0);
            hit.anchorMin=Vector2.zero;hit.anchorMax=Vector2.one;
            Block(hit,Color.clear,action);
            return slot;
        }
        void PlaceTab(){
            float edge=0,y=0,left=float.MaxValue,tw=190,th=60;
            int visible=0;
            float last=float.MinValue,previous=float.MinValue;
            var buttons=ui._mainTagButton;
            for(int j=0;j<count;j++){
                var r=buttons[j].transform.Cast<RectTransform>();
                if(!r.gameObject.activeInHierarchy)continue;
                var a=root.InverseTransformPoint(r.TransformPoint(new Vector3(r.rect.xMin,r.rect.yMin,0)));
                var b=root.InverseTransformPoint(r.TransformPoint(new Vector3(r.rect.xMax,r.rect.yMax,0)));
                if(b.x<=a.x||b.y<=a.y)continue;
                float center=(a.x+b.x)*.5f;
                if(center>last){previous=last;last=center;}else if(center>previous)previous=center;
                visible++;left=Math.Min(left,a.x);
                if(b.x>edge){edge=b.x;y=-(a.y+b.y)/2;tw=b.x-a.x;th=b.y-a.y;}
            }
            if(visible==0)return;
            float gap=visible>1?Math.Max(0,last-previous-tw):4;
            var pos=TabNav.Place(root.rect.width,root.rect.height,left,edge,y,tw,th,gap);
            var template=buttons[count-1].transform.Cast<RectTransform>().rect;
            if(template.width<=0||template.height<=0)return;
            tab.sizeDelta=template.size;
            tab.localScale=new Vector3(tw/template.width,th/template.height,1);
            tab.anchoredPosition=new Vector2(pos.x,-pos.y);
        }
        public void Enter(){
            if(!ready||open||!Available())return;
            ReadPages();
            if(!body)Build();
            entered=Time.frameCount;open=true;
            tab.gameObject.SetActive(false);body.gameObject.SetActive(true);Select(group);
        }
        void Leave(int index=-1){
            blockFrame=Time.frameCount;open=false;
            body.gameObject.SetActive(false);tab.gameObject.SetActive(true);
            if(index>=0&&index!=ui.CurSelectMainTag)ui.CurSelectMainTag=index;
        }
        void Build(){
            float w=root.rect.width,h=root.rect.height;
            body=Box(root,"Mod page",0,0,w,h);Block(body,new Color(.04f,.035f,.07f,.97f));
            var card=Box(body,"Settings",(w-1340)/2,(h-844)/2,1340,844);Block(card,dark);
            float step=1300f/(count+1);
            for(int i=0;i<count;i++){
                int n=i;
                var titles=ui._mainTagTitleText;
                string title=i<titles.Length&&titles[i]?titles[i].text:L("设置 ","Settings ")+(i+1);
                var b=NativeTab(card,title,20+i*step,18,step-6,60,()=>Leave(n),false);
                b.gameObject.SetActive(ui._mainTagButton[i].gameObject.activeInHierarchy);
            }
            NativeTab(card,L("模组设置","Mod Settings"),20+count*step,18,step-6,60,()=>Leave(),true);
            for(int i=0;i<PageNav.Slots;i++){
                int n=i;
                const float pitch=64f;
                var r=Box(card,"Group",20,104+i*pitch,260,pitch-6);
                categories.Add((Block(r,normal,()=>Select(PageNav.First(group)+n)),Text(Box(r,"Name",16,0,228,pitch-6),"",23,Color.white,true)));
            }
            pageTurn=Box(card,"Category pages",20,688,260,52);
            ButtonAt(pageTurn,L("上一页","Prev"),0,0,88,52,()=>Select(PageNav.Turn(group,-1,groups.Length)));
            pageNumber=Text(Box(pageTurn,"Page",90,0,80,52),"",20,muted);
            ButtonAt(pageTurn,L("下一页","Next"),172,0,88,52,()=>Select(PageNav.Turn(group,1,groups.Length)));
            heading=Text(Box(card,"Title",324,102,958,54),"",36,pink,true);
            subtitle=Text(Box(card,"Info",324,156,960,42),"",21,muted,true);
            for(int i=0;i<7;i++){
                int n=i;
                var r=Box(card,"Setting",316,203+i*71,990,70);
                var bg=Block(r,normal,()=>{if(PagesChanged()||n>=entries.Length)return;row=n;if(Current.Rows[n].IsAction)Change(n,1,true);else Refresh();});
                var label=Text(Box(r,"Label",22,0,430,70),"",24,Color.white,true);
                var minus=ButtonAt(r,"−",500,8,64,54,()=>Change(n,-1));
                var toggle=Block(Box(r,"Toggle",564,8,196,54),normal,()=>Change(n,1,true));
                var value=Text(Box(r,"Value",566,0,194,68),"",24,pink);
                var plus=ButtonAt(r,"+",762,8,64,54,()=>Change(n,1));
                defaults[n]=ButtonAt(r,L("默认","Reset"),842,8,134,54,()=>Change(n,0));
                var bar=Block(Box(r,"Progress",565,61,0,3),pink);bar.raycastTarget=false;
                rows.Add((bg,label,value,bar,minus,plus,toggle));
                if(i>=4)BuildPalette(r,i);
            }
            Cards(card);
            hint=Text(Box(card,"Hint",324,628,970,50),"",22,Color.white,true);
            feedback=Text(Box(card,"Status",324,682,972,46),"",20,pink,true);
            Text(Box(card,"Keys",24,760,1050,62),L("Q / E 或 LT / RT 切换分类     方向键选择及调整     Esc / B 返回","Q / E or LT / RT to switch pages     Arrows to select and adjust     Esc / B to go back"),21,muted,true);
            ButtonAt(card,L("返回","Back"),1110,762,194,58,()=>Leave());
        }
        static readonly int[] styleIds={1,2,6};
        static readonly string[] chineseStyles={"甜心暴击","水墨回旋","赤红斩击"};
        static readonly string[] englishStyles={"Sweetheart","Ink Swirl","Crimson Slash"};
        string[] styleNames=>english?englishStyles:chineseStyles;
        static readonly string[] englishColors={"Cyan","Sky","Indigo","Violet","Pink","Red","Orange","Gold","Lime","White"};
        readonly RawImage[] previews=new RawImage[4];
        readonly Texture2D[] pictures=new Texture2D[4];
        readonly Image[] edges=new Image[3];
        readonly TextMeshProUGUI[] captions=new TextMeshProUGUI[3];
        RectTransform strip;
        ConfigEntry<int> style;
        bool refreshPosition;
        bool critPage=>!Current.External&&Current.Id=="dps"&&Current.Rows.Length>0&&Current.Rows[0].Key=="CritBloom";
        public void ReleaseCards(){
            foreach(var tex in pictures)if(tex)Obj.Destroy(tex);
        }
        void Cards(RectTransform card){
            strip=Box(card,"Crit styles",316,350,990,274);
            strip.gameObject.SetActive(false);
            Text(Box(strip,"Title",12,0,294,88),L("红 / 绿 / 蓝符文","Red / Green / Blue Runes"),22,muted,true);
            var sample=previews[3]=Box(strip,"Rune samples",320,0,450,89).gameObject.AddComponent<RawImage>();
            sample.raycastTarget=false;sample.enabled=false;
            for(int i=0;i<3;i++){
                int slot=i;
                var r=Box(strip,styleNames[i],i*336,98,318,176);
                edges[i]=Block(r,normal,()=>Choose(slot));
                var face=Box(r,"Face",4,4,310,168);
                Block(face,new Color(.16f,.135f,.21f)).raycastTarget=false;
                var raw=previews[i]=Box(face,"Preview",54,0,202,126).gameObject.AddComponent<RawImage>();
                raw.raycastTarget=false;raw.enabled=false;
                captions[i]=Text(Box(face,"Name",4,124,302,42),"",24,Color.white);
            }
        }
        void LoadPictures(){
            for(int i=0;i<4;i++){
                if(pictures[i])continue;
                try{
                    using var s=typeof(Plugin).Assembly.GetManifestResourceStream(i==3?"cardRune.png":"card"+styleIds[i]+".png");
                    using var buf=new System.IO.MemoryStream();s.CopyTo(buf);
                    var tex=pictures[i]=new Texture2D(2,2,TextureFormat.RGBA32,false);
                    if(!ImageConversion.LoadImage(tex,buf.ToArray(),true)||tex.width!=(i==3?1440:640)||tex.height!=(i==3?284:400))
                        throw new InvalidOperationException("Invalid preview");
                    tex.wrapMode=TextureWrapMode.Clamp;tex.filterMode=FilterMode.Bilinear;
                    var raw=previews[i];
                    raw.texture=tex;raw.enabled=true;
                }catch(Exception e){logger.LogWarning(e);}
            }
        }
        void Choose(int slot){
            if(!critPage||style==null||!open)return;
            try{
                row=0;style.Value=styleIds[slot];
                if(!file.SaveOnConfigSet)file.Save();
                status=L("已选择   /   ","Selected   /   ")+styleNames[slot]+(entries[0]?.BoxedValue is false?L("     暴击特效已关闭","     Crit effects are off"):"");
            }catch(Exception ex){status=L("保存失败，请检查日志","Save failed. Check the log.");logger.LogWarning(ex);}
            Refresh();
        }
        readonly RectTransform[] defaults=new RectTransform[7];
        readonly Image[,] borders=new Image[7,10];
        void BuildPalette(RectTransform parent,int n){
            for(int j=0;j<Palette.Names.Length;j++){
                int choice=j;
                var rect=Box(parent,Palette.Names[j],272+j*56,10,50,50);
                borders[n,j]=Block(rect,ink,()=>Change(n,0,false,choice));
                Block(Box(rect,"Swatch",5,5,40,40),Palette.Tint(j)).raycastTarget=false;
            }
        }
        void Select(int n){
            group=PageNav.Wrap(n,groups.Length);row=0;status="";
            var g=Current;
            IL2CPPChainloader.Instance.Plugins.TryGetValue(g.External?g.Id:"lc2.local."+g.Id,out var plugin);
            file=g.External?g.Rows[0].Control.Entry.ConfigFile:(plugin?.Instance as BasePlugin)?.Config;
            heading.text=g.Name+(plugin!=null?"   v"+plugin.Metadata.Version:"");
            subtitle.text=g.Info;
            style=null;
            strip.gameObject.SetActive(critPage);
            if(critPage){
                if(file!=null)file.TryGetEntry<int>("Effects","CritStyle",out style);
                subtitle.text=style!=null?L("点击图片切换样式    /    左右键切换    /    回车或 A 开关特效","Click a style or use Left / Right. Press Enter or A to toggle effects."):L("切换样式需要 DPS 0.1.26 或更高版本","Style selection requires DPS 0.1.26 or later.");
                LoadPictures();
            }
            entries=new ConfigEntryBase[g.Rows.Length];
            if(file!=null)for(int i=0;i<entries.Length;i++){
                var o=g.Rows[i];
                if(o.Control!=null)entries[i]=o.Control.Entry;
                else if(o.Swatch){if(file.TryGetEntry<int>(o.Section,o.Key,out var c))entries[i]=c;}
                else if(o.Flag){if(file.TryGetEntry<bool>(o.Section,o.Key,out var b))entries[i]=b;}
                else if(file.TryGetEntry<float>(o.Section,o.Key,out var f))entries[i]=f;
            }
            Refresh();
        }
        void Change(int n,int dir,bool toggle=false,int choice=-1){
            if(!open||PagesChanged()||n<0||n>=entries.Length)return;
            if(Current.Rows[n].IsAction){
                BindReplay();
                if(Current.Rows[n].Key=="Position"){
                    if(position!=null){refreshPosition=true;position();}
                    else{status=L("请更新 DPS 至 0.1.32","Please update DPS to 0.1.32 or later.");Refresh();}
                    return;
                }
                if(openTape!=null)openTape();else{status=L("请更新 DPS 至 0.1.30","Please update DPS to 0.1.30 or later.");Refresh();}
                return;
            }
            if(entries[n]==null)return;
            if(!toggle&&critPage&&n==0&&style!=null&&dir!=0){
                Choose((Array.IndexOf(styleIds,style.Value)+dir+3)%3);return;
            }
            row=n;var e=entries[n];var o=Current.Rows[n];
            try{
                if(o.Control!=null){
                    if(!file.ContainsKey(e.Definition)||!ReferenceEquals(file[e.Definition],e)){
                        status=L("配置已移除，请重新加载对应模组。","This setting was removed. Reload the mod.");Refresh();return;
                    }
                    o.Control.Apply(dir);
                }
                else if(o.Swatch&&choice>=0)e.BoxedValue=choice;
                else if(dir==0)e.BoxedValue=e.DefaultValue;
                else if(o.Swatch)e.BoxedValue=Palette.Next((int)e.BoxedValue,dir);
                else if(o.Flag)e.BoxedValue=!(bool)e.BoxedValue;
                else e.BoxedValue=o.Change((float)e.BoxedValue,dir);
                // Third-party mods can deliberately defer persistence. Respect their own save policy.
                if(o.Control==null&&!file.SaveOnConfigSet)file.Save();
                status=(dir==0&&choice<0?L("已恢复默认值   /   ","Reset to default   /   "):L("已更新   /   ","Updated   /   "))+o.Title;
            }catch(Exception ex){status=L("保存失败，请检查日志","Save failed. Check the log.");logger.LogWarning(ex);}
            if(!PagesChanged())Refresh();
        }
        void Refresh(){
            int start=PageNav.First(group);
            int total=PageNav.Count(groups.Length);
            pageTurn.gameObject.SetActive(total>1);
            if(total>1)pageNumber.text=$"{group/PageNav.Slots+1} / {total}";
            for(int i=0;i<categories.Count;i++){
                int slot=start+i;
                var c=categories[i];
                c.bg.gameObject.SetActive(slot<groups.Length);
                if(slot>=groups.Length)continue;
                c.label.text=groups[slot].Name;
                c.bg.color=slot==group?pink:normal;c.label.color=slot==group?ink:Color.white;
            }
            for(int i=0;i<rows.Count;i++){
                var r=rows[i];r.bg.gameObject.SetActive(i<entries.Length);
                if(i>=entries.Length)continue;
                var o=Current.Rows[i];object v=entries[i]?.BoxedValue;
                r.bg.color=i==row?new Color(.32f,.21f,.3f):new Color(.14f,.13f,.18f);
                if(i>=4)for(int j=0;j<10;j++)borders[i,j].gameObject.SetActive(o.Swatch);
                r.value.gameObject.SetActive(!o.Swatch);
                r.fill.gameObject.SetActive(!o.Swatch);
                defaults[i].gameObject.SetActive(!o.IsAction);
                if(o.IsAction){
                    r.label.text=o.Title;r.value.text=o.Key=="Replay"?L("打开回顾","View history"):L("调整位置","Move meter");r.value.color=ink;
                    r.minus.gameObject.SetActive(false);r.plus.gameObject.SetActive(false);
                    r.fill.gameObject.SetActive(false);r.toggle.gameObject.SetActive(true);r.toggle.color=pink;
                    continue;
                }
                if(o.Swatch){
                    r.minus.gameObject.SetActive(false);r.plus.gameObject.SetActive(false);r.toggle.gameObject.SetActive(false);
                    int picked=v is int id?Palette.Index(id):-1;
                    r.label.text=o.Title+"   "+(picked<0?L("不可用","Unavailable"):(english?englishColors:Palette.Names)[picked]);
                    for(int j=0;j<10;j++)borders[i,j].color=j==picked?Color.white:ink;
                    continue;
                }
                r.label.text=o.Title;
                float ratio=0;
                if(o.Control!=null){
                    try{
                        r.value.text=o.Control.DisplayFor(english);
                        ratio=o.Control.Ratio();
                    }catch{r.value.text=L("不可用","Unavailable");}
                }else{
                    r.value.text=v==null?L("不可用","Unavailable"):o.Flag?((bool)v?L("开启","On"):L("关闭","Off")):o.Format((float)v);
                    if(v is float f)ratio=Math.Clamp((f-o.Min)/(o.Max-o.Min),0,1);
                }
                r.minus.gameObject.SetActive(!o.Flag);r.plus.gameObject.SetActive(!o.Flag);
                r.toggle.gameObject.SetActive(o.Flag);
                r.toggle.color=v is true?pink:normal;
                r.value.color=v is true?ink:pink;
                r.fill.rectTransform.sizeDelta=new Vector2(196*ratio,3);
            }
            hint.rectTransform.anchoredPosition=new Vector2(324,entries.Length>6?-701:-628);
            feedback.gameObject.SetActive(entries.Length<=6);
            if(entries.Length>6)subtitle.text=string.IsNullOrEmpty(status)?Current.Info:status;
            hint.text=entries.Length==0?L("当前版本没有可调选项。","No settings available."):Current.Rows[row].Hint;
            if(critPage){
                for(int j=0;j<styleIds.Length;j++){
                    bool chosen=style!=null&&styleIds[j]==style.Value;
                    edges[j].color=chosen?pink:normal;
                    captions[j].color=chosen?pink:muted;
                    captions[j].text=(chosen?L("已选   ","Selected   "):"")+styleNames[j];
                }
                previews[3].color=entries[1]?.BoxedValue is true&&entries[0]?.BoxedValue is true?Color.white:muted;
                if(entries[1]==null)hint.text=L("三系符文专属暴击需要 DPS 0.1.27。","Rune crit effects require DPS 0.1.27 or later.");
                else if(entries[0]?.BoxedValue is false)hint.text=L("总开关已关闭，当前使用游戏原版暴击数字。","Custom effects are off. The game is using its original critical hit numbers.");
                else hint.text=row==1?Current.Rows[1].Hint:L("下排为通用样式。未识别的符文也使用通用样式。","The bottom row shows standard styles. Unrecognized runes use the same styles.");
            }
            feedback.text=status;
        }
        int shoulderFrame=-1;
        public bool Shoulder(int direction){
            int frame=Time.frameCount;
            if(frame==blockFrame||shoulderFrame==frame)return true;
            shoulderFrame=frame;
            if(!ready||!Application.isFocused||(!open&&!Available()))return open;
            int from=open?count:ui.CurSelectMainTag;
            int to=TabNav.Target(from,count,direction);
            if(to<0)return false;
            if(to==count)Enter();else Leave(to);
            blockFrame=frame;
            logger.LogInfo($"Shoulder {direction}: {from} -> {to}");
            return true;
        }
        public void Frame(){
            if(!ready){Layout();return;}
            if(refreshPosition){refreshPosition=false;Refresh();}
            if(!ui.gameObject.activeInHierarchy){Clear();return;}
            if(!root||host.rect.width!=width||host.rect.height!=height){
                Clear();page=new Page(ui);return;
            }
            var pad=Gamepad.current;
            if(shoulderFrame!=Time.frameCount&&Time.frameCount!=blockFrame&&Application.isFocused){
                int d=pad?.rightShoulder.wasPressedThisFrame==true?1:pad?.leftShoulder.wasPressedThisFrame==true?-1:0;
                if(d!=0&&TabNav.Target(open?count:ui.CurSelectMainTag,count,d)>=0&&Shoulder(d))return;
            }
            if(!open){
                bool ok=Available();
                if(tab.gameObject.activeSelf!=ok)tab.gameObject.SetActive(ok);
                if(ok&&(Time.frameCount%8==0))PlaceTab();
                return;
            }
            if(PagesChanged()||Time.frameCount==entered||!Application.isFocused)return;
            var k=Keyboard.current;var p=Gamepad.current;
            if(k?.escapeKey.wasPressedThisFrame==true||p?.buttonEast.wasPressedThisFrame==true){Leave();return;}
            if(k?.qKey.wasPressedThisFrame==true||p?.leftTrigger.wasPressedThisFrame==true)Select(group-1);
            else if(k?.eKey.wasPressedThisFrame==true||p?.rightTrigger.wasPressedThisFrame==true)Select(group+1);
            else if(entries.Length!=0){
                if(k?.upArrowKey.wasPressedThisFrame==true||p?.dpad.up.wasPressedThisFrame==true){row=(row+entries.Length-1)%entries.Length;Refresh();}
                else if(k?.downArrowKey.wasPressedThisFrame==true||p?.dpad.down.wasPressedThisFrame==true){row=(row+1)%entries.Length;Refresh();}
                else if(Current.Rows[row].Flag&&(k?.enterKey.wasPressedThisFrame==true||p?.buttonSouth.wasPressedThisFrame==true))Change(row,1,true);
                else if(k?.leftArrowKey.wasPressedThisFrame==true||p?.dpad.left.wasPressedThisFrame==true)Change(row,-1);
                else if(k?.rightArrowKey.wasPressedThisFrame==true||p?.dpad.right.wasPressedThisFrame==true)Change(row,1);
            }
        }
    }
}
