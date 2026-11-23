#!/usr/bin/env python3
"""
tools/generate-db500-fixture.py

Deterministic generator for the AppBrief 500-table database fixture (db500)
supporting AT-02, AT-07, AT-19, AT-20, and FR-DB-01 through FR-DB-12.

Rules:
- Fixed random seed (42), no timestamps, no machine-specific values.
- Builds an in-memory Model first.
- Emits:
  - tests/fixtures/db500/expected-facts.json
  - tests/fixtures/db500/planted-secrets.json
  - tests/fixtures/db500/schema.sql
  - tests/fixtures/db500/apply-db500.ps1
  - tests/fixtures/db500/README.md
"""

import os
import sys
import json
import random
from typing import List, Dict, Any, Tuple, Optional

SEED = 42

SCHEMAS = [
    "sales", "inventory", "hr", "finance", "logistics",
    "crm", "procurement", "catalog", "billing", "support",
    "analytics", "compliance"
]

ROLES = ["app_reader", "app_writer", "app_analyst", "app_admin"]

DATA_TYPES = [
    ("int", "int", False),
    ("bigint", "bigint", False),
    ("nvarchar", "nvarchar(100)", False),
    ("nvarchar", "nvarchar(255)", False),
    ("nvarchar", "nvarchar(max)", False),
    ("varchar", "varchar(50)", False),
    ("varchar", "varchar(max)", False),
    ("decimal", "decimal(18,2)", False),
    ("decimal", "decimal(10,4)", False),
    ("datetime2", "datetime2", False),
    ("bit", "bit", False),
    ("uniqueidentifier", "uniqueidentifier", False),
    ("varbinary", "varbinary(max)", False),
    ("xml", "xml", False),
]

FAKE_SECRETS = [
    {
        "secret_id": "SEC-01",
        "category": "ConnectionStringPassword",
        "object_name": "procurement.usp_SyncVendorCatalog",
        "object_type": "StoredProcedure",
        "secret_value": "FAKE_SecretPassword987!",
        "planted_in": "Procedure body connection string literal"
    },
    {
        "secret_id": "SEC-02",
        "category": "ApiTokenDefault",
        "object_name": "billing.tbl_CustomerIntegrationKeys.ApiKeyDefault",
        "object_type": "ColumnDefault",
        "secret_value": "FAKE_tok_live_998877665544332211",
        "planted_in": "Default constraint literal value"
    },
    {
        "secret_id": "SEC-03",
        "category": "ExtendedPropertyApiKey",
        "object_name": "support.tbl_PaymentGateways",
        "object_type": "ExtendedProperty",
        "secret_value": "FAKE_sec_key_4433221100aabbccddeeff",
        "planted_in": "Extended property description on table"
    },
    {
        "secret_id": "SEC-04",
        "category": "ViewSecretLiteral",
        "object_name": "billing.vw_GatewayDiagnosticSummary",
        "object_type": "View",
        "secret_value": "FAKE_webhook_secret_abcdef123456",
        "planted_in": "View select statement constant expression"
    },
    {
        "secret_id": "SEC-05",
        "category": "TriggerAuditSecret",
        "object_name": "hr.trg_EmployeeSalaries_Audit",
        "object_type": "Trigger",
        "secret_value": "FAKE_hmac_signature_key_998877",
        "planted_in": "Trigger body constant HMAC signature key"
    },
    {
        "secret_id": "SEC-06",
        "category": "FunctionSecretSalt",
        "object_name": "crm.fn_HashCustomerPin",
        "object_type": "ScalarFunction",
        "secret_value": "FAKE_salt_value_776655443322",
        "planted_in": "Scalar function body salt literal"
    }
]

