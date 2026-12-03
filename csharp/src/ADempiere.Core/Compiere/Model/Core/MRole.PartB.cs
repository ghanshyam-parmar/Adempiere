#nullable disable warnings
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Util;

namespace Compiere.Model.Core;

/// <summary>
/// Role with row/column/table/organization access control — part B (access maps, access SQL, merging).
/// Port of <c>org.compiere.model.MRole</c>.
/// </summary>
public partial class MRole
{
    /// <summary>The default role of the current context.</summary>
    public static MRole GetDefault() => GetDefault(Env.GetCtx(), false);

    /// <summary>The default role, optionally reloaded.</summary>
    public static MRole GetDefault(IDictionary<string, object?> ctx, bool reload)
    {
        var adRoleId = Env.GetContextAsInt(ctx, "#AD_Role_ID");
        var adUserId = Env.GetContextAsInt(ctx, "#AD_User_ID");
        var defaultRole = GetDefaultRole();
        if (reload || defaultRole is null)
        {
            defaultRole = Get(ctx, adRoleId, adUserId, reload);
            SetDefaultRole(defaultRole);
        }
        else if (defaultRole.Get_ValueAsInt(defaultRole.GetColumnIndex("AD_Role_ID")) != adRoleId
                 || defaultRole.GetAD_User_ID() != adUserId)
        {
            defaultRole = Get(ctx, adRoleId, adUserId, reload);
            SetDefaultRole(defaultRole);
        }

        return defaultRole;
    }

    /// <summary>The window access of the role, or <see langword="null"/> when not granted.</summary>
    public bool? GetWindowAccess(int adWindowId)
    {
        if (m_windowAccess is null)
        {
            m_windowAccess = new Dictionary<int, bool>(100);

            var client = MClient.Get(GetCtx(), AD_Client_ID);
            var aspFilter = "";
            if (client.IsUseASP == "Y")
            {
                aspFilter = BuildAspFilter("AD_Window_ID", "ASP_Window", "w", "AD_Window_ID",
                    client.AD_Client_ID, "AD_Tab_ID", "AD_Field_ID");
            }

            var sql = "SELECT AD_Window_ID, IsReadWrite FROM AD_Window_Access WHERE AD_Role_ID=? AND IsActive='Y'"
                      + aspFilter;
            try
            {
                using var statement = DB.PrepareStatement(sql,
                    [Get_ValueAsInt(GetColumnIndex("AD_Role_ID"))], Get_TrxName());
                using var reader = statement.ExecuteReader();
                while (reader.Read())
                {
                    m_windowAccess[reader.GetInt32(0)] = "Y".Equals(reader.IsDBNull(1) ? null : reader.GetString(1));
                }
            }
            catch (Exception e)
            {
                Log.Log(LogLevel.Severe, sql, e);
            }

            //
            Log.Fine("#" + m_windowAccess.Count);
            MergeIncludedAccess("m_windowAccess"); // metas-2009_0021_AP1_G94
        }

        var found = m_windowAccess.TryGetValue(adWindowId, out var cachedValue);
        bool? retValue = found ? cachedValue : null;

        // Check included roles - metas-2009_0021_AP1_G94
        if (!found)
        {
            foreach (var includedRole in GetIncludedRoles(false))
            {
                retValue = includedRole.GetWindowAccess(adWindowId);
                if (retValue is not null)
                {
                    break;
                }
            }
        }

        return retValue;
    }

    /// <summary>The process access of the role, or <see langword="null"/>.</summary>
    public bool? GetProcessAccess(int adProcessId) => CheckProcessAccess(adProcessId);

    /// <summary>The process access of the role (Java's <c>checkProcessAccess</c>).</summary>
    public bool? CheckProcessAccess(int adProcessId)
    {
        if (m_processAccess is null)
        {
            m_processAccess = new Dictionary<int, bool>(50);

            var client = MClient.Get(GetCtx(), AD_Client_ID);
            var aspFilter = "";
            if (client.IsUseASP == "Y")
            {
                aspFilter = BuildAspFilter("AD_Process_ID", "ASP_Process", "p", "AD_Process_ID",
                    client.AD_Client_ID, "AD_Process_Para_ID", null);
            }

            var sql = "SELECT AD_Process_ID, IsReadWrite FROM AD_Process_Access WHERE AD_Role_ID=? AND IsActive='Y'"
                      + aspFilter;
            try
            {
                using var statement = DB.PrepareStatement(sql,
                    [Get_ValueAsInt(GetColumnIndex("AD_Role_ID"))], Get_TrxName());
                using var reader = statement.ExecuteReader();
                while (reader.Read())
                {
                    m_processAccess[reader.GetInt32(0)] = "Y".Equals(reader.IsDBNull(1) ? null : reader.GetString(1));
                }
            }
            catch (Exception e)
            {
                Log.Log(LogLevel.Severe, sql, e);
            }

            MergeIncludedAccess("m_processAccess"); // metas-2009_0021_AP1_G94
        }

        return m_processAccess.ContainsKey(adProcessId) ? m_processAccess[adProcessId] : null;
    }

    /// <summary>The task access of the role, or <see langword="null"/>.</summary>
    public bool? GetTaskAccess(int adTaskId)
    {
        if (m_taskAccess is null)
        {
            m_taskAccess = new Dictionary<int, bool>(10);
            var client = MClient.Get(GetCtx(), AD_Client_ID);
            var aspFilter = "";
            if (client.IsUseASP == "Y")
            {
                aspFilter = BuildAspFilter("AD_Task_ID", "ASP_Task", "t", "AD_Task_ID",
                    client.AD_Client_ID, "AD_Task_ID", null);
            }

            var sql = "SELECT AD_Task_ID, IsReadWrite FROM AD_Task_Access WHERE AD_Role_ID=? AND IsActive='Y'"
                      + aspFilter;
            try
            {
                using var statement = DB.PrepareStatement(sql,
                    [Get_ValueAsInt(GetColumnIndex("AD_Role_ID"))], Get_TrxName());
                using var reader = statement.ExecuteReader();
                while (reader.Read())
                {
                    m_taskAccess[reader.GetInt32(0)] = "Y".Equals(reader.IsDBNull(1) ? null : reader.GetString(1));
                }
            }
            catch (Exception e)
            {
                Log.Log(LogLevel.Severe, sql, e);
            }

            MergeIncludedAccess("m_taskAccess"); // metas-2009_0021_AP1_G94
        }

        return m_taskAccess.ContainsKey(adTaskId) ? m_taskAccess[adTaskId] : null;
    }

