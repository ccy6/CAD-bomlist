param([string]$DllDir = "$PSScriptRoot/../dist/BomCadPlugin-2025.bundle/Contents/Windows/2025", [string]$Library = "$PSScriptRoot/../userdata/BomCadPlugin/component-rules.json")
$ErrorActionPreference='Stop'
Add-Type -Path "$DllDir/BomCadPlugin.Core.dll"
$copy=Join-Path ([IO.Path]::GetTempPath()) ("steelcheck-"+[guid]::NewGuid()+".json")
Copy-Item -LiteralPath $Library -Destination $copy
try {
 $loader=[BomCadPlugin.Core.Services.RuleLibraryService]::new()
 $loader.GetType().GetField('_libraryPath','Instance,NonPublic').SetValue($loader,$copy)
 $s=$loader.LoadOrCreate($null).ProductSystems | Where-Object Name -eq '钢框体系'
 $fwk=@($s.Rules|Where-Object BlockName -like 'FWK-*')
 if($fwk.Count -ne 12 -or $s.Rules.Count -ne 21 -or ($s.Rules.BlockName -like 'LG-*')){throw 'Unexpected steel rules'}
 $svc=[BomCadPlugin.Core.Services.StatisticsService]::new()
 $p=[BomCadPlugin.Core.Models.ProjectParams]::new()
 $p.CustomParameters['l']=10
 $p.WallThicknessMm=300
 $p.TemplateHeightsM.Add(1.5)
 $p.TemplateHeightsM.Add(1.5)
 $old=@('LG-SF-65-Panel 1m(H)','LG-SF-65-Clamp','Tie Rod System','65钢框挑架','65钢框斜撑')
 $names=$fwk.BlockName+$fwk.BlockName
 foreach($sample in 'new','mixed','legacy'){
  $blocks=switch($sample){'new'{$names} 'mixed'{$names+$old} 'legacy'{$old}}
  $items=$svc.BuildResult([string[]]$blocks,$p,$s.Rules).Items
  if($items.CalculationError -match '.+'){throw 'Formula error'}
  $direct=@($items|Where-Object BlockName)
  if($sample -eq 'legacy'){
   if($direct.Count -ne 0){throw 'Legacy block matched'}
   'PASS legacy names ignored'
   continue
  }
  if($direct.Count -ne 12 -or ($direct.PlaneCount -ne 2)){throw 'Incorrect block count'}
  $values=@{}
  foreach($row in $items){$values[$row.ComponentName]=$row.TotalQty}
  if($values['FWK-SNF 65-Clamp'] -ne 11 -or $values['Tie rod 长度'] -ne 9 -or $values['Tie rod大垫片'] -ne 21 -or $values['蘑菇头'] -ne 5 -or $values['钢管构件'] -ne 5 -or $values['大力夹'] -ne 16){throw 'Quantity mismatch'}
  "PASS $sample 12 FWK types, 11 clamps, 9 m rods, 21 plates, 5 heads, 5 tubes, 16 connectors"
 }
}finally{Remove-Item -LiteralPath $copy}