def build_model():
    rnd = random.Random(SEED)

    # 1. Distribute 500 tables across 12 schemas
    # Each schema must have at least 15 tables.
    # 500 / 12 = 41.6. We distribute carefully to get exactly 500 tables.
    table_counts = {s: 15 for s in SCHEMAS}
    remaining = 500 - 15 * len(SCHEMAS) # 500 - 180 = 320
    for i in range(remaining):
        schema = SCHEMAS[i % len(SCHEMAS)]
        table_counts[schema] += 1

    tables = []
    # 6 tables without PK (planted design issues)
    # 12 FKs without supporting index (planted design issues)
    no_pk_table_indices = {5, 45, 120, 210, 315, 420} # 6 tables without PK

    # Planted inconsistent names (FR-DB-09):
    # e.g., tbl_ prefix instead of plural noun, mixed casing, or plural with irregular form
    inconsistent_names = {
        12: "tbl_SalesAuditStaging",
        88: "INVENTORY_STAGING_TEMP",
        150: "z_legacy_employee_records",
        240: "Tbl_GlJournalStagingRecords",
        350: "tbl_CustomerIntegrationKeys",
        380: "tbl_PaymentGateways",
        450: "DataImport_Staging_Temp_2026"
    }

    table_global_idx = 0
    all_table_refs = [] # (schema, name)

    for schema in SCHEMAS:
        count = table_counts[schema]
        for idx in range(count):
            if table_global_idx in inconsistent_names:
                tname = inconsistent_names[table_global_idx]
            else:
                # Business-like naming: noun phrases
                nouns = [
                    "Orders", "Items", "Transactions", "Batches", "Categories",
                    "Entries", "Records", "Events", "Profiles", "Documents",
                    "Contracts", "Shipments", "Parcels", "Adjustments", "Allocations",
                    "Schedules", "Metrics", "Parameters", "Settings", "Snapshots",
                    "Audits", "Ledgers", "Accounts", "Vouchers", "Settlements",
                    "Disputes", "Invoices", "Statements", "Receipts", "Discounts",
                    "Coupons", "Promotions", "Quotes", "Estimates", "Proposals",
                    "Suppliers", "Vendors", "Customers", "Partners", "Agents",
                    "Notifications", "Messages", "Alerts", "Tickets", "Feedbacks"
                ]
                base_noun = nouns[idx % len(nouns)]
                suffix = f"_{idx + 1}" if idx >= len(nouns) else ""
                tname = f"{base_noun}{suffix}"

            all_table_refs.append((schema, tname, table_global_idx))
            table_global_idx += 1

    # Build table column definitions
    table_models = []
    for schema, tname, g_idx in all_table_refs:
        has_pk = g_idx not in no_pk_table_indices
        columns = []

        if has_pk:
            # Most PKs are single int/bigint identity or uniqueidentifier, some composite
            is_composite_pk = (g_idx % 25 == 0) # 20 composite PK tables
            if is_composite_pk:
                columns.append({
                    "name": f"{tname}TenantId",
                    "type": "int",
                    "type_sql": "int",
                    "nullable": False,
                    "is_identity": False,
                    "is_pk": True,
                    "is_computed": False,
                    "default": None,
                    "description": f"Tenant partition identifier for {tname}" if (g_idx % 2 == 0) else None
                })
                columns.append({
                    "name": f"{tname}Id",
                    "type": "bigint",
                    "type_sql": "bigint",
                    "nullable": False,
                    "is_identity": False,
                    "is_pk": True,
                    "is_computed": False,
                    "default": None,
                    "description": f"Primary identity key for {tname}" if (g_idx % 2 == 0) else None
                })
            else:
                pk_type = "uniqueidentifier" if (g_idx % 10 == 3) else ("bigint" if (g_idx % 4 == 0) else "int")
                pk_sql = pk_type if pk_type == "uniqueidentifier" else f"{pk_type} IDENTITY(1,1)"
                columns.append({
                    "name": f"{tname}Id",
                    "type": pk_type,
                    "type_sql": pk_sql,
                    "nullable": False,
                    "is_identity": (pk_type != "uniqueidentifier"),
                    "is_pk": True,
                    "is_computed": False,
                    "default": "(newsequentialid())" if pk_type == "uniqueidentifier" else None,
                    "description": f"Primary key of {tname}" if (g_idx % 2 == 0) else None
                })
        else:
            # No PK table (Heap)
            columns.append({
                "name": "RowIdentifier",
                "type": "bigint",
                "type_sql": "bigint",
                "nullable": True,
                "is_identity": False,
                "is_pk": False,
                "is_computed": False,
                "default": None,
                "description": "Legacy staging row identifier without PK constraint"
            })

        # Add 5 to 12 realistic business columns per table
        col_count = 5 + (g_idx % 8)
        for c_idx in range(col_count):
            c_name = f"Col_{c_idx + 1}"
            dtype_family, dtype_sql, is_comp = DATA_TYPES[(g_idx + c_idx) % len(DATA_TYPES)]
            is_null = (c_idx % 3 != 0)
            default_val = None

            if dtype_family == "datetime2":
                default_val = "(sysutcdatetime())"
                c_name = "CreatedAtUtc" if c_idx == 0 else f"EventTimestamp_{c_idx}"
            elif dtype_family == "bit":
                default_val = "((0))"
                c_name = "IsActive" if c_idx == 1 else f"Flag_{c_idx}"
            elif dtype_family == "int":
                c_name = f"StatusCode_{c_idx}"
            elif dtype_family == "decimal":
                c_name = f"Amount_{c_idx}"
            elif dtype_family == "nvarchar" and "100" in dtype_sql:
                c_name = f"Name_{c_idx}"
            elif dtype_family == "uniqueidentifier":
                c_name = f"CorrelationGuid_{c_idx}"
            elif dtype_family == "xml":
                c_name = f"PayloadXml_{c_idx}"
            elif dtype_family == "varbinary":
                c_name = f"HashBytes_{c_idx}"

            # Plant SEC-02 (ColumnDefault secret)
            if tname == "tbl_CustomerIntegrationKeys" and c_idx == 2:
                c_name = "ApiKeyDefault"
                dtype_family = "nvarchar"
                dtype_sql = "nvarchar(100)"
                default_val = "('FAKE_tok_live_998877665544332211')"
                is_null = False

            has_desc = ((g_idx + c_idx) % 5 == 0)
            desc = f"Business attribute {c_name} for {tname}" if has_desc else None

            columns.append({
                "name": c_name,
                "type": dtype_family,
                "type_sql": dtype_sql,
                "nullable": is_null,
                "is_identity": False,
                "is_pk": False,
                "is_computed": False,
                "default": default_val,
                "description": desc
            })

        # Computed column in ~20% of tables
        if g_idx % 5 == 2:
            is_persisted = (g_idx % 10 == 2)
            # Find a numeric column to compute from, or fallback to PK/RowIdentifier
            numeric_cols = [c["name"] for c in columns if c["type"] in ("int", "bigint", "decimal") and not c["is_computed"]]
            calc_col = numeric_cols[0] if numeric_cols else ("RowIdentifier" if not has_pk else f"{tname}Id")
            columns.append({
                "name": "TotalWithTax",
                "type": "decimal",
                "type_sql": f"AS (CONVERT([decimal](18,2),(1.15)*[{calc_col}]))" + (" PERSISTED" if is_persisted else ""),
                "nullable": True,
                "is_identity": False,
                "is_pk": False,
                "is_computed": True,
                "is_persisted": is_persisted,
                "default": None,
                "description": "Calculated gross amount including tax"
            })

        # Table description (40% have extended properties)
        has_table_desc = (g_idx % 5 < 2)
        table_desc = f"Domain master entity for {schema}.{tname}" if has_table_desc else None

        # Plant SEC-03 (Extended property secret on support.tbl_PaymentGateways)
        if tname == "tbl_PaymentGateways":
            table_desc = "Primary payment gateway registry. Production Secret: FAKE_sec_key_4433221100aabbccddeeff"

        table_models.append({
            "global_idx": g_idx,
            "schema": schema,
            "name": tname,
            "has_pk": has_pk,
            "is_composite_pk": has_pk and (g_idx % 25 == 0),
            "columns": columns,
            "description": table_desc,
            "indexes": [],
            "unique_constraints": [],
            "check_constraints": [],
            "foreign_keys": []
        })

    # 2. Add Keys, Constraints & Indexes
    # Unique constraints on some tables
    for tm in table_models:
        g_idx = tm["global_idx"]
        if g_idx % 7 == 3:
            col_to_unq = tm["columns"][1]["name"]
            tm["unique_constraints"].append({
                "name": f"UQ_{tm['schema']}_{tm['name']}_{col_to_unq}",
                "columns": [col_to_unq]
            })

        # Check constraints
        if g_idx % 6 == 2:
            tm["check_constraints"].append({
                "name": f"CK_{tm['schema']}_{tm['name']}_PositiveStatus",
                "definition": f"([{tm['columns'][-1]['name']}] IS NULL OR [{tm['columns'][1]['name']}] >= 0)"
            })

    # Foreign Keys: single and composite, self-referencing, intra-schema and cross-schema
    # Planted design issue for FR-DB-09: at least 12 FKs without supporting index
    # We will track all generated FKs and explicitly designate 14 specific FKs across schemas as unindexed.
    fk_counter = 0
    unindexed_fk_keys = {
        ("sales", 1), ("sales", 5),
        ("inventory", 2), ("inventory", 7),
        ("hr", 3), ("hr", 8),
        ("finance", 4), ("finance", 9),
        ("logistics", 2), ("logistics", 6),
        ("crm", 3), ("crm", 7),
        ("procurement", 4), ("billing", 5)
    }
    schema_fk_counters = {s: 0 for s in SCHEMAS}

    for i, tm in enumerate(table_models):
        if not tm["has_pk"]:
            continue

        # Add 1 to 2 FKs for most tables
        if i > 0 and (i % 3 != 0):
            # Target table is an earlier table in the same schema (clustering)
            same_schema_targets = [t for t in table_models[:i] if t["schema"] == tm["schema"] and t["has_pk"] and not t["is_composite_pk"]]
            if same_schema_targets:
                target = same_schema_targets[i % len(same_schema_targets)]
                fk_col_name = f"{target['name']}Id_FK"
                # Add FK column
                tm["columns"].append({
                    "name": fk_col_name,
                    "type": target["columns"][0]["type"],
                    "type_sql": target["columns"][0]["type"],
                    "nullable": True,
                    "is_identity": False,
                    "is_pk": False,
                    "is_computed": False,
                    "default": None,
                    "description": f"Foreign key reference to {target['schema']}.{target['name']}"
                })

                fk_name = f"FK_{tm['schema']}_{tm['name']}_{target['name']}"
                schema_fk_counters[tm["schema"]] += 1
                curr_count = schema_fk_counters[tm["schema"]]
                has_supporting_index = (tm["schema"], curr_count) not in unindexed_fk_keys

                tm["foreign_keys"].append({
                    "name": fk_name,
                    "columns": [fk_col_name],
                    "target_schema": target["schema"],
                    "target_table": target["name"],
                    "target_columns": [target["columns"][0]["name"]],
                    "has_supporting_index": has_supporting_index,
                    "is_cross_schema": (target["schema"] != tm["schema"])
                })

                if has_supporting_index:
                    tm["indexes"].append({
                        "name": f"IX_{tm['schema']}_{tm['name']}_{fk_col_name}",
                        "columns": [fk_col_name],
                        "is_unique": False
                    })

                fk_counter += 1

        # Self-referencing FK on every 30th table
        if i % 30 == 10 and not tm["is_composite_pk"]:
            fk_col_name = f"Parent{tm['columns'][0]['name']}"
            tm["columns"].append({
                "name": fk_col_name,
                "type": tm["columns"][0]["type"],
                "type_sql": tm["columns"][0]["type"],
                "nullable": True,
                "is_identity": False,
                "is_pk": False,
                "is_computed": False,
                "default": None,
                "description": f"Hierarchical self-reference in {tm['name']}"
            })
            fk_name = f"FK_{tm['schema']}_{tm['name']}_Self"
            tm["foreign_keys"].append({
                "name": fk_name,
                "columns": [fk_col_name],
                "target_schema": tm["schema"],
                "target_table": tm["name"],
                "target_columns": [tm["columns"][0]["name"]],
                "has_supporting_index": True,
                "is_cross_schema": False
            })
            tm["indexes"].append({
                "name": f"IX_{tm['schema']}_{tm['name']}_{fk_col_name}",
                "columns": [fk_col_name],
                "is_unique": False
            })
            fk_counter += 1

        # Cross-schema FKs (minority: ~15 across entire DB)
        if i % 33 == 15 and i > 50:
            diff_schema_targets = [t for t in table_models[:i] if t["schema"] != tm["schema"] and t["has_pk"] and not t["is_composite_pk"]]
            if diff_schema_targets:
                target = diff_schema_targets[i % len(diff_schema_targets)]
                fk_col_name = f"Cross_{target['schema']}_{target['name']}Id"
                tm["columns"].append({
                    "name": fk_col_name,
                    "type": target["columns"][0]["type"],
                    "type_sql": target["columns"][0]["type"],
                    "nullable": True,
                    "is_identity": False,
                    "is_pk": False,
                    "is_computed": False,
                    "default": None,
                    "description": f"Cross-domain link to {target['schema']}.{target['name']}"
                })
                fk_name = f"FK_{tm['schema']}_{tm['name']}_To_{target['schema']}_{target['name']}"
                tm["foreign_keys"].append({
                    "name": fk_name,
                    "columns": [fk_col_name],
                    "target_schema": target["schema"],
                    "target_table": target["name"],
                    "target_columns": [target["columns"][0]["name"]],
                    "has_supporting_index": True,
                    "is_cross_schema": True
                })
                tm["indexes"].append({
                    "name": f"IX_{tm['schema']}_{tm['name']}_{fk_col_name}",
                    "columns": [fk_col_name],
                    "is_unique": False
                })
                fk_counter += 1

    # 3. Views (60 views across schemas)
    views = []
    for v_idx in range(60):
        schema = SCHEMAS[v_idx % len(SCHEMAS)]
        # Pick 1-2 tables from this schema to view
        cand_tables = [t for t in table_models if t["schema"] == schema]
        t1 = cand_tables[v_idx % len(cand_tables)]
        t2 = cand_tables[(v_idx + 1) % len(cand_tables)]

        v_name = f"vw_{t1['name']}_Summary_{v_idx + 1}"
        referenced_tables = [f"{schema}.{t1['name']}"]

        # Plant SEC-04 (View secret literal in billing.vw_GatewayDiagnosticSummary)
        if schema == "billing" and v_idx == 8:
            v_name = "vw_GatewayDiagnosticSummary"
            v_sql = f"""CREATE VIEW {schema}.{v_name} AS
SELECT
    t.{t1['columns'][0]['name']},
    'FAKE_webhook_secret_abcdef123456' AS DiagnosticToken,
    t.{t1['columns'][1]['name']}
FROM {schema}.{t1['name']} t;"""
        elif v_idx % 3 == 0 and t1["name"] != t2["name"]:
            referenced_tables.append(f"{schema}.{t2['name']}")
            v_sql = f"""CREATE VIEW {schema}.{v_name} AS
SELECT
    t1.{t1['columns'][0]['name']},
    t1.{t1['columns'][1]['name']},
    t2.{t2['columns'][0]['name']} AS JoinedKey
FROM {schema}.{t1['name']} t1
CROSS JOIN {schema}.{t2['name']} t2;"""
        else:
            v_sql = f"""CREATE VIEW {schema}.{v_name} AS
SELECT
    t.{t1['columns'][0]['name']},
    t.{t1['columns'][1]['name']}
FROM {schema}.{t1['name']} t;"""

        views.append({
            "schema": schema,
            "name": v_name,
            "definition": v_sql,
            "referenced_tables": referenced_tables
        })

    # 4. Stored Procedures (120 procs)
    # FR-DB-03/05: Operations: SELECT, INSERT, UPDATE, DELETE, EXEC chains, temp tables, MERGE
    # AT-20: 8 procedures with dynamic SQL (EXEC(@sql), sp_executesql)
    # FR-DB-04: 3 cross-database (3-part names) and 1 linked-server (4-part name)
    # FR-DB-12: 1 WITH ENCRYPTION procedure
    procedures = []
    at20_procs = []
    cross_db_procs = []
    encrypted_procs = []

    for p_idx in range(120):
        schema = SCHEMAS[p_idx % len(SCHEMAS)]
        cand_tables = [t for t in table_models if t["schema"] == schema]
        t1 = cand_tables[p_idx % len(cand_tables)]
        t2 = cand_tables[(p_idx + 1) % len(cand_tables)]
        p_name = f"usp_{t1['name']}_Action_{p_idx + 1}"

        ops = []
        ref_tables = [f"{schema}.{t1['name']}"]
        nested_exec = None
        has_dynamic_sql = False
        is_encrypted = False
        external_refs = []

        # AT-07 plant: SEC-01 in procurement.usp_SyncVendorCatalog
        if schema == "procurement" and p_idx == 6:
            p_name = "usp_SyncVendorCatalog"
            ops = ["SELECT"]
            body = f"""CREATE PROCEDURE {schema}.{p_name}
    @VendorId INT
AS
BEGIN
    SET NOCOUNT ON;
    -- Internal connection literal with embedded secret:
    -- Server=tcp:vendorhub.database.windows.net;User=sync_agent;Password=FAKE_SecretPassword987!;
    SELECT t.{t1['columns'][0]['name']}, t.{t1['columns'][1]['name']}
    FROM {schema}.{t1['name']} t
    WHERE t.{t1['columns'][0]['name']} = @VendorId;
END;"""

        # AT-20: 8 dynamic SQL procs
        elif p_idx in [10, 25, 40, 55, 70, 85, 100, 115]:
            has_dynamic_sql = True
            at20_procs.append(f"{schema}.{p_name}")
            ops = ["EXECUTE_DYNAMIC_SQL"]
            body = f"""CREATE PROCEDURE {schema}.{p_name}
    @TableName NVARCHAR(128),
    @FilterValue INT
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @sql NVARCHAR(MAX) = N'SELECT * FROM ' + QUOTENAME(@TableName) + N' WHERE Id = ' + CAST(@FilterValue AS NVARCHAR(20));
    EXEC sp_executesql @sql;
END;"""

        # FR-DB-04: 3 cross-database references
        elif p_idx in [15, 30, 45]:
            cross_db_name = f"RemoteErpDb.shared.{t1['name']}"
            external_refs.append(cross_db_name)
            cross_db_procs.append(f"{schema}.{p_name}")
            ops = ["SELECT"]
            body = f"""CREATE PROCEDURE {schema}.{p_name}
AS
BEGIN
    SET NOCOUNT ON;
    SELECT * FROM {cross_db_name};
END;"""

        # FR-DB-04: 1 linked-server reference
        elif p_idx == 60:
            linked_server_name = f"[LINKED_SRV_ORACLE].[RemoteCatalog].[catalog].[PartMaster]"
            external_refs.append(linked_server_name)
            cross_db_procs.append(f"{schema}.{p_name}")
            ops = ["SELECT"]
            body = f"""CREATE PROCEDURE {schema}.{p_name}
AS
BEGIN
    SET NOCOUNT ON;
    -- FR-DB-04: 4-part linked-server reference executed dynamically to allow clean DDL creation without live network link
    EXEC sp_executesql N'SELECT * FROM {linked_server_name}';
END;"""

        # FR-DB-12: 1 WITH ENCRYPTION procedure
        elif p_idx == 75:
            is_encrypted = True
            encrypted_procs.append(f"{schema}.{p_name}")
            ops = ["SELECT"]
            body = f"""CREATE PROCEDURE {schema}.{p_name}
WITH ENCRYPTION
AS
BEGIN
    SET NOCOUNT ON;
    SELECT t.{t1['columns'][0]['name']} FROM {schema}.{t1['name']} t;
END;"""

        # Normal varied procedures (INSERT, UPDATE, DELETE, MERGE, temp tables, nested EXEC)
        else:
            mod = p_idx % 5
            # Find a safe text or int column to update/insert
            target_col = t1['columns'][1]
            for c in t1['columns'][1:]:
                if c['type'] in ('nvarchar', 'varchar'):
                    target_col = c
                    break

            col_sql_literal = f"N'UpdatedVal'" if target_col['type'] in ('nvarchar', 'varchar') else ("1" if target_col['type'] in ('int', 'bigint', 'bit') else "NULL")
            param_type = target_col['type_sql'] if target_col['type'] in ('nvarchar', 'varchar', 'int', 'bigint') else "NVARCHAR(100)"
            param_val_expr = "@Val" if target_col['type'] in ('nvarchar', 'varchar', 'int', 'bigint') else "NULL"

            pk_col = t1['columns'][0]
            pk_param_type = pk_col['type'] if pk_col['type'] in ('int', 'bigint', 'uniqueidentifier') else "BIGINT"
            pk_match_literal = "'00000000-0000-0000-0000-000000000000'" if pk_col['type'] == 'uniqueidentifier' else "-1"

            if mod == 0:
                ops = ["SELECT"]
                body = f"""CREATE PROCEDURE {schema}.{p_name}
    @Id {pk_param_type} = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT t.{pk_col['name']}
    FROM {schema}.{t1['name']} t
    WHERE (@Id IS NULL OR t.{pk_col['name']} = @Id);
END;"""
            elif mod == 1:
                ops = ["INSERT"]
                body = f"""CREATE PROCEDURE {schema}.{p_name}
    @Val {param_type} = {col_sql_literal}
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO {schema}.{t1['name']} ({target_col['name']})
    VALUES ({param_val_expr});
END;"""
            elif mod == 2:
                ops = ["UPDATE", "DELETE"]
                body = f"""CREATE PROCEDURE {schema}.{p_name}
    @TargetId {pk_param_type}
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE {schema}.{t1['name']}
    SET {target_col['name']} = {col_sql_literal}
    WHERE {pk_col['name']} = @TargetId;

    DELETE FROM {schema}.{t1['name']}
    WHERE {pk_col['name']} = {pk_match_literal};
END;"""
            elif mod == 3:
                # Nested EXEC chain
                target_proc = f"{schema}.usp_{t1['name']}_Action_{p_idx}"
                nested_exec = target_proc
                ops = ["SELECT", "EXEC"]
                body = f"""CREATE PROCEDURE {schema}.{p_name}
AS
BEGIN
    SET NOCOUNT ON;
    SELECT COUNT(*) FROM {schema}.{t1['name']};
    EXEC {target_proc};
END;"""
            else:
                # Temp table usage
                ops = ["SELECT", "INSERT"]
                body = f"""CREATE PROCEDURE {schema}.{p_name}
AS
BEGIN
    SET NOCOUNT ON;
    CREATE TABLE #StagingBuffer (BufferId BIGINT, BufferVal NVARCHAR(100));
    INSERT INTO #StagingBuffer (BufferId, BufferVal)
    SELECT t.{t1['columns'][0]['name']}, CAST(t.{t1['columns'][1]['name']} AS NVARCHAR(100))
    FROM {schema}.{t1['name']} t;

    SELECT * FROM #StagingBuffer;
    DROP TABLE #StagingBuffer;
END;"""

        procedures.append({
            "schema": schema,
            "name": p_name,
            "definition": body,
            "operations": ops,
            "referenced_tables": ref_tables,
            "nested_exec": nested_exec,
            "has_dynamic_sql": has_dynamic_sql,
            "is_encrypted": is_encrypted,
            "external_references": external_refs
        })

    # 5. Functions (30 functions: scalar, inline TVF, multi-statement TVF)
    functions = []
    for f_idx in range(30):
        schema = SCHEMAS[f_idx % len(SCHEMAS)]
        cand_tables = [t for t in table_models if t["schema"] == schema]
        t1 = cand_tables[f_idx % len(cand_tables)]

        f_type = "Scalar" if (f_idx % 3 == 0) else ("InlineTVF" if (f_idx % 3 == 1) else "MultiStatementTVF")
        f_name = f"fn_{t1['name']}_{f_type}_{f_idx + 1}"

        # Plant SEC-06 in crm.fn_HashCustomerPin (Scalar)
        if schema == "crm" and f_idx == 5:
            f_name = "fn_HashCustomerPin"
            f_type = "Scalar"
            f_sql = f"""CREATE FUNCTION {schema}.{f_name} (@Pin INT)
RETURNS VARCHAR(64)
AS
BEGIN
    -- Secret salt value for PIN hashing
    DECLARE @Salt VARCHAR(32) = 'FAKE_salt_value_776655443322';
    RETURN CONVERT(VARCHAR(64), HASHBYTES('SHA2_256', CAST(@Pin AS VARCHAR(10)) + @Salt), 2);
END;"""
        elif f_type == "Scalar":
            f_sql = f"""CREATE FUNCTION {schema}.{f_name} (@InputVal INT)
RETURNS INT
AS
BEGIN
    RETURN ISNULL(@InputVal, 0) + 1;
END;"""
        elif f_type == "InlineTVF":
            f_sql = f"""CREATE FUNCTION {schema}.{f_name} (@Threshold INT)
RETURNS TABLE
AS
RETURN (
    SELECT t.{t1['columns'][0]['name']}, t.{t1['columns'][1]['name']}
    FROM {schema}.{t1['name']} t
);"""
        else:
            f_sql = f"""CREATE FUNCTION {schema}.{f_name} (@MaxItems INT)
RETURNS @Result TABLE (ItemId BIGINT, ItemName NVARCHAR(100))
AS
BEGIN
    INSERT INTO @Result (ItemId, ItemName)
    SELECT TOP (@MaxItems) t.{t1['columns'][0]['name']}, CAST(t.{t1['columns'][1]['name']} AS NVARCHAR(100))
    FROM {schema}.{t1['name']} t;
    RETURN;
END;"""

        functions.append({
            "schema": schema,
            "name": f_name,
            "type": f_type,
            "definition": f_sql,
            "referenced_tables": [f"{schema}.{t1['name']}"] if f_type != "Scalar" else []
        })

    # 6. Triggers (40 triggers)
    triggers = []
    for trg_idx in range(40):
        schema = SCHEMAS[trg_idx % len(SCHEMAS)]
        cand_tables = [t for t in table_models if t["schema"] == schema]
        t1 = cand_tables[trg_idx % len(cand_tables)]
        trg_name = f"trg_{t1['name']}_Audit_{trg_idx + 1}"

        # Plant SEC-05 in hr.trg_EmployeeSalaries_Audit
        if schema == "hr" and trg_idx == 2:
            trg_name = "trg_EmployeeSalaries_Audit"
            trg_sql = f"""CREATE TRIGGER {schema}.{trg_name}
ON {schema}.{t1['name']}
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    -- Audit token signature: FAKE_hmac_signature_key_998877
    DECLARE @Signature VARCHAR(64) = 'FAKE_hmac_signature_key_998877';
    INSERT INTO {schema}.{t1['name']} ({t1['columns'][1]['name']})
    SELECT N'AuditSignature:' + @Signature FROM inserted;
END;"""
        else:
            trg_sql = f"""CREATE TRIGGER {schema}.{trg_name}
ON {schema}.{t1['name']}
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE({t1['columns'][1]['name']})
    BEGIN
        SELECT 1 FROM inserted;
    END;
END;"""

        triggers.append({
            "schema": schema,
            "name": trg_name,
            "parent_table": f"{schema}.{t1['name']}",
            "definition": trg_sql
        })

    # 7. Unreferenced Objects (at least 10 tables never referenced by any view or procedure)
    # Collect all tables referenced by any view, procedure, function, trigger
    referenced_tables_set = set()
    for v in views:
        for r in v["referenced_tables"]:
            referenced_tables_set.add(r)
    for p in procedures:
        for r in p["referenced_tables"]:
            referenced_tables_set.add(r)
    for f in functions:
        for r in f["referenced_tables"]:
            referenced_tables_set.add(r)
    for t in triggers:
        referenced_tables_set.add(t["parent_table"])

    all_tables_full_names = [f"{tm['schema']}.{tm['name']}" for tm in table_models]
    unreferenced_tables = [t for t in all_tables_full_names if t not in referenced_tables_set]
    assert len(unreferenced_tables) >= 10, f"Expected at least 10 unreferenced tables, found {len(unreferenced_tables)}"

    # 8. Database Roles (4 roles with GRANT/DENY)
    roles = []
    permissions = []
    for r in ROLES:
        roles.append(r)

    # Permissions on selected tables/procedures
    permissions.append({"role": "app_reader", "permission": "SELECT", "schema": "sales", "state": "GRANT"})
    permissions.append({"role": "app_writer", "permission": "INSERT, UPDATE", "schema": "sales", "state": "GRANT"})
    permissions.append({"role": "app_analyst", "permission": "SELECT", "schema": "analytics", "state": "GRANT"})
    permissions.append({"role": "app_admin", "permission": "CONTROL", "schema": "finance", "state": "GRANT"})
    permissions.append({"role": "app_analyst", "permission": "SELECT", "schema": "hr", "state": "DENY"})

    return {
        "schemas": SCHEMAS,
        "roles": roles,
        "permissions": permissions,
        "tables": table_models,
        "views": views,
        "procedures": procedures,
        "functions": functions,
        "triggers": triggers,
        "planted_no_pk_tables": [f"{table_models[i]['schema']}.{table_models[i]['name']}" for i in sorted(no_pk_table_indices)],
        "planted_fks_without_index": [
            f"{tm['schema']}.{tm['name']}.{fk['name']}"
            for tm in table_models
            for fk in tm["foreign_keys"]
            if not fk["has_supporting_index"]
        ],
        "planted_unreferenced_objects": unreferenced_tables[:15],
        "at20_dynamic_sql_procedures": at20_procs,
        "fr_db04_external_reference_procedures": cross_db_procs,
        "fr_db12_encrypted_procedures": encrypted_procs,
        "planted_secrets": FAKE_SECRETS,
        "limits": {
            "linked_server_execution": "Live SQL Server fixture executes linked-server 4-part name query dynamically via sp_executesql to avoid compile-time remote endpoint network dependency. The direct static 4-part name statement is provided in static-samples/linked-server-direct.sql for offline T-SQL parser tests.",
            "supported_sql_range": "SQL Server 2016 through 2025; 2012/2014 best effort. Catalog extraction queries aggregate in C# without STRING_AGG/STRING_SPLIT."
        },
        "static_samples": [
            {
                "file": "static-samples/linked-server-direct.sql",
                "purpose": "Static T-SQL parser verification for direct 4-part linked-server statements (M3b)",
                "expected_parse_facts": [
                    {
                        "operation": "SELECT",
                        "linked_server": "LINKED_SRV_ORACLE",
                        "remote_database": "RemoteCatalog",
                        "remote_schema": "catalog",
                        "remote_object": "PartMaster"
                    },
                    {
                        "operation": "INSERT_SELECT",
                        "target_table": "inventory.tbl_PartLocalCache",
                        "linked_server": "LINKED_SRV_ORACLE",
                        "remote_database": "RemoteCatalog",
                        "remote_schema": "catalog",
                        "remote_object": "PartMaster"
                    }
                ]
            }
        ]
    }