    /// <summary>The form access of the role, or <see langword="null"/>.</summary>
    public bool? GetFormAccess(int adFormId)
    {
        if (m_formAccess is null)
        {
            m_formAccess = new Dictionary<int, bool>(20);
            var client = MClient.Get(GetCtx(), AD_Client_ID);
            var aspFilter = "";
            if (client.IsUseASP == "Y")
            {
                aspFilter = BuildAspFilter("AD_Form_ID", "ASP_Form", "f", "AD_Form_ID",
                    client.AD_Client_ID, "AD_Form_ID", null);
            }

            var sql = "SELECT AD_Form_ID, IsReadWrite FROM AD_Form_Access WHERE AD_Role_ID=? AND IsActive='Y'"
                      + aspFilter;
            try
            {
                using var statement = DB.PrepareStatement(sql,
                    [Get_ValueAsInt(GetColumnIndex("AD_Role_ID"))], Get_TrxName());
                using var reader = statement.ExecuteReader();
                while (reader.Read())
                {
                    m_formAccess[reader.GetInt32(0)] = "Y".Equals(reader.IsDBNull(1) ? null : reader.GetString(1));
                }
            }
            catch (Exception e)
            {
                Log.Log(LogLevel.Severe, sql, e);
            }

            MergeIncludedAccess("m_formAccess"); // metas-2009_0021_AP1_G94
        }

        var retValue = m_formAccess.ContainsKey(adFormId) ? m_formAccess[adFormId] : (bool?)null;
        // Check included roles - metas-2009_0021_AP1_G94
        if (retValue is null)
        {
            foreach (var includedRole in GetIncludedRoles(false))
            {
                retValue = includedRole.GetFormAccess(adFormId);
                if (retValue is not null)
                {
                    break;
                }
            }
        }

        return retValue;
    }

    /// <summary>The smart-browse access of the role, or <see langword="null"/>.</summary>
    public bool? GetBrowseAccess(int adBrowseId)
    {
        if (m_browseAccess is null)
        {
            m_browseAccess = new Dictionary<int, bool>(20);

            var client = MClient.Get(GetCtx(), AD_Client_ID);
            var aspFilter = "";
            if (client.IsUseASP == "Y")
            {
                aspFilter = BuildAspFilter("AD_Browse_ID", "ASP_Browse", "b", "AD_Browse_ID",
                    client.AD_Client_ID, "AD_Browse_ID", null);
            }

            var sql = "SELECT AD_Browse_ID, IsReadWrite FROM AD_Browse_Access WHERE AD_Role_ID=? AND IsActive='Y'"
                      + aspFilter;
            try
            {
                using var statement = DB.PrepareStatement(sql,
                    [Get_ValueAsInt(GetColumnIndex("AD_Role_ID"))], Get_TrxName());
                using var reader = statement.ExecuteReader();
                while (reader.Read())
                {
                    m_browseAccess[reader.GetInt32(0)] = "Y".Equals(reader.IsDBNull(1) ? null : reader.GetString(1));
                }
            }
            catch (Exception e)
            {
                Log.Log(LogLevel.Severe, sql, e);
            }
        }

        var retValue = m_browseAccess.ContainsKey(adBrowseId) ? m_browseAccess[adBrowseId] : (bool?)null;
        if (retValue is null)
        {
            foreach (var includedRole in GetIncludedRoles(false))
            {
                retValue = includedRole.GetBrowseAccess(adBrowseId);
                if (retValue is not null)
                {
                    break;
                }
            }
        }

        return retValue;
    }

    /// <summary>The workflow access of the role, or <see langword="null"/>.</summary>
    public bool? GetWorkflowAccess(int adWorkflowId)
    {
        if (m_workflowAccess is null)
        {
            m_workflowAccess = new Dictionary<int, bool>(20);
            var client = MClient.Get(GetCtx(), AD_Client_ID);
            var aspFilter = "";
            if (client.IsUseASP == "Y")
            {
                aspFilter = BuildAspFilter("AD_Workflow_ID", "ASP_Workflow", "w", "AD_Workflow_ID",
                    client.AD_Client_ID, "AD_Workflow_ID", null);
            }

            var sql = "SELECT AD_Workflow_ID, IsReadWrite FROM AD_Workflow_Access WHERE AD_Role_ID=? AND IsActive='Y'"
                      + aspFilter;
            try
            {
                using var statement = DB.PrepareStatement(sql,
                    [Get_ValueAsInt(GetColumnIndex("AD_Role_ID"))], Get_TrxName());
                using var reader = statement.ExecuteReader();
                while (reader.Read())
                {
                    m_workflowAccess[reader.GetInt32(0)] = "Y".Equals(reader.IsDBNull(1) ? null : reader.GetString(1));
                }
            }
            catch (Exception e)
            {
                Log.Log(LogLevel.Severe, sql, e);
            }

            MergeIncludedAccess("m_workflowAccess"); // metas-2009_0021_AP1_G94
        }

        return m_workflowAccess.ContainsKey(adWorkflowId) ? m_workflowAccess[adWorkflowId] : null;
    }

    /// <summary>The dashboard access of the role.</summary>
    public bool GetDashboardAccess(int paDashboardContentId)
    {
        if (m_dashboardAccess is null)
        {
            m_dashboardAccess = new Dictionary<int, bool>(50);
            var dashboardAccessList = new Query(GetCtx(), X_AD_Dashboard_Access.Table_Name, "AD_Role_ID=? ", null)
                .SetOnlyActiveRecords(true)
                .SetParameters(Get_ValueAsInt(GetColumnIndex("AD_Role_ID")))
                .List<X_AD_Dashboard_Access>();

            foreach (var dashboardAccess in dashboardAccessList)
            {
                m_dashboardAccess[dashboardAccess.PA_DashboardContent_ID] = dashboardAccess.IsActive == "Y";
            }

            MergeIncludedAccess("m_dashboardAccess"); // metas-2009_0021_AP1_G94
        }

        return m_dashboardAccess.ContainsKey(paDashboardContentId) && m_dashboardAccess[paDashboardContentId];
    }

