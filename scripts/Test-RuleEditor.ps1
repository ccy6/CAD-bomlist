param([string]$DllDir = "$PSScriptRoot/../dist/BomCadPlugin-2025.bundle/Contents/Windows/2025", [string]$Library = "$PSScriptRoot/../userdata/BomCadPlugin/component-rules.json", [string]$Preview)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Windows.Forms
[Windows.Forms.Application]::EnableVisualStyles()
$core=[Reflection.Assembly]::LoadFrom((Join-Path $DllDir 'BomCadPlugin.Core.dll'))
$ui=[Reflection.Assembly]::LoadFrom((Join-Path $DllDir 'BomCadPlugin.dll'))
function Get-PrivateField($obj,$key){$obj.GetType().GetField($key,'NonPublic,Instance').GetValue($obj)}
$lib=[Text.Json.JsonSerializer]::Deserialize([IO.File]::ReadAllText($Library),[BomCadPlugin.Core.Models.RuleLibrary],[Text.Json.JsonSerializerOptions]::new([Text.Json.JsonSerializerDefaults]::Web))
$project=[BomCadPlugin.Core.Models.ProjectParams]::new()
$system=$lib.ProductSystems|Sort-Object {$_.Rules.Count} -Descending|Select-Object -First 1
$project.SelectedSystemName=$system.Name
$pick=[Func[string]]{return ''}
$rule=$system.Rules[0]
$rule.Note='原备注'
foreach($mode in 'AddComponentRuleForm','ComponentRuleManagerForm'){
 $t=$ui.GetType("BomCadPlugin.UI.$mode",$true)
 $ctor=$t.GetConstructors()|Where-Object {$_.ToString().Contains('ProductSystem')}
 $arg=if($mode -eq 'AddComponentRuleForm'){,([object[]]@($pick,$lib.ProductSystems,$project,$rule))}else{,([object[]]@($lib.Rules,$lib.ProductSystems,$project,$pick))}
 $form=$ctor.Invoke($arg)
 try {
 $form.ShowInTaskbar=$false
 $form.Opacity=0
 $form.Show()
 [Windows.Forms.Application]::DoEvents()
 if ($mode -eq 'AddComponentRuleForm'){
 $note=Get-PrivateField $form '_note'
 $help=Get-PrivateField $form '_parameterHelp'
 $viewport=$note.Parent.Parent
 $bounds=$viewport.RectangleToClient($note.RectangleToScreen($note.ClientRectangle))
 "Note=$bounds viewport=$($viewport.ClientSize) helpLines=$($help.Lines.Length)"
 if (!$note.Visible -or !$note.Enabled -or $note.ReadOnly -or !$viewport.ClientRectangle.Contains($bounds) -or $note.Text -ne '原备注'){throw 'note not available'}
 $note.Text="备注修改测试`r`n第二行"
 if ($Preview){$bitmap=[Drawing.Bitmap]::new($form.Width,$form.Height);$form.DrawToBitmap($bitmap,[Drawing.Rectangle]::new(0,0,$form.Width,$form.Height));$bitmap.Save($Preview);$bitmap.Dispose()}
 $null=$t.GetMethod('Save',[Reflection.BindingFlags]'NonPublic,Instance').Invoke($form,$null)
 if($form.Rule.Note -ne "备注修改测试`r`n第二行" -or $rule.Note -ne '原备注'){throw 'note edit failed'}
 }else{
 $grid=Get-PrivateField $form '_grid'
 $row=$grid.Rows.Count-2
 $grid.CurrentCell=$grid.Rows[$row].Cells[8]
 if(!$grid.BeginEdit($true)){throw 'inline edit unavailable'}
 $grid.EditingControl.Text='修改行备注'
 $null=$grid.EndEdit()
 [Windows.Forms.Application]::DoEvents()
 if ($grid.CurrentRow.Index -ne $row -or $grid.CurrentRow.DataBoundItem.Note -ne '修改行备注'){throw 'inline edit failed'}
 "grid rows=$($grid.Rows.Count), focus=$row"
 }
 }finally{$form.Dispose()}
}