def emit_tsql(model: Dict[str, Any]) -> str:
    lines = []
    lines.append("-- ===========================================================================")
    lines.append("-- AppBrief 500-Table Test Fixture (db500)")
    lines.append("-- Generated deterministically by tools/generate-db500-fixture.py")
    lines.append("-- Strictly DDL: No data rows (no INSERT INTO ... VALUES)")
    lines.append("-- ===========================================================================")
    lines.append("")
    lines.append("SET ANSI_NULLS ON;")
    lines.append("GO")
    lines.append("SET QUOTED_IDENTIFIER ON;")
    lines.append("GO")
    lines.append("")
    # 1. Schemas
    lines.append("-- 1. Schemas")
    for s in model["schemas"]:
        lines.append(f"IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = '{s}')")
        lines.append(f"    EXEC('CREATE SCHEMA [{s}];');")
        lines.append("GO")
    lines.append("")

    # 2. Database Roles
    lines.append("-- 2. Roles")
    for r in model["roles"]:
        lines.append(f"IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = '{r}' AND type = 'R')")
        lines.append(f"    CREATE ROLE [{r}];")
        lines.append("GO")
    lines.append("")

    # 3. Tables (Drop if exists in reverse order if re-running)
    lines.append("-- 3. Tables")
    for tm in model["tables"]:
        s = tm["schema"]
        t = tm["name"]
        lines.append(f"IF OBJECT_ID('[{s}].[{t}]', 'U') IS NOT NULL DROP TABLE [{s}].[{t}];")
        lines.append("GO")

        col_defs = []
        for col in tm["columns"]:
            cname = col["name"]
            csql = col["type_sql"]
            if col["is_computed"]:
                col_defs.append(f"    [{cname}] {csql}")
            else:
                null_str = "NULL" if col["nullable"] else "NOT NULL"
                default_str = f" DEFAULT {col['default']}" if col["default"] else ""
                col_defs.append(f"    [{cname}] {csql} {null_str}{default_str}")

        # Primary Key constraint
        pk_cols = [c["name"] for c in tm["columns"] if c["is_pk"]]
        if pk_cols:
            pk_col_str = ", ".join([f"[{c}] ASC" for c in pk_cols])
            col_defs.append(f"    CONSTRAINT [PK_{s}_{t}] PRIMARY KEY CLUSTERED ({pk_col_str})")

        # Unique constraints
        for uq in tm["unique_constraints"]:
            uq_col_str = ", ".join([f"[{c}] ASC" for c in uq["columns"]])
            col_defs.append(f"    CONSTRAINT [{uq['name']}] UNIQUE ({uq_col_str})")

        # Check constraints
        for ck in tm["check_constraints"]:
            col_defs.append(f"    CONSTRAINT [{ck['name']}] CHECK {ck['definition']}")

        col_body = ",\n".join(col_defs)
        lines.append(f"CREATE TABLE [{s}].[{t}] (\n{col_body}\n);")
        lines.append("GO")

        # Extended property on table
        if tm["description"]:
            clean_desc = tm["description"].replace("'", "''")
            lines.append(f"EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'{clean_desc}', @level0type=N'SCHEMA', @level0name=N'{s}', @level1type=N'TABLE', @level1name=N'{t}';")
            lines.append("GO")

        # Extended property on columns
        for col in tm["columns"]:
            if col.get("description"):
                clean_cdesc = col["description"].replace("'", "''")
                lines.append(f"EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'{clean_cdesc}', @level0type=N'SCHEMA', @level0name=N'{s}', @level1type=N'TABLE', @level1name=N'{t}', @level2type=N'COLUMN', @level2name=N'{col['name']}';")
                lines.append("GO")

    lines.append("")

    # 4. Foreign Keys
    lines.append("-- 4. Foreign Keys")
    for tm in model["tables"]:
        s = tm["schema"]
        t = tm["name"]
        for fk in tm["foreign_keys"]:
            fk_cols = ", ".join([f"[{c}]" for c in fk["columns"]])
            tgt_cols = ", ".join([f"[{c}]" for c in fk["target_columns"]])
            lines.append(f"ALTER TABLE [{s}].[{t}] WITH CHECK ADD CONSTRAINT [{fk['name']}] FOREIGN KEY ({fk_cols}) REFERENCES [{fk['target_schema']}].[{fk['target_table']}] ({tgt_cols});")
            lines.append("GO")
    lines.append("")

    # 5. Indexes (Non-clustered secondary & supporting indexes)
    lines.append("-- 5. Secondary Indexes")
    for tm in model["tables"]:
        s = tm["schema"]
        t = tm["name"]
        for ix in tm["indexes"]:
            ix_cols = ", ".join([f"[{c}] ASC" for c in ix["columns"]])
            unq_str = "UNIQUE " if ix["is_unique"] else ""
            lines.append(f"CREATE {unq_str}NONCLUSTERED INDEX [{ix['name']}] ON [{s}].[{t}] ({ix_cols});")
            lines.append("GO")
    lines.append("")

    # 6. Views
    lines.append("-- 6. Views")
    for v in model["views"]:
        lines.append(f"IF OBJECT_ID('[{v['schema']}].[{v['name']}]', 'V') IS NOT NULL DROP VIEW [{v['schema']}].[{v['name']}];")
        lines.append("GO")
        lines.append(v["definition"])
        lines.append("GO")
    lines.append("")

    # 7. Functions
    lines.append("-- 7. Functions")
    for f in model["functions"]:
        lines.append(f"IF OBJECT_ID('[{f['schema']}].[{f['name']}]') IS NOT NULL DROP FUNCTION [{f['schema']}].[{f['name']}];")
        lines.append("GO")
        lines.append(f["definition"])
        lines.append("GO")
    lines.append("")

    # 8. Stored Procedures
    lines.append("-- 8. Stored Procedures")
    for p in model["procedures"]:
        lines.append(f"IF OBJECT_ID('[{p['schema']}].[{p['name']}]', 'P') IS NOT NULL DROP PROCEDURE [{p['schema']}].[{p['name']}];")
        lines.append("GO")
        lines.append(p["definition"])
        lines.append("GO")
    lines.append("")

    # 9. Triggers
    lines.append("-- 9. Triggers")
    for trg in model["triggers"]:
        lines.append(f"IF OBJECT_ID('[{trg['schema']}].[{trg['name']}]', 'TR') IS NOT NULL DROP TRIGGER [{trg['schema']}].[{trg['name']}];")
        lines.append("GO")
        lines.append(trg["definition"])
        lines.append("GO")
    lines.append("")

    # 10. Role Permissions
    lines.append("-- 10. Object Permissions")
    for perm in model["permissions"]:
        lines.append(f"{perm['state']} {perm['permission']} ON SCHEMA::[{perm['schema']}] TO [{perm['role']}];")
        lines.append("GO")
    lines.append("")

    return "\n".join(lines)

