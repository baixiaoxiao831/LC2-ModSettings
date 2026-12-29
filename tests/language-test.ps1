$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/..").Path
[void][Reflection.Assembly]::LoadFrom((Resolve-Path "$env:LC2_GAME_DIR/BepInEx/core/BepInEx.Core.dll").Path)
$assembly=[Reflection.Assembly]::LoadFrom($env:LC2_PLUGIN)
$api=$assembly.GetType('ModSettings.SettingsApi',$true)
$snapshot=$api.GetMethod('SnapshotFor',[Reflection.BindingFlags]'Static,NonPublic')
function Read-LocalizedTabs([bool]$english,[bool]$dps=$true,[bool]$lens=$true){
    $items=$snapshot.Invoke($null,[object[]]@($dps,$lens,$english,0))
    return ,$items
}
if((Read-LocalizedTabs $true $false $false)[0].Name -cne 'Mod Settings'){throw 'Missing English fallback'}
if((Read-LocalizedTabs $false $false $false)[0].Name -cne '模组设置'){throw 'Missing Chinese fallback'}
$en=Read-LocalizedTabs $true
$zh=Read-LocalizedTabs $false
if($en.Count -ne 7 -or $zh.Count -ne 7 -or $en[6].Name -cne 'LootLens' -or $zh[6].Name -cne '宝藏分析'){throw 'Builtin pages'}
$timing=$zh[0].Rows[1]
if(!$timing.Flag -or $timing.Section -cne 'HUD' -or $timing.Key -cne 'CombatDps' -or
 $timing.ToggleText($false,$false) -cne '全局 DPS' -or $timing.ToggleText($true,$false) -cne '战斗 DPS' -or
 $timing.ToggleText($false,$true) -cne 'Global DPS' -or $timing.ToggleText($true,$true) -cne 'Active DPS' -or
 $zh[0].Rows[0].ToggleText($true,$false) -cne '开启' -or !$zh[2].Rows[0].IsAction){throw 'Timing and history controls'}
foreach($page in $en[6],$zh[6]){
    if(($page.Rows.Key -join ',') -cne 'Enabled,Cooldown,ShowFormula,Averages,Potion,Scale'){throw 'LootLens row order'}
    $formula=$page.Rows[2]
    if($formula.Section -cne 'Display' -or !$formula.Flag -or $formula.IsAction -or $formula.Swatch){throw 'Formula must be a boolean setting'}
}
if($en[6].Rows[2].Title -cne 'Show damage formula' -or $zh[6].Rows[2].Title -cne '显示顶部公式'){throw 'Formula translations'}
$n=0
foreach($i in 0..6){
    $e=$en[$i];$z=$zh[$i]
    if($e.Rows.Count -gt 7){throw 'Menu exceeds available rows'}
    if($e.Name -match '[一-龥]' -or $e.Info -match '[一-龥]' -or $e.Id -cne $z.Id -or $e.Rows.Count -ne $z.Rows.Count){throw $e.Name}
    for($j=0;$j -lt $e.Rows.Count;$j++){
        $er=$e.Rows[$j];$zr=$z.Rows[$j]
        if($er.Title -match '[一-龥]' -or $er.Hint -match '[一-龥]' -or !$er.Title -or !$er.Hint){throw $er.Key}
        foreach($key in 'Section','Key','Flag','IsAction','Min','Max','Step','Unit'){
            if($er.$key -cne $zr.$key){throw "$($er.Key) $key"}
        }
        $n++
    }
}
$config=[BepInEx.Configuration.ConfigFile]::new("$PSScriptRoot/no-save-test.cfg",$false)
$config.SaveOnConfigSet=$false
$on=$config.Bind[bool]('Test','自选标题',$true,'保留原文')
if(!$api::RegisterPage('outside.demo','preserve','插件页面','原始说明',$on)){throw $api::LastError}
foreach($english in $true,$false){
    $page=(Read-LocalizedTabs $english $false $false)[0]
    $r=$page.Rows[0]
    if($page.Name -cne '插件页面' -or $page.Info -cne '原始说明' -or $r.Title -cne '自选标题' -or $r.Hint -cne '保留原文'){throw 'Third-party text changed'}
    $control=$r.GetType().GetProperty('Control',[Reflection.BindingFlags]'Instance,NonPublic').GetValue($r)
    $display=$control.GetType().GetMethod('DisplayFor',[Reflection.BindingFlags]'Instance,NonPublic')
    $on.Value=$true
    if($display.Invoke($control,@($english)) -cne $(if($english){'On'}else{'开启'})){throw 'Enabled'}
    $on.Value=$false
    if($display.Invoke($control,@($english)) -cne $(if($english){'Off'}else{'关闭'})){throw 'Disabled'}
}
"PASS $n bilingual settings on 7 pages, identical bindings, localized empty page and toggles, external text unchanged"
