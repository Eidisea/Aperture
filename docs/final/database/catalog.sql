/*
  Aperture CRM — Final Round P3 Database Catalog Audit Script (READ-ONLY)
  Runs SELECT-only metadata queries over sys.* views against the current database.
  Usage:
    powershell -ExecutionPolicy Bypass -File tools\Invoke-AppSql.ps1 -Database <DB> -Table -File docs\final\database\catalog.sql
*/
SET NOCOUNT ON;

-- 1. Database properties & security context
SELECT
    DB_NAME() AS DatabaseName,
    d.compatibility_level AS CompatLevel,
    d.collation_name AS Collation,
    d.recovery_model_desc AS RecoveryModel,
    d.state_desc AS StateDesc,
    d.is_read_committed_snapshot_on AS RCSI,
    d.snapshot_isolation_state_desc AS SnapshotIsolation,
    d.page_verify_option_desc AS PageVerify,
    SUSER_SNAME() AS CurrentLogin,
    USER_NAME() AS CurrentDbUser,
    ISNULL(IS_SRVROLEMEMBER('sysadmin'), -1) AS IsSysAdmin,
    ISNULL(IS_MEMBER('db_owner'), -1) AS IsDbOwner,
    ISNULL(IS_MEMBER('db_ddladmin'), -1) AS IsDdlAdmin,
    ISNULL(IS_MEMBER('db_datareader'), -1) AS IsDataReader,
    ISNULL(IS_MEMBER('db_datawriter'), -1) AS IsDataWriter
FROM sys.databases d
WHERE d.database_id = DB_ID();

-- 2. Tables & row counts
SELECT
    s.name AS SchemaName,
    t.name AS TableName,
    SUM(CASE WHEN p.index_id IN (0, 1) THEN p.rows ELSE 0 END) AS [RowCount],
    CAST(CASE WHEN EXISTS (
        SELECT 1 FROM sys.indexes pk WHERE pk.object_id = t.object_id AND pk.is_primary_key = 1
    ) THEN 1 ELSE 0 END AS bit) AS HasPrimaryKey
FROM sys.tables t
JOIN sys.schemas s ON s.schema_id = t.schema_id
LEFT JOIN sys.partitions p ON p.object_id = t.object_id AND p.index_id IN (0, 1)
WHERE t.is_ms_shipped = 0
GROUP BY s.name, t.name, t.object_id
ORDER BY s.name, t.name;

-- 3. Columns & types
SELECT
    s.name AS SchemaName,
    t.name AS TableName,
    c.column_id AS ColOrd,
    c.name AS ColumnName,
    ty.name AS DataType,
    c.max_length AS MaxLengthBytes,
    c.precision AS [Precision],
    c.scale AS [Scale],
    c.is_nullable AS IsNullable,
    c.is_identity AS IsIdentity,
    c.is_computed AS IsComputed
FROM sys.tables t
JOIN sys.schemas s ON s.schema_id = t.schema_id
JOIN sys.columns c ON c.object_id = t.object_id
JOIN sys.types ty ON ty.user_type_id = c.user_type_id
WHERE t.is_ms_shipped = 0
ORDER BY s.name, t.name, c.column_id;

-- 4. Key constraints (PRIMARY KEY & UNIQUE)
SELECT
    OBJECT_SCHEMA_NAME(kc.parent_object_id) AS SchemaName,
    OBJECT_NAME(kc.parent_object_id) AS TableName,
    kc.name AS ConstraintName,
    kc.type_desc AS ConstraintType,
    kc.is_system_named AS IsSystemNamed,
    STRING_AGG(c.name, ', ') WITHIN GROUP (ORDER BY ic.key_ordinal) AS KeyColumns
FROM sys.key_constraints kc
JOIN sys.index_columns ic ON ic.object_id = kc.parent_object_id AND ic.index_id = kc.unique_index_id
JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
WHERE OBJECTPROPERTY(kc.parent_object_id, 'IsMSShipped') = 0
GROUP BY kc.parent_object_id, kc.name, kc.type_desc, kc.is_system_named
ORDER BY SchemaName, TableName, kc.type_desc, kc.name;