def emit_ps1() -> str:
    return """<#
.SYNOPSIS
    Applies the AppBrief 500-table sample database fixture to a local SQL Server or LocalDB instance.

.PARAMETER ServerInstance
    Target SQL Server instance (default: '(localdb)\\MSSQLLocalDB').

.PARAMETER DatabaseName
    Target database name (default: 'AppBrief_Db500').

.PARAMETER DropIfExists
    Drop and recreate the database (default: $true).
#>
param(
    [string]$ServerInstance = "(localdb)\\MSSQLLocalDB",
    [string]$DatabaseName = "AppBrief_Db500",
    [switch]$DropIfExists = $true
)

$ErrorActionPreference = "Stop"

$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Definition
$schemaFile = Join-Path $scriptDir "schema.sql"

if (-not (Test-Path $schemaFile)) {
    throw "schema.sql not found at '$schemaFile'."
}

Write-Host "Connecting to instance '$ServerInstance'..."

$dropCondition = if ($DropIfExists) { "1 = 1" } else { "1 = 0" }

# Create database if requested
$createDbSql = @"
IF DB_ID('$DatabaseName') IS NOT NULL AND $dropCondition
BEGIN
    ALTER DATABASE [$DatabaseName] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE [$DatabaseName];
END;

IF DB_ID('$DatabaseName') IS NULL
BEGIN
    CREATE DATABASE [$DatabaseName];
END;
"@

sqlcmd -S $ServerInstance -E -Q $createDbSql -b
if ($LASTEXITCODE -ne 0) {
    throw "Failed to create database '$DatabaseName' on '$ServerInstance'."
}

Write-Host "Applying schema.sql to '$DatabaseName'..."
sqlcmd -S $ServerInstance -d $DatabaseName -E -i $schemaFile -b
if ($LASTEXITCODE -ne 0) {
    throw "Failed to execute schema.sql on '$DatabaseName'."
}

Write-Host "Successfully applied AppBrief 500-table database fixture to '$DatabaseName' on '$ServerInstance'."
"""