    /// <summary>
    /// Builds the ASP filter used by the access loaders (Java repeats this block per access type).
    /// </summary>
    private static string BuildAspFilter(string idColumn, string aspTable, string alias, string aspIdColumn,
        int adClientId, string childColumn, string? grandChildColumn)
    {
        var grandChildIsNull = grandChildColumn is null ? "" : " AND ce." + grandChildColumn + " IS NULL ";
        return "   AND ((   " + idColumn + " IN ( "
               + "              SELECT w." + aspIdColumn + " "
               + "                FROM " + aspTable + " w, ASP_Level l, ASP_ClientLevel cl "
               + "               WHERE w.ASP_Level_ID = l.ASP_Level_ID "
               + "                 AND cl.AD_Client_ID = " + adClientId
               + "                 AND cl.ASP_Level_ID = l.ASP_Level_ID "
               + "                 AND w.IsActive = 'Y' "
               + "                 AND l.IsActive = 'Y' "
               + "                 AND cl.IsActive = 'Y' "
               + "                 AND w.ASP_Status = 'S') "
               + "        OR " + idColumn + " IN ( "
               + "              SELECT " + idColumn + " "
               + "                FROM ASP_ClientException ce "
               + "               WHERE ce.AD_Client_ID = " + adClientId
               + "                 AND ce.IsActive = 'Y' "
               + "                 AND ce." + idColumn + " IS NOT NULL "
               + grandChildIsNull
               + "                 AND ce.ASP_Status = 'S') "
               + "       ) "
               + "   AND " + idColumn + " NOT IN ( "
               + "          SELECT " + idColumn + " "
               + "            FROM ASP_ClientException ce "
               + "           WHERE ce.AD_Client_ID = " + adClientId
               + "             AND ce.IsActive = 'Y' "
               + "             AND ce." + idColumn + " IS NOT NULL "
               + grandChildIsNull
               + "             AND ce.ASP_Status = 'H')"
               + " OR EXISTS(SELECT 1 FROM ASP_Level l "
               + "					INNER JOIN ASP_ClientLevel cl ON(cl.ASP_Level_ID = l.ASP_Level_ID) "
               + "				WHERE cl.AD_Client_ID = " + adClientId
               + "				AND l.IsActive = 'Y' "
               + "				AND cl.IsActive = 'Y' "
               + "				AND l.Type = 'C') "
               + ")";
    }

    /// <summary>Adds the role's client/org/table/record access to a SQL statement.</summary>
    public string AddAccessSQL(string sql, string tableNameIn, bool fullyQualified, bool rw)
    {
        var retSql = new System.Text.StringBuilder();

        // Cut off the last ORDER BY clause.
        var orderBy = "";
        var posOrder = sql.LastIndexOf(" ORDER BY ", StringComparison.Ordinal);
        if (posOrder != -1)
        {
            orderBy = sql[posOrder..];
            retSql.Append(sql[..posOrder]);
        }
        else
        {
            retSql.Append(sql);
        }

        // Parse SQL.
        var asp = new AccessSqlParser(retSql.ToString());
        var ti = asp.GetTableInfo(asp.GetMainSqlIndex());

        // Do we have to add WHERE or AND?
        if (!asp.GetMainSql().Contains(" WHERE ", StringComparison.Ordinal))
        {
            retSql.Append(" WHERE ");
        }
        else
        {
            retSql.Append(" AND ");
        }

        // Use first table.
        var tableName = "";
        if (ti.Length > 0)
        {
            tableName = ti[0].GetSynonym();
            if (tableName.Length == 0)
            {
                tableName = ti[0].GetTableName();
            }
        }

        if (tableNameIn is not null && !tableName.Equals(tableNameIn, StringComparison.Ordinal))
        {
            var msg = "TableName not correctly parsed - TableNameIn=" + tableNameIn + " - " + asp;
            if (ti.Length > 0)
            {
                msg += " - #1 " + ti[0];
            }

            msg += "\n = " + sql;
            Log.Log(LogLevel.Severe, msg);
            tableName = tableNameIn;
        }

        if (tableName != X_AD_PInstance_Log.Table_Name) // globalqss, bug 1662433
        {
            // Client access.
            if (fullyQualified)
            {
                retSql.Append(tableName).Append('.');
            }

            retSql.Append(GetClientWhere(rw));

            // Org access.
            if (IsAccessAllOrgs != "Y")
            {
                retSql.Append(" AND ");
                if (fullyQualified)
                {
                    retSql.Append(tableName).Append('.');
                }

                retSql.Append(GetOrgWhere(rw));
            }
        }
        else
        {
            retSql.Append("1=1");
        }

        // ** Data access **
        foreach (var info in ti)
        {
            var currentTableName = info.GetTableName();

            // [ 1644310 ] Rev. 1292 hangs on start
            if (currentTableName.ToUpperInvariant().EndsWith("_TRL", StringComparison.Ordinal))
            {
                continue;
            }

            if (IsView(currentTableName))
            {
                continue;
            }

            var adTableId = GetAD_Table_ID(currentTableName);
            // Data table access.
            if (adTableId != 0 && !IsTableAccess(adTableId, !rw))
            {
                retSql.Append(" AND 1=3"); // prevent access at all
                Log.Fine("No access to AD_Table_ID=" + adTableId + " - " + currentTableName + " - " + retSql);
                break; // no need to check further
            }

            // Data record access.
            var keyColumnName = "";
            if (fullyQualified)
            {
                keyColumnName = info.GetSynonym(); // table synonym
                if (keyColumnName.Length == 0)
                {
                    keyColumnName = currentTableName;
                }

                keyColumnName += ".";
            }

            if (GetIdColumnName(currentTableName) is null)
            {
                continue;
            }

            keyColumnName += GetIdColumnName(currentTableName);
            var recordWhere = GetRecordWhere(adTableId, keyColumnName, rw);
            if (recordWhere.Length > 0)
            {
                retSql.Append(" AND ").Append(recordWhere);
                Log.Finest("Record access - " + recordWhere);
            }
        }

        // Dependent records (only for the main SQL).
        var mainSql = asp.GetMainSql();
        LoadRecordAccess(false);
        var adTable = 0;
        string? whereColumnName = null;
        var includes = new List<int>();
        var excludes = new List<int>();
        var foreignAccess = new Dictionary<string, List<int>>();
        foreach (var dependent in m_recordDependentAccess!)
        {
            var columnName = dependent.GetKeyColumnName(asp.GetTableInfo(asp.GetMainSqlIndex()));
            if (columnName is null)
            {
                continue; // no key column
            }

            if (mainSql.ToUpperInvariant().StartsWith("SELECT COUNT(*) FROM ", StringComparison.Ordinal))
            {
                // globalqss - Carlos Ruiz - [ 1965744 ] Dependent entities access problem.
                var table = MTable.Get(GetCtx(), tableName);
                if (table is null)
                {
                    continue;
                }

                var column = table.GetColumn(columnName);
                if (column is null || column.IsVirtualColumn() || column.Get_ValueAsString("IsActive") != "Y")
                {
                    continue;
                }
            }
            else
            {
                if (!recordAccessTableDefinition!.IsMatchedForTable(
                        MTable.GetTableName(GetCtx(), dependent.AD_Table_ID), tableName))
                {
                    // Find whole word for SQL instead of approximation.
                    var posColumn = GetIndexOfColumn(mainSql, columnName);
                    if (posColumn == -1)
                    {
                        continue;
                    }

                    // We found the column name - make sure it is a column name.
                    var charCheck = mainSql[posColumn - 1]; // before
                    if (charCheck is not (',' or '.' or ' ' or '('))
                    {
                        continue;
                    }

                    charCheck = mainSql[posColumn + columnName.Length]; // after
                    if (charCheck is not (',' or ' ' or ')'))
                    {
                        continue;
                    }
                }
                else
                {
                    var key = dependent.AD_Table_ID + (dependent.IsExclude == "Y" ? EXCLUDE : INCLUDE);
                    if (!foreignAccess.TryGetValue(key, out var currentRecords))
                    {
                        currentRecords = [];
                    }

                    currentRecords.Add(dependent.Get_ValueAsInt(dependent.GetColumnIndex("Record_ID")));
                    foreignAccess[key] = currentRecords;
                }
            }

            // All based on the reference of the column.
            if (foreignAccess.Count == 0)
            {
                if (adTable != 0 && adTable != dependent.AD_Table_ID)
                {
                    retSql.Append(GetDependentAccess(whereColumnName, includes, excludes));
                    // Yamel Senih - initialize values when the table is changed.
                    includes = [];
                    excludes = [];
                }

                adTable = dependent.AD_Table_ID;
                // *** we found the column in the main query.
                if (dependent.IsExclude == "Y")
                {
                    excludes.Add(dependent.Get_ValueAsInt(dependent.GetColumnIndex("Record_ID")));
                    Log.Fine("Exclude " + columnName + " - " + dependent);
                }
                else if (!rw || dependent.IsReadOnly != "Y")
                {
                    includes.Add(dependent.Get_ValueAsInt(dependent.GetColumnIndex("Record_ID")));
                    Log.Fine("Include " + columnName + " - " + dependent);
                }

                whereColumnName = GetDependentRecordWhereColumn(mainSql, columnName);
            }
        }

        retSql.Append(GetDependentAccess(whereColumnName, includes, excludes));
        retSql.Append(GetDependentAccessOfForeignTables(tableName, foreignAccess));
        //
        retSql.Append(orderBy);
        Log.Finest(retSql.ToString());
        return retSql.ToString();
    }

