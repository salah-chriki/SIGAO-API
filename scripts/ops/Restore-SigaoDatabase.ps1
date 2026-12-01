<#
.SYNOPSIS
    Restores a SIGAO backup file into a database, and checks what was restored.

.DESCRIPTION
    Two uses, the same code path:

    - Restore test (routine, safe): restore last night's backup under ANOTHER name, check it, drop it.
          .\Restore-SigaoDatabase.ps1 -SqlServer '.\SQLEXPRESS01' -BackupFile D:\sigao\backups\SIGAO_DB-....bak `
              -TargetDatabase SIGAO_DB_RESTORE_TEST -DropAfterCheck
      The data and log files are restored beside the instance's default data folder under the target's name, so the
      live database is never touched.

    - Recovery (after an incident): restore over the live database. Stop the API first, then:
          .\Restore-SigaoDatabase.ps1 ... -TargetDatabase SIGAO_DB -ReplaceExisting
      -ReplaceExisting is required to overwrite a database that exists, and asks for the database name to be typed.

    After the restore: DBCC CHECKDB, row counts of the main tables and the schema version are printed. Restore the
    documents folder from the same backup run (the rows of the Documents table point at those files).

    -DropAfterCheck only ever drops a database whose name ends with _RESTORE_TEST.
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)] [string]$SqlServer,
    [Parameter(Mandatory)] [string]$BackupFile,
    [Parameter(Mandatory)] [string]$TargetDatabase,
    [switch]$ReplaceExisting,
    [switch]$DropAfterCheck,
    [switch]$Force   # skip the typed confirmation of -ReplaceExisting (unattended recovery drills only)
)

$ErrorActionPreference = 'Stop'
if ($TargetDatabase -notmatch '^[A-Za-z0-9_\-]+$') { throw "Database name '$TargetDatabase' has unexpected characters." }
if ($DropAfterCheck -and $TargetDatabase -notmatch '_RESTORE_TEST$') { throw '-DropAfterCheck is only allowed for a database whose name ends with _RESTORE_TEST.' }
if ($DropAfterCheck -and $ReplaceExisting) { throw 'Use -DropAfterCheck (restore test) or -ReplaceExisting (recovery), not both.' }
if (-not (Test-Path -LiteralPath $BackupFile)) { throw "Backup file '$BackupFile' was not found." }
if (-not (Get-Command sqlcmd -ErrorAction SilentlyContinue)) { throw 'sqlcmd was not found on PATH.' }

function Invoke-Sql([string]$query, [string]$db = 'master', [string]$separator = '|') {
    $out = & sqlcmd -S $SqlServer -E -C -b -d $db -h -1 -W -s $separator -Q "SET NOCOUNT ON; $query" 2>&1
    if ($LASTEXITCODE -ne 0) { throw "sqlcmd failed: $($out -join ' ')" }
    return $out
}

$fileSql = (Resolve-Path -LiteralPath $BackupFile).Path.Replace("'", "''")
$exists = ([string](Invoke-Sql "SELECT COUNT(*) FROM sys.databases WHERE name = N'$TargetDatabase'")).Trim() -eq '1'

if ($exists -and -not $ReplaceExisting) {
    throw "Database '$TargetDatabase' already exists. Choose another name for a restore test, or pass -ReplaceExisting to overwrite it (recovery)."
}
if ($exists -and $ReplaceExisting -and -not $Force) {
    $typed = Read-Host "This OVERWRITES database '$TargetDatabase' on $SqlServer with the backup. Type the database name to continue"
    if ($typed -ne $TargetDatabase) { throw 'Confirmation did not match. Nothing was changed.' }
}

Write-Host 'Checking the backup file (RESTORE VERIFYONLY WITH CHECKSUM)'
Invoke-Sql "RESTORE VERIFYONLY FROM DISK = N'$fileSql' WITH CHECKSUM" | Out-Null

# Logical files in the backup, and where each goes: the instance's default folders, named after the target database
$dataDir = ([string](Invoke-Sql "SELECT CAST(SERVERPROPERTY('InstanceDefaultDataPath') AS nvarchar(4000))")).Trim()
$logDir = ([string](Invoke-Sql "SELECT CAST(SERVERPROPERTY('InstanceDefaultLogPath') AS nvarchar(4000))")).Trim()
$files = Invoke-Sql "RESTORE FILELISTONLY FROM DISK = N'$fileSql'" | Where-Object { $_ -and $_.Trim() }
$moves = @()
$n = 0
foreach ($line in $files) {
    $cols = $line -split '\|'
    $logical = $cols[0].Trim(); $type = $cols[2].Trim()
    if (-not $logical) { continue }
    $n++
    if ($type -eq 'L') { $path = Join-Path $logDir "${TargetDatabase}_log$n.ldf" } else { $path = Join-Path $dataDir "${TargetDatabase}_data$n.mdf" }
    $moves += "MOVE N'$($logical.Replace("'", "''"))' TO N'$($path.Replace("'", "''"))'"
}
if ($moves.Count -eq 0) { throw 'Could not read the file list of the backup.' }

$options = @('CHECKSUM', 'RECOVERY') + $moves
if ($exists) {
    $options += 'REPLACE'
    Write-Host "Disconnecting sessions of [$TargetDatabase]"
    Invoke-Sql "ALTER DATABASE [$TargetDatabase] SET SINGLE_USER WITH ROLLBACK IMMEDIATE" | Out-Null
}

Write-Host "Restoring $BackupFile into [$TargetDatabase]"
try {
    Invoke-Sql "RESTORE DATABASE [$TargetDatabase] FROM DISK = N'$fileSql' WITH $($options -join ', ')" | Out-Null
} finally {
    if ($exists) { try { Invoke-Sql "ALTER DATABASE [$TargetDatabase] SET MULTI_USER" | Out-Null } catch { Write-Warning "Could not set [$TargetDatabase] back to MULTI_USER: $_" } }
}

Write-Host 'Checking the restored database (DBCC CHECKDB)'
Invoke-Sql "DBCC CHECKDB ([$TargetDatabase]) WITH NO_INFOMSGS" | Out-Null

$counts = Invoke-Sql @"
SELECT 'Projects=' + CAST((SELECT COUNT(*) FROM Projects) AS varchar(20))
     + ' Users=' + CAST((SELECT COUNT(*) FROM Users) AS varchar(20))
     + ' Documents=' + CAST((SELECT COUNT(*) FROM Documents) AS varchar(20))
     + ' ProjectHistories=' + CAST((SELECT COUNT(*) FROM ProjectHistories) AS varchar(20))
     + ' LastMigration=' + (SELECT TOP 1 MigrationId FROM __EFMigrationsHistory ORDER BY MigrationId DESC)
"@ $TargetDatabase
Write-Host "Restored and consistent: $(([string]$counts).Trim())"

if ($DropAfterCheck) {
    Write-Host "Dropping the restore-test database [$TargetDatabase]"
    Invoke-Sql "ALTER DATABASE [$TargetDatabase] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [$TargetDatabase]" | Out-Null
}
Write-Host 'Done.'
