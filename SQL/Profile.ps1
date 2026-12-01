$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Data
$practiceRoot=Split-Path -Parent $PSScriptRoot
$practiceOut=Join-Path $practiceRoot 'artifacts\sql'
New-Item -ItemType Directory -Path $practiceOut -Force|Out-Null
$practiceConnection=[System.Data.SqlClient.SqlConnection]::new('Data Source=(localdb)\PracticePM03;Initial Catalog=WhiteLily_CRM_Reviewed;Integrated Security=True')
$practiceMessages=[Text.StringBuilder]::new()
$practiceConnection.add_InfoMessage([System.Data.SqlClient.SqlInfoMessageEventHandler]{param($sender,$eventArgs) [void]$practiceMessages.AppendLine($eventArgs.Message)})
function Capture-PracticeProfile([string]$Label){
 [void]$practiceMessages.Clear()
 $practiceCommand=$practiceConnection.CreateCommand()
 $practiceCommand.CommandText='SET STATISTICS XML ON; '+(Get-Content -LiteralPath (Join-Path $PSScriptRoot '04_ProfileQuery.sql') -Raw)
 $practiceReader=$practiceCommand.ExecuteReader()
 $practiceRows=[Collections.Generic.List[object]]::new();$practicePlan=$null
 try {
  do {
   while($practiceReader.Read()){
    if($practiceReader.FieldCount -eq 1 -and $practiceReader.GetName(0) -like '*Showplan*'){$practicePlan=$practiceReader.GetString(0)}
    elseif($practiceReader.FieldCount -eq 6){$practiceRows.Add([pscustomobject]@{OrderId=$practiceReader.GetInt32(0);UserId=$practiceReader.GetInt32(1);Phone=$practiceReader.GetString(2);Total=$practiceReader.GetDecimal(3);OrderDate=$practiceReader.GetDateTime(4).ToString('s');Status=$practiceReader.GetString(5)})}
   }
  }while($practiceReader.NextResult())
 }finally{$practiceReader.Close();$practiceCommand.Dispose()}
 if(-not $practicePlan){throw 'Действительный план выполнения не получен.'}
 Set-Content -LiteralPath (Join-Path $practiceOut ($Label+'.sqlplan')) -Value $practicePlan -Encoding utf8
 Set-Content -LiteralPath (Join-Path $practiceOut ($Label+' statistics.txt')) -Value $practiceMessages.ToString() -Encoding utf8
 $practiceRows|Export-Csv -LiteralPath (Join-Path $practiceOut ($Label+' results.csv')) -NoTypeInformation -Encoding utf8
 [xml]$practiceXml=$practicePlan;$practiceNs=[Xml.XmlNamespaceManager]::new($practiceXml.NameTable);$practiceNs.AddNamespace('sp','http://schemas.microsoft.com/sqlserver/2004/07/showplan')
 $practiceOps=@($practiceXml.SelectNodes('//sp:RelOp',$practiceNs)|ForEach-Object{$_.PhysicalOp})
 $practiceIo=[regex]::Matches($practiceMessages.ToString(),'(?:logical reads|логических чтений)\s+(\d+)')|ForEach-Object{[int]$_.Groups[1].Value}
 [pscustomobject]@{Label=$Label;Rows=$practiceRows.Count;PhysicalOperators=$practiceOps;LogicalReads=@($practiceIo);Messages=$practiceMessages.ToString()}
 $practiceReset=$practiceConnection.CreateCommand();$practiceReset.CommandText='SET STATISTICS XML OFF; SET STATISTICS IO OFF; SET STATISTICS TIME OFF;';[void]$practiceReset.ExecuteNonQuery();$practiceReset.Dispose()
}
try {
 $practiceConnection.Open()
 $practiceIndexCheck=$practiceConnection.CreateCommand();$practiceIndexCheck.CommandText="SELECT COUNT(*) FROM sys.indexes WHERE object_id=OBJECT_ID('dbo.FlowerOrders') AND name='IX_FlowerOrders_OrderDate_TotalAmount'";$practiceIndexExists=[int]$practiceIndexCheck.ExecuteScalar();$practiceIndexCheck.Dispose()
 if($practiceIndexExists -gt 0){throw 'Индекс уже создан: исходные результаты не перезаписываются.'}
 $practiceBefore=Capture-PracticeProfile 'До индекса'
 $practiceIndex=$practiceConnection.CreateCommand();$practiceIndex.CommandText=Get-Content -LiteralPath (Join-Path $PSScriptRoot '05_CoveringIndex.sql') -Raw;[void]$practiceIndex.ExecuteNonQuery();$practiceIndex.Dispose()
 $practiceAfter=Capture-PracticeProfile 'После индекса'
 @($practiceBefore,$practiceAfter)|ConvertTo-Json -Depth 6|Set-Content -LiteralPath (Join-Path $practiceOut 'Сравнение планов.json') -Encoding utf8
 @($practiceBefore,$practiceAfter)|Select-Object Label,Rows,PhysicalOperators,LogicalReads|Format-List
}finally{$practiceConnection.Dispose()}