    private string GetDependentAccessOfForeignTables(string mainTableName,
        Dictionary<string, List<int>> foreignAccess)
    {
        if (foreignAccess.Count == 0)
        {
            return "";
        }

        var where = new System.Text.StringBuilder();
        foreach (var (tableKey, value) in foreignAccess)
        {
            var tableId = int.Parse(tableKey.Replace(EXCLUDE, "").Replace(INCLUDE, ""));
            var foreignColumnAccess = recordAccessTableDefinition!
                .GetColumnIds(MTable.GetTableName(GetCtx(), tableId), mainTableName);
            if (foreignColumnAccess is { Count: > 0 })
            {
                var include = tableKey.Contains(INCLUDE, StringComparison.Ordinal) ? value : [];
                var exclude = tableKey.Contains(EXCLUDE, StringComparison.Ordinal) ? value : [];
                foreach (var columnId in foreignColumnAccess)
                {
                    where.Append(GetDependentAccessBasedOnForeignTables(mainTableName, columnId, tableId, include,
                        exclude));
                }
            }
        }

        return where.ToString();
    }

    private string GetDependentAccessBasedOnForeignTables(string tableName, int columnId, int referencedTableId,
        List<int> includes, List<int> excludes)
    {
        if (includes.Count == 0 && excludes.Count == 0)
        {
            return "";
        }

        if (includes.Count != 0 && excludes.Count != 0)
        {
            Log.Warning("Mixing Include and Excluse rules - Will not return values");
        }

        var column = MColumn.Get(GetCtx(), columnId);
        MTable? table;
        if (DisplayType.IsLookup(column.GetAD_Reference_ID()) && column.GetAD_Reference_Value_ID() > 0)
        {
            var referenceToTable = MRefTable.GetById(GetCtx(), column.GetAD_Reference_Value_ID());
            table = MTable.Get(GetCtx(), referenceToTable.AD_Table_ID);
        }
        else
        {
            table = MTable.Get(GetCtx(), column.GetColumnName().Replace("_ID", ""));
        }

        // Reference.
        var referencedTable = MTable.Get(GetCtx(), referencedTableId);
        var referencedColumn = referencedTable?.GetColumn(referencedTable.GetTableName() + "_ID");
        if (referencedColumn is null || table is null)
        {
            return "";
        }

        // Get names.
        var referencedColumnName = tableName + "." + column.GetColumnName();
        var sourceColumnName = table.GetTableName() + "." + referencedColumn.GetColumnName();
        var sourceTableName = table.GetTableName();
        var isExclude = excludes.Count > 0;
        // Get the match clause for it.
        var matchClause = GetMatchClause(referencedColumnName, sourceTableName, sourceColumnName,
            isExclude ? excludes : includes);
        //
        var where = new System.Text.StringBuilder(" AND (").Append(referencedColumnName).Append(" IS NULL OR ");
        if (isExclude)
        {
            where.Append(" NOT ");
        }

        where.Append(matchClause);
        where.Append(')');
        Log.Finest(where.ToString());
        return where.ToString();
    }