-- 5. Foreign keys (with delete/update rules, trust state, and child-index coverage check)
;WITH fk_cols AS (
    SELECT
        fk.object_id,
        fk.name AS FkName,
        fk.parent_object_id,
        fk.referenced_object_id,
        fk.delete_referential_action_desc AS DeleteAction,
        fk.update_referential_action_desc AS UpdateAction,
        fk.is_disabled AS IsDisabled,
        fk.is_not_trusted AS IsNotTrusted,
        fk.is_system_named AS IsSystemNamed,
        STRING_AGG(pc.name, ', ') WITHIN GROUP (ORDER BY fkc.constraint_column_id) AS ChildCols,
        STRING_AGG(rc.name, ', ') WITHIN GROUP (ORDER BY fkc.constraint_column_id) AS ParentCols,
        MIN(CASE WHEN fkc.constraint_column_id = 1 THEN fkc.parent_column_id END) AS FirstChildColId
    FROM sys.foreign_keys fk
    JOIN sys.foreign_key_columns fkc ON fkc.constraint_object_id = fk.object_id
    JOIN sys.columns pc ON pc.object_id = fkc.parent_object_id AND pc.column_id = fkc.parent_column_id
    JOIN sys.columns rc ON rc.object_id = fkc.referenced_object_id AND rc.column_id = fkc.referenced_column_id
    WHERE fk.is_ms_shipped = 0
    GROUP BY fk.object_id, fk.name, fk.parent_object_id, fk.referenced_object_id,
             fk.delete_referential_action_desc, fk.update_referential_action_desc,
             fk.is_disabled, fk.is_not_trusted, fk.is_system_named
)
SELECT
    OBJECT_SCHEMA_NAME(f.parent_object_id) AS ChildSchema,
    OBJECT_NAME(f.parent_object_id) AS ChildTable,
    f.FkName,
    f.ChildCols,
    OBJECT_NAME(f.referenced_object_id) AS ParentTable,
    f.ParentCols,
    f.DeleteAction,
    f.UpdateAction,
    f.IsDisabled,
    f.IsNotTrusted,
    f.IsSystemNamed,
    CAST(CASE WHEN EXISTS (
        SELECT 1
        FROM sys.indexes i
        JOIN sys.index_columns ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id
        WHERE i.object_id = f.parent_object_id
          AND i.is_disabled = 0
          AND ic.is_included_column = 0
          AND ic.key_ordinal = 1
          AND ic.column_id = f.FirstChildColId
    ) THEN 1 ELSE 0 END AS bit) AS HasLeadingIndex
FROM fk_cols f
ORDER BY ChildTable, f.FkName;

-- 6. CHECK constraints
SELECT
    OBJECT_SCHEMA_NAME(cc.parent_object_id) AS SchemaName,
    OBJECT_NAME(cc.parent_object_id) AS TableName,
    cc.name AS CheckName,
    cc.is_system_named AS IsSystemNamed,
    cc.is_disabled AS IsDisabled,
    cc.is_not_trusted AS IsNotTrusted,
    cc.definition AS Definition
FROM sys.check_constraints cc
WHERE cc.is_ms_shipped = 0
ORDER BY TableName, cc.name;

-- 7. DEFAULT constraints
SELECT
    OBJECT_SCHEMA_NAME(dc.parent_object_id) AS SchemaName,
    OBJECT_NAME(dc.parent_object_id) AS TableName,
    c.name AS ColumnName,
    dc.name AS DefaultName,
    dc.is_system_named AS IsSystemNamed,
    dc.definition AS Definition
FROM sys.default_constraints dc
JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
WHERE dc.is_ms_shipped = 0
ORDER BY TableName, c.column_id;

-- 8. Indexes (including key & included columns and filter expressions)
SELECT
    OBJECT_SCHEMA_NAME(i.object_id) AS SchemaName,
    OBJECT_NAME(i.object_id) AS TableName,
    i.name AS IndexName,
    i.type_desc AS IndexType,
    i.is_primary_key AS IsPK,
    i.is_unique AS IsUnique,
    i.is_unique_constraint AS IsUQ,
    i.is_disabled AS IsDisabled,
    i.filter_definition AS FilterDef,
    (SELECT STRING_AGG(c.name + CASE WHEN ic.is_descending_key = 1 THEN ' DESC' ELSE '' END, ', ')
            WITHIN GROUP (ORDER BY ic.key_ordinal)
     FROM sys.index_columns ic
     JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
     WHERE ic.object_id = i.object_id AND ic.index_id = i.index_id AND ic.is_included_column = 0) AS KeyCols,
    (SELECT STRING_AGG(c.name, ', ') WITHIN GROUP (ORDER BY ic.index_column_id)
     FROM sys.index_columns ic
     JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
     WHERE ic.object_id = i.object_id AND ic.index_id = i.index_id AND ic.is_included_column = 1) AS IncludedCols
