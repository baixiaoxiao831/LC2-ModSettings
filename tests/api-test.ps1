$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/..").Path
[void][Reflection.Assembly]::LoadFrom((Resolve-Path "$env:LC2_GAME_DIR/BepInEx/core/BepInEx.Core.dll").Path)
$demo=[Reflection.Assembly]::LoadFrom("$root/sdk/bin/LC2SettingsExample.dll")
if('LC2ModSettings' -in $demo.GetReferencedAssemblies().Name){throw 'SDK introduced a hard dependency'}
$bridge=$demo.GetType('LC2ModSettingsSdk.LC2SettingsBridge',$true)
$cfg=Join-Path "$PSScriptRoot/../artifacts" ('example-'+[guid]::NewGuid().ToString('N')+'.cfg')
$file=[BepInEx.Configuration.ConfigFile]::new($cfg,$false)
$file.SaveOnConfigSet=$false
$on=$file.Bind[bool]('Demo','Position',$true,'Example settings toggle')
$scale=$file.Bind[float]('Demo','Scale',[float]1,'Display scale')
$text=$file.Bind[string]('Demo','String','example','Free text')
$id='other.publisher.demo'
if($bridge::RegisterPage($id,'base','Demo','Info',$on)){throw 'Missing host'}
$hostDll=[Reflection.Assembly]::LoadFrom($env:LC2_PLUGIN)
$api=$hostDll.GetType('ModSettings.SettingsApi',$true)
if($api::ApiVersion -ne 1){throw 'API version'}
$snapshot=$api.GetMethod('Snapshot',[Reflection.BindingFlags]'Static,NonPublic')
function Read-ModPages([bool]$dps=$false,[bool]$lens=$false){
 $params=[object[]]@($dps,$lens,0)
 $items=$snapshot.Invoke($null,$params)
 return ,$items
}
if((Read-ModPages $true $true).Count -ne 7 -or (Read-ModPages $false $true).Count -ne 1 -or (Read-ModPages $true $false).Count -ne 6){throw 'built-in pages'}
if((Read-ModPages)[0].Rows.Count -ne 0){throw 'empty page'}
if(!$bridge::RegisterPage($id,'base','Demo','Info',$on,$scale)){throw $api::LastError}
if((Read-ModPages)[0].Rows[0].IsAction){throw 'reserved DPS key'}
if(!$bridge::RegisterPageEx($id,'base','替换','Info',@($on,$scale),@('开关','缩放'),@(0,.05),@('','%'))){throw $api::LastError}
if($api::RegisterPage($id,'base','bad','Info',$text) -or !$api::LastError){throw 'unrestricted strings'}
if($api::RegisterPage($id,'base','bad','Info',$on,$on)){throw 'duplicate'}
if($api::RegisterPageEx($id,'base','bad','Info',@($on),@('a','b'),$null,$null)){throw 'mismatched metadata'}
$alt=[BepInEx.Configuration.ConfigFile]::new("$cfg.other",$false)
$alt.SaveOnConfigSet=$false
$foreign=$alt.Bind[int]('Demo','Count',2,'foreign')
if($api::RegisterPage($id,'base','bad','Info',$on,$foreign)){throw 'mixed config'}
if(!$api::RegisterPage('different.owner','base','Other','Info',$foreign)){throw $api::LastError}
$items=Read-ModPages
if($items.Count -ne 2 -or $items[0].Name -ne '替换' -or $items[0].Rows[1].Title -ne '缩放'){throw 'failed registration corrupted prior group'}
$ctrl=$items[0].Rows[1].GetType().GetProperty('Control',[Reflection.BindingFlags]'Instance,NonPublic').GetValue($items[0].Rows[1])
$set=$ctrl.GetType().GetMethod('Apply',[Reflection.BindingFlags]'Instance,NonPublic')
$fmt=$ctrl.GetType().GetMethod('Display',[Reflection.BindingFlags]'Instance,NonPublic')
$seen=@{n=0}
$scale.add_SettingChanged({$seen.n++})
if(Test-Path -LiteralPath $cfg){throw 'registration unexpectedly wrote config'}
$set.Invoke($ctrl,@(1))
if($fmt.Invoke($ctrl,@()) -ne '105%' -or $seen.n -ne 1 -or $scale.Value -ne [float]1.05){throw 'live entry and event'}
if(Test-Path -LiteralPath $cfg){throw 'deferred save ignored'}
$file.SaveOnConfigSet=$true
$set.Invoke($ctrl,@(-1));$set.Invoke($ctrl,@(1))
$fresh=[BepInEx.Configuration.ConfigFile]::new($cfg,$false)
$fresh.SaveOnConfigSet=$false
if($fresh.Bind[float]('Demo','Scale',[float]1,'saved').Value -ne [float]1.05){throw 'config reload'}
$set.Invoke($ctrl,@(0))
if($scale.Value -ne 1 -or $seen.n -ne 4){throw 'default'}
$file.SaveOnConfigSet=$false
$entries=[BepInEx.Configuration.ConfigEntryBase[]]@(foreach($n in 1..73){$file.Bind[int]('Numbers',"N$n",$n,'hint')})
if(!$bridge::RegisterPage($id,'bulk','Numbers','Info',$entries)){throw $api::LastError}
$entries[0]=$null
$items=Read-ModPages $true $true
if($items.Count -ne 20 -or $items[9].Rows.Count -ne 7 -or $items[9].Rows[0].Title -ne 'N1' -or $items[-1].Rows.Count -ne 3 -or $items[-1].Rows[-1].Key -ne 'N73'){throw 'page split'}
$nav=$hostDll.GetType('ModSettings.PageNav',$true)
foreach($length in 1,6,9,10,18,19,108){
 foreach($j in 0..($length-1)){
  $first=$nav::First($j)
  if($j -lt $first -or $j -ge $first+9){throw 'window'}
  if($nav::Turn($nav::Turn($j,1,$length),-1,$length) -ne $first){throw 'page navigation'}
  if($nav::Wrap($nav::Wrap($j-1,$length)+1,$length) -ne $j){throw 'keyboard wrap'}
 }
}
if(!$bridge::UnregisterPage($id,'base') -or $nav::Find((Read-ModPages $true $true),$items[-1],0) -ne 18){throw 'selection preservation'}
if(!$bridge::UnregisterPage($id,'bulk') -or $bridge::UnregisterPage($id,'bulk') -or (Read-ModPages)[0].Name -ne 'Other'){throw 'unregister'}
if(!$bridge::UnregisterPage('different.owner','base') -or (Read-ModPages)[0].Rows.Length -ne 0){throw 'last page'}
'PASS actual SDK + host DLL, optional dependency, 7 built-ins, rejection isolation, save/load/events/defaults, 73 entries, 20 pages, navigation, removal'