    private static string GetMatchClause(string referencedColumnName, string sourceTableName, string sourceColumnName,
        List<int> ids)
    {
        var uniqAlias = Guid.NewGuid().ToString("N").Where(char.IsLetter).Aggregate("", (a, b) => a + b);
        uniqAlias = uniqAlias.Length >= 4 ? uniqAlias[..4].ToLowerInvariant() : "x";
        var sourceIdColumn = uniqAlias + "." + sourceTableName + "_ID";
        sourceColumnName = sourceColumnName.Replace(sourceTableName + ".", uniqAlias + ".");
        var whereClause = new System.Text.StringBuilder("EXISTS(SELECT 1 FROM " + sourceTableName + " AS " + uniqAlias
                                                       + " WHERE " + sourceIdColumn + " = " + referencedColumnName
                                                       + " AND ");
        if (ids.Count == 1)
        {
            whereClause.Append(sourceColumnName).Append('=').Append(ids[0]);
        }
        else if (ids.Count > 1)
        {
            whereClause.Append(sourceColumnName).Append(" IN (");
            var inClause = new System.Text.StringBuilder();
            foreach (var id in ids)
            {
                if (inClause.Length > 0)
                {
                    inClause.Append(", ");
                }

                inClause.Append(id);
            }

            whereClause.Append(inClause).Append(')');
        }

        //
        whereClause.Append(')');
        return whereClause.ToString();
    }

    private static int GetIndexOfColumn(string sql, string columnName)
    {
        var match = System.Text.RegularExpressions.Regex.Match(sql, "\\b" + columnName + "\\b");
        return match.Success ? match.Index : -1;
    }

    private static string GetDependentAccess(string? whereColumnName, List<int> includes, List<int> excludes)
    {
        if (includes.Count == 0 && excludes.Count == 0)
        {
            return "";
        }

        if (includes.Count != 0 && excludes.Count != 0)
        {
            Log.Warning("Mixing Include and Excluse rules - Will not return values");
        }

        var where = new System.Text.StringBuilder(" AND ");
        if (includes.Count == 1)
        {
            where.Append('(').Append(whereColumnName).Append(" IS NULL OR ");
            where.Append(whereColumnName).Append('=').Append(includes[0]).Append(')');
        }
        else if (includes.Count > 1)
        {
            where.Append('(').Append(whereColumnName).Append(" IS NULL OR "); // @Trifon
            where.Append(whereColumnName).Append(" IN (");
            for (var ii = 0; ii < includes.Count; ii++)
            {
                if (ii > 0)
                {
                    where.Append(',');
                }

                where.Append(includes[ii]);
            }

            where.Append(')').Append(')');
        }
        else if (excludes.Count == 1)
        {
            where.Append('(').Append(whereColumnName).Append(" IS NULL OR ");
            where.Append(whereColumnName).Append("<>").Append(excludes[0]).Append(')');
        }
        else if (excludes.Count > 1)
        {
            // @Trifon - MySQL
            where.Append('(').Append(whereColumnName).Append(" IS NULL OR "); // @Trifon
            where.Append(whereColumnName).Append(" NOT IN (");
            for (var ii = 0; ii < excludes.Count; ii++)
            {
                if (ii > 0)
                {
                    where.Append(',');
                }

                where.Append(excludes[ii]);
            }

            where.Append(')').Append(')'); // @Trifon
        }

        Log.Finest(where.ToString());
        return where.ToString();
    }

    private static string GetDependentRecordWhereColumn(string mainSql, string columnName)
    {
        var retValue = columnName; // if nothing else found
        var index = GetIndexOfColumn(mainSql, columnName);
        if (index == -1)
        {
            return retValue;
        }

        // See whether there is a table synonym.
        var offset = index - 1;
        var c = mainSql[offset];
        if (c == '.')
        {
            var sb = new System.Text.StringBuilder();
            while (c != ' ' && c != ',' && c != '(') // delimiter
            {
                sb.Insert(0, c);
                c = mainSql[--offset];
            }

            sb.Append(columnName);
            return sb.ToString();
        }

        return retValue;
    }

    /// <summary>Whether the role can update a record.</summary>
    public bool CanUpdate(int adClientId, int adOrgId, int adTableId, int recordId, bool createError)
    {
        var userLevel = UserLevel; // format 'SCO'

        if (userLevel.Contains('S', StringComparison.Ordinal)) // System cannot change anything
        {
            return true;
        }

        var retValue = true;
        var whatMissing = "";

        // System == Client=0 & Org=0
        if (adClientId == 0 && adOrgId == 0 && userLevel[0] != 'S')
        {
            retValue = false;
            whatMissing += "S";
        }

        // Client == Client!=0 & Org=0
        else if (adClientId != 0 && adOrgId == 0 && userLevel[1] != 'C')
        {
            if (!(userLevel[2] == 'O' && IsOrgAccess(adOrgId, true))) // client+org with access to *
            {
                retValue = false;
                whatMissing += "C";
            }
        }

        // Organization == Client!=0 & Org!=0
        else if (adClientId != 0 && adOrgId != 0 && userLevel[2] != 'O')
        {
            retValue = false;
            whatMissing += "O";
        }

        // Client access - teo_sarca, BF [ 1982398 ]
        if (retValue)
        {
            retValue = IsClientAccess(adClientId, true); // r/w access
        }

        // Org access - teo_sarca, patch [ 1628050 ]
        if (retValue)
        {
            retValue = IsOrgAccess(adOrgId, true); // r/w access
            whatMissing = "W";
        }

        // Data access.
        if (retValue && adTableId != 0)
        {
            retValue = IsTableAccess(adTableId, false);
        }

        if (retValue && recordId != 0)
        {
            retValue = IsRecordAccess(adTableId, recordId, false);
        }

        if (!retValue && createError)
        {
            Log.SaveWarning("AccessTableNoUpdate",
                "AD_Client_ID=" + adClientId + ", AD_Org_ID=" + adOrgId + ", UserLevel=" + userLevel
                + " => missing=" + whatMissing);
            Log.Warning(ToString());
        }

        return retValue;
    }

