$ErrorActionPreference = 'Stop'
$practiceSqlDir = $PSScriptRoot
$practiceRoot = Split-Path -Parent $practiceSqlDir
$practiceDataDir = Join-Path $practiceRoot 'Data'
New-Item -ItemType Directory -Path $practiceDataDir -Force | Out-Null
$practiceLocalDb = 'C:\Program Files\Microsoft SQL Server\160\Tools\Binn\SqlLocalDB.exe'
$practiceInstances = & $practiceLocalDb info
if ($practiceInstances -notcontains 'PracticePM03') { & $practiceLocalDb create PracticePM03 16.0 }
& $practiceLocalDb start PracticePM03
Add-Type -AssemblyName System.Data
Add-Type -Path (Join-Path $practiceRoot 'WhiteLily.Core\bin\Debug\WhiteLily.Core.dll')
function Invoke-PracticeSql([string]$Database,[string]$Sql) {
 $practiceConnection = [System.Data.SqlClient.SqlConnection]::new(('Data Source=(localdb)\PracticePM03;Initial Catalog='+$Database+';Integrated Security=True;Connect Timeout=30'))
 try {
  $practiceConnection.Open()
  foreach($practiceBatch in [regex]::Split($Sql,'(?im)^\s*GO\s*$')) {
   if ([string]::IsNullOrWhiteSpace($practiceBatch)) { continue }
   $practiceCommand = $practiceConnection.CreateCommand(); $practiceCommand.CommandText=$practiceBatch; $practiceCommand.CommandTimeout=120
   try { [void]$practiceCommand.ExecuteNonQuery() } finally { $practiceCommand.Dispose() }
  }
 } finally { $practiceConnection.Dispose() }
}
$practiceManifest = Join-Path $practiceDataDir 'practice-owned.json'
$practiceAlreadyOwned = Test-Path -LiteralPath $practiceManifest
foreach($practiceDatabase in @('WhiteLily_CRM_Defective','WhiteLily_CRM_Reviewed')) {
 $practiceMaster = [System.Data.SqlClient.SqlConnection]::new('Data Source=(localdb)\PracticePM03;Initial Catalog=master;Integrated Security=True')
 try {
  $practiceMaster.Open();$practiceCheck=$practiceMaster.CreateCommand();$practiceCheck.CommandText='SELECT COUNT(*) FROM sys.databases WHERE name=@name'
  [void]$practiceCheck.Parameters.Add('@name',[System.Data.SqlDbType]::NVarChar,128);$practiceCheck.Parameters['@name'].Value=$practiceDatabase
  $practiceExists=[int]$practiceCheck.ExecuteScalar();$practiceCheck.Dispose()
  if($practiceExists -gt 0) {
   if(-not $practiceAlreadyOwned){throw 'База с таким именем уже существует без манифеста владения. Изменения остановлены.'}
   Write-Output ($practiceDatabase+': already created; skipping');continue
  }
  $practiceMdf=(Join-Path $practiceDataDir ($practiceDatabase+'.mdf')).Replace("'","''")
  $practiceLdf=(Join-Path $practiceDataDir ($practiceDatabase+'_log.ldf')).Replace("'","''")
  $practiceCreate=$practiceMaster.CreateCommand();$practiceCreate.CommandText="CREATE DATABASE [$practiceDatabase] ON (NAME=N'$practiceDatabase',FILENAME=N'$practiceMdf') LOG ON (NAME=N'${practiceDatabase}_log',FILENAME=N'$practiceLdf');"
  [void]$practiceCreate.ExecuteNonQuery();$practiceCreate.Dispose()
 }finally{$practiceMaster.Dispose()}
 $practiceSchema = if($practiceDatabase -eq 'WhiteLily_CRM_Defective'){'01_Defective.sql'}else{'02_Reviewed.sql'}
 Invoke-PracticeSql $practiceDatabase (Get-Content -LiteralPath (Join-Path $practiceSqlDir $practiceSchema) -Raw)
 $practiceConnection=[System.Data.SqlClient.SqlConnection]::new(('Data Source=(localdb)\PracticePM03;Initial Catalog='+$practiceDatabase+';Integrated Security=True'))
 try {
  $practiceConnection.Open()
  $practiceUsers=@(@('admin','admin123','Иванов И.И.'),@('cashier1','qwerty','Смирнова А.В.'),@("O'Brien",'demo123','Учебный сотрудник 3'),@('two--dash','demo123','Учебный сотрудник 4'),@('semi;colon','demo123','Учебный сотрудник 5'))
  foreach($practiceUser in $practiceUsers){
   $practiceCmd=$practiceConnection.CreateCommand()
   if($practiceDatabase -eq 'WhiteLily_CRM_Defective'){
    $practiceCmd.CommandText='INSERT dbo.Polzovateli(Login,Password,FIO) VALUES(@login,@pass,@fio)'
    [void]$practiceCmd.Parameters.Add('@pass',[System.Data.SqlDbType]::VarChar,50);$practiceCmd.Parameters['@pass'].Value=$practiceUser[1]
   }else{
    $practiceCmd.CommandText='INSERT dbo.Polzovateli(Login,PasswordHash,PasswordSalt,PasswordIterations,FIO) VALUES(@login,@hash,@salt,100000,@fio)'
    $practiceSalt=New-Object byte[] 16;$practiceRng=[Security.Cryptography.RandomNumberGenerator]::Create();$practiceRng.GetBytes($practiceSalt);$practiceRng.Dispose()
    $practiceHash=[WhiteLily.Crm.PasswordHasher]::Hash($practiceUser[1],$practiceSalt,100000)
    [void]$practiceCmd.Parameters.Add('@hash',[System.Data.SqlDbType]::VarBinary,32);$practiceCmd.Parameters['@hash'].Value=$practiceHash
    [void]$practiceCmd.Parameters.Add('@salt',[System.Data.SqlDbType]::VarBinary,16);$practiceCmd.Parameters['@salt'].Value=$practiceSalt
   }
   [void]$practiceCmd.Parameters.Add('@login',[System.Data.SqlDbType]::NVarChar,50);$practiceCmd.Parameters['@login'].Value=$practiceUser[0]
   [void]$practiceCmd.Parameters.Add('@fio',[System.Data.SqlDbType]::NVarChar,100);$practiceCmd.Parameters['@fio'].Value=$practiceUser[2]
   [void]$practiceCmd.ExecuteNonQuery();$practiceCmd.Dispose()
  }
 }finally{$practiceConnection.Dispose()}
 Invoke-PracticeSql $practiceDatabase (Get-Content -LiteralPath (Join-Path $practiceSqlDir '03_SeedOrders.sql') -Raw)
 Write-Output ($practiceDatabase+': created, 5 users, 20000 orders')
}
@{Instance='PracticePM03';Databases=@('WhiteLily_CRM_Defective','WhiteLily_CRM_Reviewed');DataDirectory=$practiceDataDir}|ConvertTo-Json|Set-Content -LiteralPath $practiceManifest -Encoding utf8