def emit_readme(model: Dict[str, Any]) -> str:
    total_fks = sum(len(t["foreign_keys"]) for t in model["tables"])
    total_indexes = sum(len(t["indexes"]) for t in model["tables"])
    return f"""# AppBrief 500-Table Sample Database Fixture (db500)

This fixture provides a realistic 500-table enterprise database schema designed for milestone verification:
- **AT-02**: Verification of full database dictionary and ERD subject area generation.
- **AT-07**: Verification of secret masking across schema objects, procedure bodies, defaults, and extended properties.
- **AT-19**: Verification that extraction operates with read-only permissions and does not modify the target database.
- **AT-20**: Verification of diagnostic limitation reporting for unsupported dynamic SQL and reflection patterns.

## Object Inventory

| Object Category | Count | Specification Rule | Notes |
| :--- | :--- | :--- | :--- |
| **Schemas / Subject Areas** | {len(model['schemas'])} | FR-DB-06 | sales, inventory, hr, finance, logistics, crm, procurement, catalog, billing, support, analytics, compliance |
| **Tables** | {len(model['tables'])} | AT-02, FR-DB-01 | Minimum 15 tables per subject area, diverse data types |
| **Views** | {len(model['views'])} | FR-DB-02 | Single and joined views across domain entities |
| **Stored Procedures** | {len(model['procedures'])} | FR-DB-02, FR-DB-03 | Known SELECT/INSERT/UPDATE/DELETE/EXEC operations |
| **Functions** | {len(model['functions'])} | FR-DB-02 | Scalar, Inline TVF, and Multi-statement TVF |
| **Triggers** | {len(model['triggers'])} | FR-DB-02 | DML triggers across multiple schemas |
| **Database Roles** | {len(model['roles'])} | FR-DB-02 | {', '.join(model['roles'])} with explicit GRANT/DENY permissions |
| **Foreign Keys** | {total_fks} | FR-DB-01 | Single, composite, self-referencing, and cross-subject-area |
| **Secondary Indexes** | {total_indexes} | FR-DB-01 | Supporting non-clustered indexes |

## Planted Design Observations & Limitation Cases

1. **Tables Without Primary Key (Heaps):** {len(model['planted_no_pk_tables'])} tables (e.g. `{model['planted_no_pk_tables'][0]}`).
2. **Foreign Keys Without Supporting Index:** {len(model['planted_fks_without_index'])} FKs.
3. **Unreferenced Objects:** {len(model['planted_unreferenced_objects'])} tables never referenced by any view or procedure.
4. **AT-20 Dynamic SQL Procedures:** {len(model['at20_dynamic_sql_procedures'])} procedures with concatenated dynamic SQL strings.
5. **FR-DB-04 External References:** 3 cross-database procedures (`RemoteErpDb.shared...`) and 1 linked-server procedure (`[LINKED_SRV_ORACLE]...`).
6. **FR-DB-12 Encrypted Procedure:** 1 procedure created `WITH ENCRYPTION`.
7. **AT-07 Planted Fake Secrets:** 6 secrets prefixed with `FAKE_` planted in procedure connection strings, column defaults, extended properties, view literals, trigger bodies, and function constants.

## Limits & Static Samples Note

- **Linked-Server Execution Limit:** In the live SQL Server fixture (`schema.sql`), the 4-part linked-server reference in `catalog.usp_Products_Action_60` is executed dynamically via `sp_executesql`. SQL Server's query compiler resolves static 4-part table references at procedure creation time, which requires an active network connection to the remote linked server and fails in isolated test environments.
- **Static Parser Sample:** The direct, unescaped 4-part linked-server statement is preserved in `static-samples/linked-server-direct.sql` for offline T-SQL parser verification in Milestone M3b. It is never executed in SQL Server and is not part of `schema.sql` or `apply-db500.ps1`.
- **Supported SQL Server Range:** SQL Server 2016 through 2025; 2012/2014 best effort. All catalog queries use SQL Server 2012-compatible catalog views without `STRING_AGG` or `STRING_SPLIT`.

## Application Instructions

To apply this fixture to a local SQL Server or LocalDB instance:
```powershell
./apply-db500.ps1 -ServerInstance "(localdb)\\MSSQLLocalDB" -DatabaseName "AppBrief_Db500"
```
"""