    /// <summary>Whether the role can view records of a table level.</summary>
    public bool CanView(IDictionary<string, object?> ctx, string? tableLevel)
    {
        var userLevel = UserLevel; // format 'SCO'
        var retValue = true;

        // 7 - All
        if (ACCESSLEVEL_All == tableLevel)
        {
            retValue = true;
        }
        // 4 - System data requires S
        else if (ACCESSLEVEL_SystemOnly == tableLevel && userLevel[0] != 'S')
        {
            retValue = false;
        }
        // 2 - Client data requires C
        else if (ACCESSLEVEL_ClientOnly == tableLevel && userLevel[1] != 'C')
        {
            retValue = false;
        }
        // 1 - Organization data requires O
        else if (ACCESSLEVEL_Organization == tableLevel && userLevel[2] != 'O')
        {
            retValue = false;
        }
        // 3 - Client shared requires C or O
        else if (ACCESSLEVEL_ClientPlusOrganization == tableLevel && !(userLevel[1] == 'C' || userLevel[2] == 'O'))
        {
            retValue = false;
        }
        // 6 - System/client requires S or C
        else if (ACCESSLEVEL_SystemPlusClient == tableLevel && !(userLevel[0] == 'S' || userLevel[1] == 'C'))
        {
            retValue = false;
        }

        if (retValue)
        {
            return retValue;
        }

        // Notification.
        Log.SaveWarning("AccessTableNoView",
            "Required=" + tableLevel + "(" + GetTableLevelString(Env.GetAD_Language(ctx), tableLevel) + ") != UserLevel="
            + userLevel);
        Log.Info(ToString());
        return retValue;
    }

    private static string GetTableLevelString(string? adLanguage, string? tableLevel)
    {
        var level = tableLevel + "??";
        if (tableLevel == "1") level = "AccessOrg";
        else if (tableLevel == "2") level = "AccessClient";
        else if (tableLevel == "3") level = "AccessClientOrg";
        else if (tableLevel == "4") level = "AccessSystem";
        else if (tableLevel == "6") level = "AccessSystemClient";
        else if (tableLevel == "7") level = "AccessShared";
        return Msg.GetMsg(adLanguage, level);
    }

    private int GetAD_Table_ID(string tableName)
    {
        LoadTableInfo(false);
        return m_tableName is not null && m_tableName.TryGetValue(tableName, out var tableId) ? tableId : 0;
    }

    private string GetRecordWhere(int adTableId, string keyColumnName, bool rw)
    {
        LoadRecordAccess(false);
        var sbInclude = new System.Text.StringBuilder();
        var sbExclude = new System.Text.StringBuilder();
        // Role access.
        foreach (var access in m_recordAccess!)
        {
            if (access.AD_Table_ID != adTableId)
            {
                continue;
            }

            if (access.IsExclude == "Y")
            {
                if (sbExclude.Length == 0)
                {
                    sbExclude.Append(keyColumnName).Append(" NOT IN (");
                }
                else
                {
                    sbExclude.Append(',');
                }

                sbExclude.Append(access.Record_ID);
            }
            else if (!rw || access.IsReadOnly != "Y") // include
            {
                if (sbInclude.Length == 0)
                {
                    sbInclude.Append(keyColumnName).Append(" IN (");
                }
                else
                {
                    sbInclude.Append(',');
                }

                sbInclude.Append(access.Record_ID);
            }
        }

        var sb = new System.Text.StringBuilder();
        if (sbExclude.Length > 0)
        {
            sb.Append(sbExclude).Append(')');
        }

        if (sbInclude.Length > 0)
        {
            if (sb.Length > 0)
            {
                sb.Append(" AND ");
            }

            sb.Append(sbInclude).Append(')');
        }

        // Do not ignore privacy access.
        if (IsPersonalAccess != "Y")
        {
            var lockedIds = MPrivateAccess.GetLockedRecordWhere(adTableId, m_AD_User_ID);
            if (lockedIds is not null)
            {
                if (sb.Length > 0)
                {
                    sb.Append(" AND ");
                }

                // @Trifon - MySQL
                sb.Append('(').Append(keyColumnName).Append(" IS NULL OR ");
                sb.Append(keyColumnName).Append(lockedIds);
                sb.Append(')');
            }
        }

        return sb.ToString();
    }

    /// <summary>Whether preferences are shown for the role.</summary>
    public bool IsShowPreference() => PREFERENCETYPE_None != PreferenceType;

    /// <summary>An organization access entry.</summary>
    public class OrgAccess
    {
        /// <summary>The client id.</summary>
        public int AD_Client_ID;

        /// <summary>The organization id.</summary>
        public int AD_Org_ID;

        /// <summary>Whether the access is read-only.</summary>
        public bool readOnly = true;

        /// <summary>Creates an organization access entry.</summary>
        public OrgAccess(int adClientId, int adOrgId, bool readonlyAccess)
        {
            AD_Client_ID = adClientId;
            AD_Org_ID = adOrgId;
            readOnly = readonlyAccess;
        }

        /// <inheritdoc />
        public override bool Equals(object? obj)
        {
            if (obj is OrgAccess comp)
            {
                return comp.AD_Client_ID == AD_Client_ID && comp.AD_Org_ID == AD_Org_ID;
            }

            return false;
        }

        /// <inheritdoc />
        public override int GetHashCode() => (AD_Client_ID * 7) + AD_Org_ID;

        /// <inheritdoc />
        public override string ToString()
        {
            var clientName = "System";
            if (AD_Client_ID != 0)
            {
                clientName = MClient.Get(Env.GetCtx(), AD_Client_ID).Name ?? "";
            }

            var orgName = "*";
            if (AD_Org_ID != 0)
            {
                orgName = MOrg.Get(Env.GetCtx(), AD_Org_ID).Name ?? "";
            }

            var sb = new System.Text.StringBuilder();
            sb.Append(Msg.Translate(Env.GetCtx(), "AD_Client_ID")).Append('=')
                .Append(clientName).Append(" - ")
                .Append(Msg.Translate(Env.GetCtx(), "AD_Org_ID")).Append('=')
                .Append(orgName);
            if (readOnly)
            {
                sb.Append(" r/o");
            }

            return sb.ToString();
        }
    }

