SELECT
    COUNT(*) AS ObjectCount,
    ISNULL(CONVERT(varchar(33), MAX(modify_date), 127), '') AS MaxModifyDate
FROM sys.objects
WHERE is_ms_shipped = 0;
