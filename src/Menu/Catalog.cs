using System;
namespace ModSettings;
internal record Option(string Section,string Key,string Title,string Hint,float Min=0,float Max=0,float Step=0,string Unit=""){
    internal EntryControl Control { get; init; }
    public bool Swatch=>Control==null && (Key=="MarkerColor"||Key=="OutlineColor");
    public bool Flag=>Control?.Toggle??(Step==0&&!Swatch);
    public string ToggleText(bool value,bool english)=>Key=="CombatDps"&&Section=="HUD"&&Control==null
        ? (english?(value?"Active DPS":"Global DPS"):(value?"战斗 DPS":"全局 DPS"))
        : (english?(value?"On":"Off"):(value?"开启":"关闭"));
    public bool IsAction=>Control==null && (Key=="Position"||Key=="Replay");
    public float Change(float value,int direction)=>Math.Clamp(MathF.Round(value+direction*Step,2),Min,Max);
    public string Format(float value)=>Unit=="%" ? $"{value*100:0}%" : value.ToString("0.##")+Unit;
}
internal record Group(string Name,string Id,string Info,params Option[] Rows){
    public string PageId { get; init; }
    public int Part { get; init; }
    public bool External=>PageId!=null;
    public bool SamePage(Group other)=>other!=null && (External
        ? Id==other.Id && PageId==other.PageId && Part==other.Part
        : ReferenceEquals(this,other));
}
internal static class Catalog {
    public static readonly Group[] Groups=Create(false);
    internal static readonly Group[] EnglishGroups=Create(true);
    static Group[] Create(bool english){
        string L(string zh,string en)=>english?en:zh;
        return new Group[]{
            new(L("DPS 统计","DPS Meter"),"dps",L("F8 显示面板    F5 切换统计范围    F4 切换角色","F8 shows or hides the meter. F5 changes the time span. F4 switches players."),
                new("HUD","Visible",L("显示 DPS 面板","Show DPS meter"),L("立即生效。F8 同步切换，不影响暴击特效、状态条和回放记录。","F8 toggles the meter. Crit effects, status bars and recording remain independent.")),
                new("HUD","CombatDps",L("DPS 计时方式","DPS timing"),L("全局按每房首击到末击计时。战斗只计有伤害的秒数，个人与全队分别计时。","Global uses first to last hit per room. Active counts seconds with damage per player and team.")),
                new("HUD","StartInWholeRun",L("启动时统计整局","Start with the full run"),L("关闭时默认统计当前房间。游戏中按 F5 切换。","Turn this off to start with the current room. Press F5 to switch during a run.")),
                new("HUD","Scale",L("面板大小","Meter scale"),L("实际尺寸受屏幕可用空间限制。","The meter adjusts to the available screen space."),.65f,1.5f,.05f,"%"),
                new("HUD","Right",L("距右侧","Right margin"),L("数值越大，面板越靠左。按 1080p 计算。","Increase to move the meter left. Values are relative to 1080p."),0,6500,10," px"),
                new("HUD","Top",L("距顶部","Top margin"),L("数值越大，面板越靠下。按 1080p 计算。","Increase to move the meter down. Values are relative to 1080p."),0,2000,10," px"),
                new("HUD","Position",L("拖动定位","Move and resize"),L("拖动面板或用手柄左摇杆定位，右下角可调整大小。","Drag the meter or move it with the left stick. Drag the lower right corner to resize."))),
            new(L("面板显示","Meter display"),"dps",L("各列只影响显示，隐藏后仍会统计。","Hidden columns still collect data."),
                new("HUD","Sources",L("伤害来源明细","Damage sources"),L("显示选中成员的伤害来源与占比。","Show damage sources and their share of the selected player's total damage.")),
                new("HUD","CritRate",L("暴击率","Critical hit rate"),L("显示个人或整局暴击率。","Show the critical hit rate for a player or the entire run.")),
                new("HUD","IceColumn",L("冰冻累计占比","Freeze buildup share"),L("仅隐藏面板中的冰冻列，保留后台统计。","Hide the freeze column without stopping data collection.")),
                new("HUD","Footer",L("底部快捷键提示","Shortcut hints"),L("隐藏提示后快捷键仍然有效。","Shortcuts still work when the hints are hidden.")),
                new("HUD","Grip",L("右下角缩放手柄","Resize handle"),L("定位模式中仍可缩放。","You can still resize the meter in positioning mode."))),
            new(L("战斗回顾","Run history"),"dps",L("关闭记录后仍可查看已保存的回放。","You can still view saved runs with recording off."),
                new("History","Replay",L("整局战斗回顾","Run history"),L("查看最近 20 局曲线和宝藏时间。结算时可按 F11 打开。","View charts and treasure pickup times for the last 20 runs. Press F11 on the results screen.")),
                new("History","Record",L("记录整局回放","Record run history"),L("关闭后停止采集新数据，已记录的部分保留。建议在开局前调整。","Turn off to stop recording new data. Existing data is kept. Best changed before a run.")),
                new("History","Treasures",L("宝藏获取标记","Mark treasure pickups"),L("仅影响后续采集的宝藏时间。","Affects only pickups recorded after this change."))),
            new(L("暴击特效","Crit Effects"),"dps",L("仅本机   /   选择暴击样式","Choose a critical hit style for this device."),
                new Option("Effects","CritBloom",L("自定义暴击特效","Custom critical hits"),L("关闭后使用游戏原版暴击数字。","Turn off to use the game's original critical hit numbers.")),
                new Option("Effects","RuneCrit",L("符文专属暴击","Rune crit effects"),L("默认开启。关闭后，三系符文跟随通用样式。","On by default. Turn off to use the standard style for all three rune types."))),
            new(L("敌人状态条","Enemy Bars"),"dps",L("已整合进 DPS    /    可单独启用","Included in DPS. You can leave these bars on while the meter is hidden."),
                new("Bars","Enabled",L("显示状态条","Show status bars"),L("总开关，关闭时停止扫描敌人。","Turn off to stop scanning enemies.")),
                new("Bars","Boss",L("首领状态条","Boss status bars"),L("显示常驻减伤、异常抗性等级和积累进度。4 级及以上免疫该异常。","Show damage reduction, resistance and buildup. Resistance level 4 or higher grants status immunity.")),
                new("Bars","Elite",L("精英血条和累计条","Elite health and buildup"),L("在精英敌人头顶显示生命和状态进度。","Show health and status buildup above elite enemies.")),
                new("Bars","Scale",L("状态条大小","Bar scale"),L("同时调整精英与首领的状态条。","Resize status bars for both bosses and elites."),.6f,2,.05f,"%"),
                new("Bars","BossOffset",L("首领血条间距","Boss bar spacing"),L("调整状态条与首领血条的距离。","Adjust the gap between status bars and the boss health bar."),-80,160,2," px")),
            new(L("元素筛选","Elements"),"dps",L("控制首领异常抗性和敌人积累条的显示。","Choose which resistances and buildup bars to show."),
                new("Bars","Ice",L("冰冻","Ice"),L("显示冰冻异常抗性等级和积累进度。","Show freeze resistance and buildup.")),
                new("Bars","Electric",L("雷电","Lightning"),L("显示雷电异常抗性等级和积累进度。","Show lightning resistance and buildup.")),
                new("Bars","Fire",L("火焰","Fire"),L("显示火焰异常抗性等级和积累进度。","Show fire resistance and buildup.")),
                new("Bars","Poison",L("中毒","Poison"),L("显示中毒异常抗性等级和积累进度。","Show poison resistance and buildup."))),
            new(L("宝藏分析","LootLens"),"lootlens",L("仅本机   /   查看宝藏时显示收益估算","Estimate how much a treasure could help your build."),
                new("Display","Enabled",L("显示收益预览","Show estimates"),L("切换后重新查看物品即可确认效果。","Inspect the item again to see the change.")),
                new("Display","Cooldown",L("内置冷却提示","Hidden cooldowns"),L("切换后重新查看物品。","Inspect the item again to see the change.")),
                new("Display","ShowFormula",L("显示顶部公式","Show damage formula"),L("关闭顶部公式后，宝藏卡仍显示收益估算。","Hide the formula at the top and keep estimates on treasure cards.")),
                new("Display","Averages",L("上场乘区均值","Last fight averages"),L("在顶部公式中显示上场逐击均值。","Show per-hit averages from the last fight in the formula.")),
                new("Display","Potion",L("药水鉴定预览","Potion previews"),L("查看未鉴定药水时显示效果。","Reveal the effects of unidentified potions.")),
                new("Display","Scale",L("预览大小","Preview scale"),L("调整宝藏预览区域的大小。","Resize the treasure preview."),.75f,1.35f,.05f,"%"))
        };
    }
}

internal static class TabNav {
    public static int Target(int current,int count,int direction){
        if(current==count)return direction>0?0:count-1;
        if(direction>0&&current==count-1||direction<0&&current==0)return count;
        return -1;
    }
    public static (float x,float y) Place(float screen,float height,float left,float right,float center,float width,float h,float gap){
        float x=right+gap,y=center-h/2;
        if(x+width>screen){
            if(left>=width+gap)x=left-width-gap;
            else {x=right-width;y+=y>=h+gap?-(h+gap):h+gap;}
        }
        return (Math.Clamp(x,0,Math.Max(0,screen-width)),Math.Clamp(y,0,Math.Max(0,height-h)));
    }
}
