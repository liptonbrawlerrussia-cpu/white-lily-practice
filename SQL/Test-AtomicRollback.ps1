$ErrorActionPreference='Stop'
$practiceOut=Join-Path (Split-Path -Parent $PSScriptRoot) 'artifacts\sql'
New-Item -ItemType Directory -Path $practiceOut -Force|Out-Null
Add-Type -AssemblyName System.Data
$practiceConnection=[System.Data.SqlClient.SqlConnection]::new('Data Source=(localdb)\PracticePM03;Initial Catalog=WhiteLily_CRM_Reviewed;Integrated Security=True')
try{
 $practiceConnection.Open()
 $practiceRead=$practiceConnection.CreateCommand();$practiceRead.CommandText='SELECT Status FROM dbo.FlowerOrders WHERE OrderId=1';$practiceOldStatus=[string]$practiceRead.ExecuteScalar();$practiceRead.Dispose()
 $practiceTransaction=$practiceConnection.BeginTransaction()
 $practiceTrigger=$practiceConnection.CreateCommand();$practiceTrigger.Transaction=$practiceTransaction;$practiceTrigger.CommandText="CREATE TRIGGER dbo.trg_Practice_FailAudit ON dbo.AuditLog AFTER INSERT AS BEGIN THROW 51010, 'Controlled audit failure', 1; END;";[void]$practiceTrigger.ExecuteNonQuery();$practiceTrigger.Dispose()
 $practiceCommand=$practiceConnection.CreateCommand();$practiceCommand.Transaction=$practiceTransaction;$practiceCommand.CommandText="EXEC dbo.sp_UpdateOrderStatus @oId=1,@newStatus=N'RollbackProbe';"
 $practiceExpectedError=$false
 try{[void]$practiceCommand.ExecuteNonQuery()}catch [System.Data.SqlClient.SqlException]{if($_.Exception.Number -ne 51010){throw};$practiceExpectedError=$true}finally{$practiceCommand.Dispose();$practiceTransaction.Dispose()}
 $practiceVerify=$practiceConnection.CreateCommand();$practiceVerify.CommandText="SELECT Status FROM dbo.FlowerOrders WHERE OrderId=1; SELECT COUNT(*) FROM sys.triggers WHERE name='trg_Practice_FailAudit'; SELECT @@TRANCOUNT;";$practiceReader=$practiceVerify.ExecuteReader();[void]$practiceReader.Read();$practiceNewStatus=$practiceReader.GetString(0);[void]$practiceReader.NextResult();[void]$practiceReader.Read();$practiceTriggerCount=$practiceReader.GetInt32(0);[void]$practiceReader.NextResult();[void]$practiceReader.Read();$practiceTransactionCount=$practiceReader.GetInt32(0);$practiceReader.Close();$practiceVerify.Dispose()
 if(-not $practiceExpectedError -or $practiceOldStatus -ne $practiceNewStatus -or $practiceTriggerCount -ne 0 -or $practiceTransactionCount -ne 0){throw 'Atomic rollback verification failed'}
 $practiceResult="PASS: forced audit failure; status restored to $practiceNewStatus; temporary trigger rolled back; open transactions=0"
 $practiceResult|Set-Content -LiteralPath (Join-Path $practiceOut 'AtomicRollback.txt') -Encoding utf8
 Write-Output $practiceResult
}finally{$practiceConnection.Dispose()}
