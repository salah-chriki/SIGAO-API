-- Clone the dev database into a disposable perf database.
-- COPY_ONLY so the source's backup chain is untouched. Re-running drops and recreates the target.
-- Usage: sqlcmd -S .\SQLEXPRESS01 -E -C -b -v SourceDb=SIGAO_DB_MULTI_LOT TargetDb=SIGAO_DB_PERF -i clone-db.sql
SET NOCOUNT ON;

DECLARE @src sysname = N'$(SourceDb)', @dst sysname = N'$(TargetDb)';
IF @src = @dst THROW 50000, 'SourceDb and TargetDb must differ', 1;

DECLARE @bak nvarchar(400) = CAST(SERVERPROPERTY('InstanceDefaultBackupPath') AS nvarchar(400)) + N'\' + @src + N'_perfclone.bak';
DECLARE @dataDir nvarchar(400) = CAST(SERVERPROPERTY('InstanceDefaultDataPath') AS nvarchar(400));
DECLARE @dataLogical sysname, @logLogical sysname, @sql nvarchar(max);

SELECT @dataLogical = name FROM sys.master_files WHERE database_id = DB_ID(@src) AND type = 0;
SELECT @logLogical  = name FROM sys.master_files WHERE database_id = DB_ID(@src) AND type = 1;

BACKUP DATABASE @src TO DISK = @bak WITH COPY_ONLY, INIT, FORMAT;

IF DB_ID(@dst) IS NOT NULL
BEGIN
    SET @sql = N'ALTER DATABASE ' + QUOTENAME(@dst) + N' SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE ' + QUOTENAME(@dst) + N';';
    EXEC (@sql);
END;

SET @sql = N'RESTORE DATABASE ' + QUOTENAME(@dst) + N' FROM DISK = @bak WITH '
         + N'MOVE @dataLogical TO @dataFile, MOVE @logLogical TO @logFile, RECOVERY;';
DECLARE @dataFile nvarchar(400) = @dataDir + @dst + N'.mdf', @logFile nvarchar(400) = @dataDir + @dst + N'_log.ldf';
EXEC sp_executesql @sql,
    N'@bak nvarchar(400), @dataLogical sysname, @logLogical sysname, @dataFile nvarchar(400), @logFile nvarchar(400)',
    @bak, @dataLogical, @logLogical, @dataFile, @logFile;

SET @sql = N'ALTER DATABASE ' + QUOTENAME(@dst) + N' SET RECOVERY SIMPLE;';
EXEC (@sql);

PRINT 'Cloned ' + @src + ' -> ' + @dst;