FROM sys.indexes i
JOIN sys.tables t ON t.object_id = i.object_id
WHERE t.is_ms_shipped = 0 AND i.index_id > 0
ORDER BY TableName, i.is_primary_key DESC, i.is_unique DESC, i.name;

-- 9. Programmability objects (views, procedures, functions, triggers)
SELECT
    s.name AS SchemaName,
    o.type_desc AS ObjectType,
    o.name AS ObjectName,
    m.uses_ansi_nulls AS AnsiNulls,
    m.uses_quoted_identifier AS QuotedIdent,
    LEN(m.definition) AS DefLength,
    m.definition AS Definition
FROM sys.sql_modules m
JOIN sys.objects o ON o.object_id = m.object_id
JOIN sys.schemas s ON s.schema_id = o.schema_id
WHERE o.is_ms_shipped = 0
ORDER BY o.type_desc, o.name;

-- 10. Extended properties (MS_Description, diagram support, etc.)
SELECT
    ep.class_desc AS ClassDesc,
    OBJECT_NAME(ep.major_id) AS ObjectName,
    COL_NAME(ep.major_id, ep.minor_id) AS ColumnName,
    ep.name AS PropertyName,
    CAST(ep.value AS nvarchar(4000)) AS PropertyValue
FROM sys.extended_properties ep
ORDER BY ep.class_desc, ObjectName, ColumnName, ep.name;

-- 11. Database principals & role memberships
SELECT
    dp.name AS PrincipalName,
    dp.type_desc AS PrincipalType,
    dp.default_schema_name AS DefaultSchema,
    dp.authentication_type_desc AS AuthType,
    dp.create_date AS CreatedAt
FROM sys.database_principals dp
WHERE dp.principal_id > 0
ORDER BY dp.type_desc, dp.name;

SELECT
    r.name AS RoleName,
    m.name AS MemberName,
    m.type_desc AS MemberType
FROM sys.database_role_members drm
JOIN sys.database_principals r ON r.principal_id = drm.role_principal_id
JOIN sys.database_principals m ON m.principal_id = drm.member_principal_id
ORDER BY r.name, m.name;

-- 12. DMV Missing Index Details & Index Usage Stats (guarded for shared hosting permissions)
BEGIN TRY
    SELECT TOP (30)
        OBJECT_NAME(d.object_id, d.database_id) AS TableName,
        ROUND(s.avg_total_user_cost * s.avg_user_impact * (s.user_seeks + s.user_scans), 0) AS ImpactScore,
        s.user_seeks,
        s.user_scans,
        d.equality_columns,
        d.inequality_columns,
        d.included_columns
    FROM sys.dm_db_missing_index_details d
    JOIN sys.dm_db_missing_index_groups g ON g.index_handle = d.index_handle
    JOIN sys.dm_db_missing_index_group_stats s ON s.group_handle = g.index_group_handle
    WHERE d.database_id = DB_ID()
    ORDER BY ImpactScore DESC;
END TRY
BEGIN CATCH
    SELECT 'MISSING_INDEX_DMV_DENIED' AS Status, ERROR_NUMBER() AS ErrNum, ERROR_MESSAGE() AS ErrMsg;
END CATCH;

BEGIN TRY
    SELECT
        OBJECT_NAME(i.object_id) AS TableName,
        i.name AS IndexName,
        i.is_primary_key AS IsPK,
        i.is_unique AS IsUnique,
        ISNULL(u.user_seeks, 0) AS UserSeeks,
        ISNULL(u.user_scans, 0) AS UserScans,
        ISNULL(u.user_lookups, 0) AS UserLookups,
        ISNULL(u.user_updates, 0) AS UserUpdates
    FROM sys.indexes i
    JOIN sys.tables t ON t.object_id = i.object_id
    LEFT JOIN sys.dm_db_index_usage_stats u ON u.object_id = i.object_id AND u.index_id = i.index_id AND u.database_id = DB_ID()
    WHERE t.is_ms_shipped = 0 AND i.index_id > 0
    ORDER BY TableName, i.name;
END TRY
BEGIN CATCH
    SELECT 'INDEX_USAGE_DMV_DENIED' AS Status, ERROR_NUMBER() AS ErrNum, ERROR_MESSAGE() AS ErrMsg;
END CATCH;