    /// <summary>Filters document-action options by the access records.</summary>
    public int CheckActionAccess(int clientId, int docTypeId, string?[] options, int maxIndex)
    {
        if (maxIndex <= 0)
        {
            return maxIndex;
        }

        var validOptions = new List<string>();
        var parameters = new List<object?> { clientId, docTypeId };
        //
        var sqlValues = new System.Text.StringBuilder();
        for (var i = 0; i < maxIndex; i++)
        {
            if (sqlValues.Length > 0)
            {
                sqlValues.Append(',');
            }

            sqlValues.Append('?');
            parameters.Add(options[i]);
        }

        var sql = "SELECT DISTINCT rl.Value FROM AD_Document_Action_Access a"
                  + " INNER JOIN AD_Ref_List rl ON (rl.AD_Reference_ID=135 and rl.AD_Ref_List_ID=a.AD_Ref_List_ID)"
                  + " WHERE a.IsActive='Y' AND a.AD_Client_ID=? AND a.C_DocType_ID=?"
                  + " AND rl.Value IN (" + sqlValues + ")"
                  + " AND " + GetIncludedRolesWhereClause("a.AD_Role_ID", parameters);
        try
        {
            using var statement = DB.PrepareStatement(sql, parameters, null);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                validOptions.Add(reader.GetString(0));
            }

            for (var i = 0; i < validOptions.Count && i < options.Length; i++)
            {
                options[i] = validOptions[i];
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, sql, e);
        }