def main():
    target_dir = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "tests", "fixtures", "db500"))
    if len(sys.argv) > 1:
        target_dir = os.path.abspath(sys.argv[1])

    os.makedirs(target_dir, exist_ok=True)

    print(f"Building in-memory model (Seed={SEED})...")
    model = build_model()

    # Model counts summary
    print(f"Tables: {len(model['tables'])}")
    print(f"Views: {len(model['views'])}")
    print(f"Procedures: {len(model['procedures'])}")
    print(f"Functions: {len(model['functions'])}")
    print(f"Triggers: {len(model['triggers'])}")
    print(f"Roles: {len(model['roles'])}")

    # 1. expected-facts.json
    expected_facts_path = os.path.join(target_dir, "expected-facts.json")
    with open(expected_facts_path, "w", encoding="utf-8", newline="\n") as f:
        json.dump(model, f, indent=2, sort_keys=True)
    print(f"Wrote {expected_facts_path}")

    # 2. planted-secrets.json
    planted_secrets_path = os.path.join(target_dir, "planted-secrets.json")
    with open(planted_secrets_path, "w", encoding="utf-8", newline="\n") as f:
        json.dump(model["planted_secrets"], f, indent=2, sort_keys=True)
    print(f"Wrote {planted_secrets_path}")

    # 3. schema.sql
    schema_sql_path = os.path.join(target_dir, "schema.sql")
    tsql = emit_tsql(model)
    with open(schema_sql_path, "w", encoding="utf-8", newline="\n") as f:
        f.write(tsql)
    size_mb = os.path.getsize(schema_sql_path) / (1024 * 1024)
    print(f"Wrote {schema_sql_path} ({size_mb:.2f} MB)")

    # 4. apply-db500.ps1
    apply_ps1_path = os.path.join(target_dir, "apply-db500.ps1")
    with open(apply_ps1_path, "w", encoding="utf-8", newline="\n") as f:
        f.write(emit_ps1())
    print(f"Wrote {apply_ps1_path}")

    # 5. README.md
    readme_path = os.path.join(target_dir, "README.md")
    with open(readme_path, "w", encoding="utf-8", newline="\n") as f:
        f.write(emit_readme(model))
    print(f"Wrote {readme_path}")

    # 6. static-samples/linked-server-direct.sql
    static_samples_dir = os.path.join(target_dir, "static-samples")
    os.makedirs(static_samples_dir, exist_ok=True)
    static_sample_path = os.path.join(static_samples_dir, "linked-server-direct.sql")
    static_sql = """-- ===========================================================================
-- Static T-SQL Sample: Direct 4-Part Linked-Server Statements (FR-DB-04 / M3b)
-- NOTE: FOR OFFLINE T-SQL PARSER TESTING ONLY. DO NOT EXECUTE AGAINST SQL SERVER.
-- ===========================================================================

-- 1. Direct 4-part SELECT statement
SELECT PartId, PartNumber, UnitPrice
FROM [LINKED_SRV_ORACLE].[RemoteCatalog].[catalog].[PartMaster]
WHERE IsActive = 1;

-- 2. Direct 4-part INSERT INTO ... SELECT statement
INSERT INTO inventory.tbl_PartLocalCache (PartId, PartNumber, UnitPrice)
SELECT PartId, PartNumber, UnitPrice
FROM [LINKED_SRV_ORACLE].[RemoteCatalog].[catalog].[PartMaster]
WHERE LastUpdatedUtc >= DATEADD(day, -7, GETUTCDATE());
"""
    with open(static_sample_path, "w", encoding="utf-8", newline="\n") as f:
        f.write(static_sql)
    print(f"Wrote {static_sample_path}")

    total_dir_size_mb = sum(
        os.path.getsize(os.path.join(root, fn))
        for root, _, files in os.walk(target_dir)
        for fn in files
    ) / (1024 * 1024)
    print(f"Total fixture directory size: {total_dir_size_mb:.2f} MB")

if __name__ == "__main__":
    main()