        return validOptions.Count;
    }

    private void IncludeRole(MRole role, int seqNo)
    {
        if (Get_ValueAsInt(GetColumnIndex("AD_Role_ID"))
            == role.Get_ValueAsInt(role.GetColumnIndex("AD_Role_ID")))
        {
            return;
        }

        m_includedRoles ??= [];
        foreach (var r in m_includedRoles)
        {
            if (r.Get_ValueAsInt(r.GetColumnIndex("AD_Role_ID"))
                == role.Get_ValueAsInt(role.GetColumnIndex("AD_Role_ID")))
            {
                return;
            }
        }

        Console.WriteLine("Include " + role);
        m_includedRoles.Add(role);
        role.SetParentRole(this);
        role.m_includedSeqNo = seqNo;
    }

    /// <summary>The included roles (optionally recursive).</summary>
    public List<MRole> GetIncludedRoles(bool recursive)
    {
        if (!recursive)
        {
            return m_includedRoles ?? [];
        }

        var list = new List<MRole>();
        if (m_includedRoles is not null)
        {
            foreach (var role in m_includedRoles)
            {
                list.Add(role);
                list.AddRange(role.GetIncludedRoles(true));
            }
        }

        return list;
    }

    private void LoadIncludedRoles(bool reload)
    {
        LoadChildRoles(reload);
        LoadSubstitutedRoles(reload);
        //
        if (m_parent is null)
        {
            MergeAccesses(reload);
        }
    }

    private void MergeAccesses(bool reload)
    {
        var orgAccess = Array.Empty<OrgAccess>();
        var tableAccess = Array.Empty<MTableAccess>();
        var columnAccess = Array.Empty<MColumnAccess>();
        var recordAccess = Array.Empty<MRecordAccess>();
        var recordDependentAccess = Array.Empty<MRecordAccess>();
        //
        MRole? lastRole = null;
        foreach (var role in GetIncludedRoles(false))
        {
            var @override = false;
            // If roles have the same SeqNo, the second role overrides the permissions of the first.
            if (lastRole is not null && lastRole.m_includedSeqNo >= 0
                                     && role.m_includedSeqNo >= 0
                                     && lastRole.m_includedSeqNo == role.m_includedSeqNo)
            {
                @override = true;
            }

            role.LoadAccess(reload);
            role.MergeAccesses(reload);
            orgAccess = MergeAccess(orgAccess, role.m_orgAccess!, @override);
            tableAccess = MergeAccess(tableAccess, role.m_tableAccess!, @override);
            columnAccess = MergeAccess(columnAccess, role.m_columnAccess!, @override);
            recordAccess = MergeAccess(recordAccess, role.m_recordAccess!, @override);
            recordDependentAccess = MergeAccess(recordDependentAccess, role.m_recordDependentAccess!, @override);
            //
            lastRole = role;
        }

        // Merge permissions inside this role.
        m_orgAccess = MergeAccess(m_orgAccess, orgAccess, false);
        m_tableAccess = MergeAccess(m_tableAccess, tableAccess, false);
        m_columnAccess = MergeAccess(m_columnAccess, columnAccess, false);
        m_recordAccess = MergeAccess(m_recordAccess, recordAccess, false);
        m_recordDependentAccess = MergeAccess(m_recordDependentAccess, recordDependentAccess, false);
    }

    private void LoadChildRoles(bool reload)
    {
        m_includedRoles = null; // reset included roles
        var adUserId = GetAD_User_ID();
        if (adUserId < 0)
        {
            return;
        }

        var whereClause = X_AD_Role_Included.COLUMNNAME_AD_Role_ID + "=?";
        var list = new Query(GetCtx(), X_AD_Role_Included.Table_Name, whereClause, Get_TrxName())
            .SetParameters(Get_ValueAsInt(GetColumnIndex("AD_Role_ID")))
            .SetOnlyActiveRecords(true)
            .SetOrderBy(X_AD_Role_Included.COLUMNNAME_SeqNo + "," + X_AD_Role_Included.COLUMNNAME_Included_Role_ID)
            .List<X_AD_Role_Included>();
        foreach (var includedRole in list)
        {
            var role = Get(GetCtx(), includedRole.Included_Role_ID);
            IncludeRole(role, includedRole.SeqNo);
        }
    }

    private void LoadSubstitutedRoles(bool reload)
    {
        if (m_parent is not null)
        {
            // Load only when this is the logged role (no parent roles).
            return;
        }

        var adUserId = GetAD_User_ID();
        if (adUserId < 0)
        {
            return;
        }

        var whereClause = "EXISTS ("
                          + " SELECT 1 FROM AD_User_Roles ur"
                          + " INNER JOIN AD_User_Substitute us ON (us.AD_User_ID=ur.AD_User_ID)"
                          + " WHERE ur.AD_Role_ID=AD_Role.AD_Role_ID AND ur.IsActive='Y' AND us.IsActive='Y'"
                          + " AND (us.ValidFrom IS NULL OR us.ValidFrom <= getdate())"
                          + " AND (us.ValidTo IS NULL OR us.ValidTo >= getdate())"
                          + " AND us.Substitute_ID=?)";
        var list = new Query(GetCtx(), Table_Name, whereClause, Get_TrxName())
            .SetParameters(adUserId)
            .SetClient_ID()
            .SetOrderBy(COLUMNNAME_AD_Role_ID)
            .List<MRole>();
        foreach (var role in list)
        {
            IncludeRole(role, -1);
        }
    }

    private void SetParentRole(MRole parent)
    {
        SetAD_User_ID(parent.GetAD_User_ID());
        m_parent = parent;
    }

    private static T[] MergeAccess<T>(T[]? array1, T[] array2, bool @override)
    {
        var list = new List<T>();
        var first = array1 ?? [];
        list.AddRange(first);
        foreach (var o2 in array2)
        {
            var found = false;
            foreach (var o1 in first)
            {
                switch (o1)
                {
                    case OrgAccess oa1 when o2 is OrgAccess oa2:
                        found = oa1.Equals(oa2);
                        if (found && @override && !oa2.readOnly)
                        {
                            oa1.readOnly = false;
                        }

                        break;
                    case MTableAccess ta1 when o2 is MTableAccess ta2:
                        found = ta1.AD_Table_ID == ta2.AD_Table_ID;
                        if (found && @override)
                        {
                            // Stronger permissions first.
                            if (ta2.IsCanReport == "Y")
                            {
                                ta1.IsCanExport = "Y";
                            }

                            if (ta2.IsCanReport == "Y")
                            {
                                ta1.IsCanReport = "Y";
                            }

                            if (ta2.IsReadOnly != "Y")
                            {
                                ta1.IsCanExport = "N";
                            }

                            if (ta2.IsExclude != "Y")
                            {
                                ta1.IsExclude = "N";
                            }
                        }

                        break;
                    case MColumnAccess ca1 when o2 is MColumnAccess ca2:
                        found = ca1.AD_Column_ID == ca2.AD_Column_ID;
                        if (found && @override)
                        {
                            // Stronger permissions first.
                            if (ca2.IsReadOnly != "Y")
                            {
                                ca1.IsReadOnly = "N";
                            }

                            if (ca2.IsExclude != "Y")
                            {
                                ca1.IsExclude = "N";
                            }
                        }

                        break;
                    case MRecordAccess ra1 when o2 is MRecordAccess ra2:
                        found = ra1.AD_Table_ID == ra2.AD_Table_ID && ra1.Record_ID == ra2.Record_ID;
                        if (found && @override)
                        {
                            // Stronger permissions first.
                            if (ra2.IsReadOnly != "Y")
                            {
                                ra1.IsReadOnly = "N";
                            }

                            if (ra2.IsDependentEntities != "Y")
                            {
                                ra1.IsDependentEntities = "N";
                            }

                            if (ra2.IsExclude != "Y")
                            {
                                ra1.IsExclude = "N";
                            }
                        }

                        break;
                    default:
                        throw new AdempiereException("Not supported objects - " + o1 + ", " + o2);
                }

                if (found)
                {
                    break;
                }
            }

            if (!found)
            {
                list.Add(o2);
            }
        }

        return [.. list];
    }

    private static Dictionary<int, bool> MergeAccess(Dictionary<int, bool>? map1, Dictionary<int, bool> map2,
        bool @override)
    {
        var map = new Dictionary<int, bool>();
        if (map1 is not null)
        {
            foreach (var (key, value) in map1)
            {
                map[key] = value;
            }
        }

        foreach (var (key, b2) in map2)
        {
            if (!map.TryGetValue(key, out var b1))
            {
                map[key] = b2;
            }
            else if (@override && b2 && !b1)
            {
                map[key] = b2;
            }
        }

        return map;
    }

    private void MergeIncludedAccess(string varname)
    {
        var includedAccess = new Dictionary<int, bool>();
        MRole? lastRole = null;
        foreach (var role in GetIncludedRoles(false))
        {
            var @override = false;
            // If roles have the same SeqNo, the second role overrides the permissions of the first.
            if (lastRole is not null && lastRole.m_includedSeqNo >= 0
                                     && role.m_includedSeqNo >= 0
                                     && lastRole.m_includedSeqNo == role.m_includedSeqNo)
            {
                @override = true;
            }

            includedAccess = MergeAccess(includedAccess, role.GetAccessMap(varname), @override);
            lastRole = role;
        }

        SetAccessMap(varname, MergeAccess(GetAccessMap(varname), includedAccess, false));
    }

    private Dictionary<int, bool> GetAccessMap(string varname)
    {
        switch (varname)
        {
            case "m_windowAccess":
                GetWindowAccess(-1);
                return m_windowAccess!;
            case "m_processAccess":
                GetProcessAccess(-1);
                return m_processAccess!;
            case "m_taskAccess":
                GetTaskAccess(-1);
                return m_taskAccess!;
            case "m_workflowAccess":
                GetWorkflowAccess(-1);
                return m_workflowAccess!;
            case "m_formAccess":
                GetFormAccess(-1);
                return m_formAccess!;
            case "m_dashboardAccess":
                GetDashboardAccess(-1);
                return m_dashboardAccess!;
            default:
                throw new ArgumentException("varname not supported - " + varname);
        }
    }

    private void SetAccessMap(string varname, Dictionary<int, bool> map)
    {
        switch (varname)
        {
            case "m_windowAccess":
                m_windowAccess = map;
                break;
            case "m_processAccess":
                m_processAccess = map;
                break;
            case "m_taskAccess":
                m_taskAccess = map;
                break;
            case "m_workflowAccess":
                m_workflowAccess = map;
                break;
            case "m_formAccess":
                m_formAccess = map;
                break;
            case "m_dashboardAccess":
                m_dashboardAccess = map;
                break;
            default:
                throw new ArgumentException("varname not supported - " + varname);
        }
    }

    /// <summary>The where clause listing this role and its included roles.</summary>
    public string GetIncludedRolesWhereClause(string roleColumnSql, List<object?>? parameters)
    {
        var whereClause = new System.Text.StringBuilder();
        if (parameters is not null)
        {
            whereClause.Append('?');
            parameters.Add(Get_ValueAsInt(GetColumnIndex("AD_Role_ID")));
        }
        else
        {
            whereClause.Append(Get_ValueAsInt(GetColumnIndex("AD_Role_ID")));
        }

        foreach (var role in GetIncludedRoles(true))
        {
            if (parameters is not null)
            {
                whereClause.Append(",?");
                parameters.Add(role.Get_ValueAsInt(role.GetColumnIndex("AD_Role_ID")));
            }
            else
            {
                whereClause.Append(',').Append(role.Get_ValueAsInt(role.GetColumnIndex("AD_Role_ID")));
            }
        }

        whereClause.Insert(0, roleColumnSql + " IN (").Append(')');
        return whereClause.ToString();
    }
}
