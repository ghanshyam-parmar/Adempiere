using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Util;

namespace Compiere.Model.Core;

/// <summary>
/// Role with row/column/table/organization access control.
/// Port of <c>org.compiere.model.MRole</c>.
/// </summary>
/// <remarks>
/// The class is written as two partial files so the port could be staged; together they are the complete Java class.
/// Substitutions:
/// <list type="bullet">
/// <item><c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of string/object, as everywhere in this port.</item>
/// <item><c>Env.setContext(...)</c> has no port equivalent, so the <c>#User_Org</c> context value is written into the
/// context dictionary directly.</item>
/// <item>The <c>USERLEVEL_*</c>/<c>PREFERENCETYPE_*</c> (<c>X_AD_Role</c>) and <c>ACCESSLEVEL_*</c> (<c>X_AD_Table</c>)
/// reference-list constants are not emitted by the generator, so they are declared here with the Java values.</item>
/// <item><c>java.lang.reflect.Array.newInstance</c> in <c>mergeAccess</c> → <c>Enumerable.ToArray</c> on the merged list.</item>
/// </list>
/// </remarks>
public partial class MRole : X_AD_Role
{
    /// <summary>User level: system.</summary>
    public const string USERLEVEL_System = "S";

    /// <summary>User level: client.</summary>
    public const string USERLEVEL_Client = "C";

    /// <summary>User level: client plus organization.</summary>
    public const string USERLEVEL_ClientPlusOrganization = "CO";

    /// <summary>User level: organization.</summary>
    public const string USERLEVEL_Organization = "O";

    /// <summary>Preference type: none.</summary>
    public const string PREFERENCETYPE_None = "N";

    /// <summary>Preference type: organization.</summary>
    public const string PREFERENCETYPE_Organization = "O";

    /// <summary>Table access level: organization.</summary>
    public const string ACCESSLEVEL_Organization = "1";

    /// <summary>Table access level: client.</summary>
    public const string ACCESSLEVEL_ClientOnly = "2";

    /// <summary>Table access level: client plus organization.</summary>
    public const string ACCESSLEVEL_ClientPlusOrganization = "3";

    /// <summary>Table access level: system only.</summary>
    public const string ACCESSLEVEL_SystemOnly = "4";

    /// <summary>Table access level: system plus client.</summary>
    public const string ACCESSLEVEL_SystemPlusClient = "6";

    /// <summary>Table access level: all.</summary>
    public const string ACCESSLEVEL_All = "7";

    /// <summary>Read-write SQL flag.</summary>
    public const bool SQL_RW = true;

    /// <summary>Read-only SQL flag.</summary>
    public const bool SQL_RO = false;

    /// <summary>Fully-qualified SQL flag.</summary>
    public const bool SQL_FULLYQUALIFIED = true;

    /// <summary>Not-qualified SQL flag.</summary>
    public const bool SQL_NOTQUALIFIED = false;

    /// <summary>The super-user id.</summary>
    public const int SUPERUSER_USER_ID = 100;

    /// <summary>The system-user id.</summary>
    public const int SYSTEM_USER_ID = 0;

    private const string INCLUDE = "_Include";
    private const string EXCLUDE = "_Exclude";
    private const string ROLE_KEY = "org.compiere.model.DefaultRole";

    private static readonly CCache<string, MRole?> s_roles = new("AD_Role", 5);
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MRole));
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MRole));

    private int m_AD_User_ID = -1;
    private OrgAccess[]? m_orgAccess;
    private MTableAccess[]? m_tableAccess;
    private MColumnAccess[]? m_columnAccess;
    private MRecordAccess[]? m_recordAccess;
    private MRecordAccess[]? m_recordDependentAccess;
    private DependentRecordAccess? recordAccessTableDefinition;

    private Dictionary<int, string?>? m_tableAccessLevel;
    private Dictionary<string, int>? m_tableName;
    private HashSet<string>? m_viewName;
    private Dictionary<string, string>? m_tableIdName;

    private Dictionary<int, bool>? m_windowAccess;
    private Dictionary<int, bool>? m_processAccess;
    private Dictionary<int, bool>? m_taskAccess;
    private Dictionary<int, bool>? m_workflowAccess;
    private Dictionary<int, bool>? m_formAccess;
    private Dictionary<int, bool>? m_browseAccess;
    private Dictionary<int, bool>? m_dashboardAccess;

    private List<MRole>? m_includedRoles;
    private MRole? m_parent;
    private int m_includedSeqNo = -1;

    /// <summary>Sets the default role in the context.</summary>
    public static void SetDefaultRole(MRole? defaultRole)
    {
        if (defaultRole is null)
        {
            Env.GetCtx().Remove(ROLE_KEY);
            return;
        }

        Env.GetCtx().Remove(ROLE_KEY);
        Env.GetCtx()[ROLE_KEY] = defaultRole;
    }

    private static MRole? GetDefaultRole() => Env.GetCtx().TryGetValue(ROLE_KEY, out var role) ? role as MRole : null;

    /// <summary>The role of a user, optionally reloaded.</summary>
    public static MRole Get(IDictionary<string, object?> ctx, int roleId, int userId, bool reload)
    {
        s_log.Info("AD_Role_ID=" + roleId + ", AD_User_ID=" + userId + ", reload=" + reload);
        var key = roleId + "_" + userId;
        var role = s_roles.Get(key);
        if (role is null || reload)
        {
            role = new Query(ctx, Table_Name, "AD_Role_ID=?", null)
                .SetParameters(roleId)
                .First<MRole>();
            s_roles.Put(key, role);
            if (role is not null)
            {
                role.SetAD_User_ID(userId);
                role.LoadAccess(reload);
                s_log.Info(role.ToString());
            }
        }

        return role!;
    }

    /// <summary>The role of the current user.</summary>
    public static MRole Get(IDictionary<string, object?> ctx, int roleId)
        => Get(ctx, roleId, Env.GetAD_User_ID(ctx), false);

    /// <summary>The roles of the current client.</summary>
    public static MRole[] GetOfClient(IDictionary<string, object?> ctx)
        => [.. new Query(ctx, Table_Name, "AD_Client_ID=?", null)
            .SetParameters(Env.GetAD_Client_ID(ctx))
            .List<MRole>()];

    /// <summary>The roles matching a where clause.</summary>
    public static MRole[] GetOf(IDictionary<string, object?> ctx, string whereClause)
        => [.. new Query(ctx, Table_Name, whereClause, null).List<MRole>()];

    /// <summary>Loads a role by ID.</summary>
    public MRole(IDictionary<string, object?> ctx, int adRoleId, string? trxName = null)
        : base(ctx, adRoleId, trxName)
    {
        // ID=0 == System Administrator.
        if (adRoleId == 0)
        {
            IsCanExport = "Y";
            IsCanReport = "Y";
            IsManual = "N";
            IsPersonalAccess = "N";
            IsPersonalLock = "N";
            IsShowAcct = "N";
            IsAccessAllOrgs = "N";
            UserLevel = USERLEVEL_Organization;
            PreferenceType = PREFERENCETYPE_Organization;
            IsChangeLog = "N";
            OverwritePriceLimit = "N";
            IsUseUserOrgAccess = "N";
            MaxQueryRecords = 0;
            ConfirmQueryRecords = 0;
        }
    }

    /// <summary>Creates a role from the current reader row.</summary>
    public MRole(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>The confirm-query threshold (500 when unset).</summary>
    public int GetConfirmQueryRecords()
    {
        var no = ConfirmQueryRecords;
        return no == 0 ? 500 : no;
    }

    /// <summary>Whether a query needs confirmation.</summary>
    public bool IsQueryRequire(int noRecords)
    {
        if (noRecords < 2)
        {
            return false;
        }

        var max = MaxQueryRecords;
        if (max > 0 && noRecords > max)
        {
            return true;
        }

        var qu = GetConfirmQueryRecords();
        return noRecords > qu;
    }

    /// <summary>Whether a query exceeds the maximum.</summary>
    public bool IsQueryMax(int noRecords)
    {
        var max = MaxQueryRecords;
        return max > 0 && noRecords > max;
    }


    /// <inheritsdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        if (AD_Client_ID == 0)
        {
            UserLevel = USERLEVEL_System;
        }
        else if (UserLevel == USERLEVEL_System)
        {
            Log.SaveWarning("AccessTableNoUpdate", Msg.GetElement(GetCtx(), "UserLevel"));
            return false;
        }

        return true;
    }

    /// <inheritdoc />
    protected override bool AfterSave(bool newRecord, bool success)
    {
        if (newRecord && success)
        {
            // Add role to SuperUser.
            var su = new MUserRoles(GetCtx(), SUPERUSER_USER_ID, Get_ValueAsInt(GetColumnIndex("AD_Role_ID")),
                Get_TrxName());
            su.SaveEx();
            // Add role to the creating user.
            if (CreatedBy != SUPERUSER_USER_ID)
            {
                var ur = new MUserRoles(GetCtx(), CreatedBy, Get_ValueAsInt(GetColumnIndex("AD_Role_ID")),
                    Get_TrxName());
                ur.SaveEx();
            }

            UpdateAccessRecords();
        }
        else if (Is_ValueChanged("UserLevel"))
        {
            UpdateAccessRecords();
        }

        // Default role changed.
        var defaultRole = GetDefaultRole();
        if (defaultRole is not null && defaultRole.GetID() == GetID())
        {
            SetDefaultRole(this);
        }

        return success;
    }

    /// <inheritdoc />
    protected override bool AfterDelete(bool success)
    {
        if (success)
        {
            DeleteAccessRecords();
        }

        return success;
    }

    /// <summary>Creates the access records for all windows/processes/forms/browsers/workflows/dashboards.</summary>
    public string UpdateAccessRecords()
    {
        if (IsManual == "Y")
        {
            return "-";
        }

        var roleClientOrgUser = Get_ValueAsInt(GetColumnIndex("AD_Role_ID")) + ","
                                + AD_Client_ID + "," + AD_Org_ID + ",'Y', CURRENT_TIMESTAMP,"
                                + UpdatedBy + ", CURRENT_TIMESTAMP," + UpdatedBy
                                + ",'Y'"; // IsReadWrite

        const string SqlWindow = "INSERT INTO AD_Window_Access "
                                 + "(AD_Window_ID, AD_Role_ID,"
                                 + " AD_Client_ID,AD_Org_ID,IsActive,Created,CreatedBy,Updated,UpdatedBy,IsReadWrite) "
                                 + "SELECT DISTINCT w.AD_Window_ID, ";
        // roleClientOrgUser + " FROM AD_Window w ... " is appended below with the access-level filter.
        const string SqlProcess = "INSERT INTO AD_Process_Access "
                                  + "(AD_Process_ID, AD_Role_ID,"
                                  + " AD_Client_ID,AD_Org_ID,IsActive,Created,CreatedBy,Updated,UpdatedBy,IsReadWrite) "
                                  + "SELECT DISTINCT p.AD_Process_ID, ";
        const string SqlForm = "INSERT INTO AD_Form_Access "
                               + "(AD_Form_ID, AD_Role_ID,"
                               + " AD_Client_ID,AD_Org_ID,IsActive,Created,CreatedBy,Updated,UpdatedBy,IsReadWrite) "
                               + "SELECT f.AD_Form_ID, ";
        const string SqlBrowse = "INSERT INTO AD_Browse_Access "
                                 + "(AD_Browse_ID, AD_Role_ID,"
                                 + " AD_Client_ID,AD_Org_ID,IsActive,Created,CreatedBy,Updated,UpdatedBy,IsReadWrite) "
                                 + "SELECT b.AD_Browse_ID, ";
        const string SqlWorkflow = "INSERT INTO AD_WorkFlow_Access "
                                   + "(AD_WorkFlow_ID, AD_Role_ID,"
                                   + " AD_Client_ID,AD_Org_ID,IsActive,Created,CreatedBy,Updated,UpdatedBy,IsReadWrite) "
                                   + "SELECT w.AD_WorkFlow_ID, ";
        var sqlDocAction = "INSERT INTO AD_Document_Action_Access "
                           + "(AD_Client_ID,AD_Org_ID,IsActive,Created,CreatedBy,Updated,UpdatedBy,"
                           + "C_DocType_ID , AD_Ref_List_ID, AD_Role_ID) "
                           + "(SELECT "
                           + AD_Client_ID + ",0,'Y', CURRENT_TIMESTAMP,"
                           + UpdatedBy + ", CURRENT_TIMESTAMP," + UpdatedBy
                           + ", doctype.C_DocType_ID, action.AD_Ref_List_ID, rol.AD_Role_ID "
                           + "FROM AD_Client client "
                           + "INNER JOIN C_DocType doctype ON (doctype.AD_Client_ID=client.AD_Client_ID) "
                           + "INNER JOIN AD_Ref_List action ON (action.AD_Reference_ID=135) "
                           + "INNER JOIN AD_Role rol ON (rol.AD_Client_ID=client.AD_Client_ID "
                           + "AND rol.AD_Role_ID=" + Get_ValueAsInt(GetColumnIndex("AD_Role_ID"))
                           + ") )";
        const string SqlDashboard = "INSERT INTO AD_Dashboard_Access "
                                    + "(PA_DashboardContent_ID, AD_Role_ID,"
                                    + " AD_Client_ID,AD_Org_ID,IsActive,Created,CreatedBy,Updated,UpdatedBy) "
                                    + "SELECT b.PA_DashboardContent_ID, ";
        const string SqlAspAccess = "INSERT INTO ASP_Level_Access "
                                    + "(ASP_Level_ID, AD_Role_ID,"
                                    + " AD_Client_ID,AD_Org_ID,IsActive,Created,CreatedBy,Updated,UpdatedBy) "
                                    + "SELECT l.ASP_Level_ID, ";

        string roleAccessLevel;
        string? roleAccessLevelWin = null;
        if (USERLEVEL_System == UserLevel)
        {
            roleAccessLevel = "('4','7','6')";
        }
        else if (USERLEVEL_Client == UserLevel)
        {
            roleAccessLevel = "('7','6','3','2')";
        }
        else if (USERLEVEL_ClientPlusOrganization == UserLevel)
        {
            roleAccessLevel = "('7','6','3','2','1')";
        }
        else // USERLEVEL_Organization
        {
            roleAccessLevel = "('3','1','7')";
            roleAccessLevelWin = roleAccessLevel + " AND w.Name NOT LIKE '%(all)%'";
        }

        roleAccessLevelWin ??= roleAccessLevel;
        //
        var whereDel = " WHERE AD_Role_ID=" + Get_ValueAsInt(GetColumnIndex("AD_Role_ID"));
        //
        _ = DB.ExecuteUpdate("DELETE FROM AD_Window_Access" + whereDel, parameters: null, Get_TrxName());
        var win = DB.ExecuteUpdate(SqlWindow + roleClientOrgUser
                                        + " FROM AD_Window w"
                                        + " INNER JOIN AD_Tab t ON (w.AD_Window_ID=t.AD_Window_ID)"
                                        + " INNER JOIN AD_Table tt ON (t.AD_Table_ID=tt.AD_Table_ID) "
                                        + "WHERE t.SeqNo=(SELECT MIN(SeqNo) FROM AD_Tab xt "
                                        + "WHERE xt.AD_Window_ID=w.AD_Window_ID) "
                                        + "AND tt.AccessLevel IN " + roleAccessLevelWin,
            parameters: null, Get_TrxName());
        _ = DB.ExecuteUpdate("DELETE FROM AD_Process_Access" + whereDel, parameters: null, Get_TrxName());
        var proc = DB.ExecuteUpdate(SqlProcess + roleClientOrgUser
                                         + " FROM AD_Process p "
                                         + "WHERE AccessLevel IN " + roleAccessLevel,
            parameters: null, Get_TrxName());
        _ = DB.ExecuteUpdate("DELETE FROM AD_Form_Access" + whereDel, parameters: null, Get_TrxName());
        var form = DB.ExecuteUpdate(SqlForm + roleClientOrgUser
                                         + " FROM AD_Form f "
                                         + "WHERE AccessLevel IN " + roleAccessLevel,
            parameters: null, Get_TrxName());
        _ = DB.ExecuteUpdate("DELETE FROM AD_Browse_Access" + whereDel, parameters: null, Get_TrxName());
        var browse = DB.ExecuteUpdate(SqlBrowse + roleClientOrgUser
                                           + " FROM AD_Browse b "
                                           + "WHERE AccessLevel IN " + roleAccessLevel,
            parameters: null, Get_TrxName());
        _ = DB.ExecuteUpdate("DELETE FROM AD_WorkFlow_Access" + whereDel, parameters: null, Get_TrxName());
        var wf = DB.ExecuteUpdate(SqlWorkflow + roleClientOrgUser
                                       + " FROM AD_WorkFlow w "
                                       + "WHERE AccessLevel IN " + roleAccessLevel,
            parameters: null, Get_TrxName());
        _ = DB.ExecuteUpdate("DELETE FROM AD_Document_Action_Access" + whereDel, parameters: null, Get_TrxName());
        var docact = DB.ExecuteUpdate(sqlDocAction, parameters: null, Get_TrxName());
        _ = DB.ExecuteUpdate("DELETE FROM AD_Dashboard_Access" + whereDel, parameters: null, Get_TrxName());
        var dashboard = DB.ExecuteUpdate(SqlDashboard + Get_ValueAsInt(GetColumnIndex("AD_Role_ID")) + ","
                                         + AD_Client_ID + "," + AD_Org_ID + ",'Y', CURRENT_TIMESTAMP,"
                                         + UpdatedBy + ", CURRENT_TIMESTAMP," + UpdatedBy + " "
                                         + "FROM PA_DashboardContent b "
                                         + "WHERE AccessLevel IN " + roleAccessLevel,
            parameters: null, Get_TrxName());
        _ = DB.ExecuteUpdate("DELETE FROM ASP_Level_Access" + whereDel, parameters: null, Get_TrxName());
        var aspLevel = DB.ExecuteUpdate(SqlAspAccess + Get_ValueAsInt(GetColumnIndex("AD_Role_ID")) + ","
                                        + AD_Client_ID + "," + AD_Org_ID + ", l.IsActive, CURRENT_TIMESTAMP,"
                                        + UpdatedBy + ", CURRENT_TIMESTAMP," + UpdatedBy + " "
                                        + "FROM ASP_Level l "
                                        + "WHERE l.IsActive = 'Y'",
            parameters: null, Get_TrxName());

        Log.Fine("AD_Window_ID=" + win + ", AD_Process_ID=" + proc
                 + ", AD_Form_ID=" + form + ", AD_Browse_ID=" + browse
                 + ", AD_Workflow_ID=" + wf + ", AD_Document_Action_Access=" + docact
                 + ", PA_DashboardContent_ID=" + dashboard + ", ASP_Level_ID=" + aspLevel);

        LoadAccess(true);
        return "@AD_Window_ID@ #" + win
               + " -  @AD_Process_ID@ #" + proc
               + " -  @AD_Form_ID@ #" + form
               + " -  @AD_Browse_ID@ #" + browse
               + " -  @AD_Workflow_ID@ #" + wf
               + " -  @DocAction@ #" + docact
               + " -  @PA_DashboardContent_ID@ #" + dashboard
               + " -  @ASP_Level_ID@ #" + aspLevel;
    }

    private void DeleteAccessRecords()
    {
        var whereDel = " WHERE AD_Role_ID=" + Get_ValueAsInt(GetColumnIndex("AD_Role_ID"));
        var winDel = DB.ExecuteUpdate("DELETE FROM AD_Window_Access" + whereDel, parameters: null, Get_TrxName());
        var procDel = DB.ExecuteUpdate("DELETE FROM AD_Process_Access" + whereDel, parameters: null, Get_TrxName());
        var formDel = DB.ExecuteUpdate("DELETE FROM AD_Form_Access" + whereDel, parameters: null, Get_TrxName());
        var browseDel = DB.ExecuteUpdate("DELETE FROM AD_Browse_Access" + whereDel, parameters: null, Get_TrxName());
        var wfDel = DB.ExecuteUpdate("DELETE FROM AD_WorkFlow_Access" + whereDel, parameters: null, Get_TrxName());
        var docactDel = DB.ExecuteUpdate("DELETE FROM AD_Document_Action_Access" + whereDel, parameters: null,
            Get_TrxName());
        var dashboardDel = DB.ExecuteUpdate("DELETE FROM AD_Dashboard_Access" + whereDel, parameters: null,
            Get_TrxName());
        var aspLevelDel = DB.ExecuteUpdate("DELETE FROM ASP_Level_Access" + whereDel, parameters: null, Get_TrxName());
        Log.Fine("AD_Window_Access=" + winDel + ", AD_Process_Access=" + procDel
                 + ", AD_Form_Access=" + formDel + ", AD_Browse_Access=" + browseDel
                 + ", AD_Workflow_Access=" + wfDel + ", AD_Document_Action_Access=" + docactDel
                 + ", AD_Dashboard_Access=" + dashboardDel + ", ASP_Level_Access=" + aspLevelDel);
    }

    /// <inheritdoc />
    public override string ToString()
        => "MRole[" + Get_ValueAsInt(GetColumnIndex("AD_Role_ID")) + "," + Name
           + ",UserLevel=" + UserLevel
           + "," + GetClientWhere(false)
           + "," + GetOrgWhere(false)
           + "]";

    /// <summary>The translated role summary.</summary>
    public string ToStringX(IDictionary<string, object?> ctx)
    {
        var sb = new System.Text.StringBuilder();
        sb.Append(Msg.Translate(ctx, "AD_Role_ID")).Append('=').Append(Name)
            .Append(" - ").Append(Msg.Translate(ctx, "IsCanExport")).Append('=').Append(IsCanExport)
            .Append(" - ").Append(Msg.Translate(ctx, "IsCanReport")).Append('=').Append(IsCanReport)
            .Append(Env.NL).Append(Env.NL);
        //
        foreach (var access in m_orgAccess!)
        {
            sb.Append(access.ToString()).Append(Env.NL);
        }

        sb.Append(Env.NL);
        //
        LoadTableAccess(false);
        foreach (var access in m_tableAccess!)
        {
            sb.Append(access.ToStringX(ctx)).Append(Env.NL);
        }

        if (m_tableAccess!.Length > 0)
        {
            sb.Append(Env.NL);
        }

        //
        LoadColumnAccess(false);
        foreach (var access in m_columnAccess!)
        {
            sb.Append(access.ToStringX(ctx)).Append(Env.NL);
        }

        if (m_columnAccess!.Length > 0)
        {
            sb.Append(Env.NL);
        }

        //
        LoadRecordAccess(false);
        foreach (var access in m_recordAccess!)
        {
            sb.Append(access.ToStringX(ctx)).Append(Env.NL);
        }

        return sb.ToString();
    }

    /// <summary>Sets the user the role is loaded for.</summary>
    public void SetAD_User_ID(int adUserId) => m_AD_User_ID = adUserId;

    /// <summary>The user the role is loaded for.</summary>
    public int GetAD_User_ID() => m_AD_User_ID;

    /// <summary>Loads all access data.</summary>
    public void LoadAccess(bool reload)
    {
        LoadOrgAccess(reload);
        LoadTableAccess(reload);
        LoadTableInfo(reload);
        LoadColumnAccess(reload);
        LoadRecordAccess(reload);
        if (reload)
        {
            m_windowAccess = null;
            m_processAccess = null;
            m_taskAccess = null;
            m_workflowAccess = null;
            m_formAccess = null;
            m_browseAccess = null;
            m_dashboardAccess = null;
        }

        LoadIncludedRoles(reload); // metas-2009_0021_AP1_G94
    }

    private void LoadOrgAccess(bool reload)
    {
        if (!(reload || m_orgAccess is null))
        {
            return;
        }

        var list = new List<OrgAccess>();
        if (IsUseUserOrgAccess == "Y")
        {
            LoadOrgAccessUser(list);
        }
        else
        {
            LoadOrgAccessRole(list);
        }

        m_orgAccess = [.. list];
        Log.Fine("#" + m_orgAccess.Length + (reload ? " - reload" : ""));
        if (Ini.IsClient())
        {
            var sb = new System.Text.StringBuilder();
            for (var i = 0; i < m_orgAccess.Length; i++)
            {
                if (i > 0)
                {
                    sb.Append(',');
                }

                sb.Append(m_orgAccess[i].AD_Org_ID);
            }

            Env.GetCtx()["#User_Org"] = sb.ToString();
        }
    }

    private void LoadOrgAccessUser(List<OrgAccess> list)
    {
        var userOrgAccesses = new Query(GetCtx(), MUserOrgAccess.Table_Name, "AD_User_ID=?", null)
            .SetOnlyActiveRecords(true)
            .SetParameters(GetAD_User_ID())
            .List<MUserOrgAccess>();

        foreach (var userOrgAccess in userOrgAccesses)
        {
            LoadOrgAccessAdd(list, new OrgAccess(userOrgAccess.AD_Client_ID, userOrgAccess.AD_Org_ID,
                userOrgAccess.IsReadOnly == "Y"));
        }
    }

    private void LoadOrgAccessRole(List<OrgAccess> list)
    {
        var roleOrgAccesses = new Query(GetCtx(), MRoleOrgAccess.Table_Name, "AD_Role_ID=? ", null)
            .SetOnlyActiveRecords(true)
            .SetParameters(Get_ValueAsInt(GetColumnIndex("AD_Role_ID")))
            .List<MRoleOrgAccess>();

        foreach (var roleOrgAccess in roleOrgAccesses)
        {
            LoadOrgAccessAdd(list, new OrgAccess(roleOrgAccess.AD_Client_ID, roleOrgAccess.AD_Org_ID,
                roleOrgAccess.IsReadOnly == "Y"));
        }
    }

    private void LoadOrgAccessAdd(List<OrgAccess> list, OrgAccess oa)
    {
        if (list.Contains(oa))
        {
            return;
        }

        list.Add(oa);
        // Do we look for trees?
        var treeOrgId = Get_ValueAsInt(GetColumnIndex("AD_Tree_Org_ID"));
        if (treeOrgId == 0)
        {
            return;
        }

        var org = MOrg.Get(GetCtx(), oa.AD_Org_ID);
        if (org.IsSummary != "Y")
        {
            return;
        }

        // Summary org - get dependents.
        var tree = MTree.Get(GetCtx(), treeOrgId, Get_TrxName());
        var sql = "SELECT AD_Client_ID, AD_Org_ID FROM AD_Org "
                  + "WHERE IsActive='Y' AND AD_Org_ID IN (SELECT Node_ID FROM "
                  + tree.GetNodeTableName()
                  + " WHERE AD_Tree_ID=? AND Parent_ID=? AND IsActive='Y')";
        try
        {
            using var statement = DB.PrepareStatement(sql,
                [tree.Get_ValueAsInt(tree.GetColumnIndex("AD_Tree_ID")),
                    org.Get_ValueAsInt(org.GetColumnIndex("AD_Org_ID"))], Get_TrxName());
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                var adClientId = reader.GetInt32(0);
                var adOrgId = reader.GetInt32(1);
                LoadOrgAccessAdd(list, new OrgAccess(adClientId, adOrgId, oa.readOnly));
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, sql, e);
        }
    }

    private void LoadTableAccess(bool reload)
    {
        if (m_tableAccess is not null && !reload)
        {
            return;
        }

        m_tableAccess = [.. new Query(GetCtx(), MTableAccess.Table_Name, "AD_Role_ID=?", null)
            .SetOnlyActiveRecords(true)
            .SetParameters(Get_ValueAsInt(GetColumnIndex("AD_Role_ID")))
            .List<MTableAccess>()];

        Log.Fine("#" + m_tableAccess.Length);
    }

    private void LoadTableInfo(bool reload)
    {
        if (m_tableAccessLevel is not null && m_tableName is not null && !reload)
        {
            return;
        }

        m_tableAccessLevel = new Dictionary<int, string?>(300);
        m_tableName = new Dictionary<string, int>(300);
        m_viewName = new HashSet<string>(300);
        m_tableIdName = new Dictionary<string, string>(300);
        const string Sql = "SELECT AD_Table_ID, AccessLevel, TableName, IsView, "
                           + "(SELECT ColumnName FROM AD_COLUMN WHERE AD_COLUMN.AD_TABLE_ID = AD_TABLE.AD_TABLE_ID AND AD_COLUMN.COLUMNNAME = AD_TABLE.TABLENAME || '_ID') "
                           + "FROM AD_Table WHERE IsActive='Y'";
        try
        {
            using var statement = DB.PrepareStatement(Sql, null, Get_TrxName());
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                var tableId = reader.GetInt32(0);
                m_tableAccessLevel[tableId] = reader.IsDBNull(1) ? null : reader.GetString(1);
                var tableName = reader.IsDBNull(2) ? "" : reader.GetString(2);
                m_tableName[tableName] = tableId;
                var isView = reader.IsDBNull(3) ? null : reader.GetString(3);
                if ("Y".Equals(isView))
                {
                    m_viewName.Add(tableName.ToUpperInvariant());
                }

                var idColumn = reader.IsDBNull(4) ? null : reader.GetString(4);
                if (!string.IsNullOrWhiteSpace(idColumn))
                {
                    m_tableIdName[tableName.ToUpperInvariant()] = idColumn;
                }
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, Sql, e);
        }

        Log.Fine("#" + m_tableAccessLevel.Count);
    }

    private bool IsView(string tableName)
    {
        if (m_viewName is null)
        {
            LoadAccess(true);
        }

        return m_viewName!.Contains(tableName.ToUpperInvariant());
    }

    private string? GetIdColumnName(string tableName)
        => m_tableIdName?.GetValueOrDefault(tableName.ToUpperInvariant());

    private void LoadColumnAccess(bool reload)
    {
        if (m_columnAccess is not null && !reload)
        {
            return;
        }

        m_columnAccess = [.. new Query(GetCtx(), MColumnAccess.Table_Name, "AD_Role_ID=?", null)
            .SetOnlyActiveRecords(true)
            .SetParameters(Get_ValueAsInt(GetColumnIndex("AD_Role_ID")))
            .List<MColumnAccess>()];

        Log.Fine("#" + m_columnAccess.Length);
    }

    private void LoadRecordAccess(bool reload)
    {
        if (!(reload || m_recordAccess is null || m_recordDependentAccess is null))
        {
            return;
        }

        var list = new List<MRecordAccess>();
        var dependent = new List<MRecordAccess>();
        var whereClause = "AD_Role_ID=?";
        if (MColumn.GetColumn_ID("AD_Record_Access", "AD_User_ID") != 0)
        {
            whereClause = "(AD_Role_ID=? OR AD_User_ID = " + m_AD_User_ID + ")";
        }

        // Add standard access.
        foreach (var access in new Query(GetCtx(), I_AD_Record_Access.Table_Name, whereClause, Get_TrxName())
                     .SetParameters(Get_ValueAsInt(GetColumnIndex("AD_Role_ID")))
                     .SetOnlyActiveRecords(true)
                     .SetOrderBy(I_AD_Record_Access.COLUMNNAME_AD_Table_ID)
                     .List<MRecordAccess>())
        {
            list.Add(access);
            if (access.IsDependentEntities == "Y")
            {
                dependent.Add(access);
            }
        }

        m_recordAccess = [.. list];
        m_recordDependentAccess = [.. dependent];
        recordAccessTableDefinition = new DependentRecordAccess(GetCtx());
        Log.Fine("#" + m_recordAccess.Length + " - Dependent #" + m_recordDependentAccess.Length);
    }

    /// <summary>The client access where-clause.</summary>
    public string GetClientWhere(bool rw)
    {
        // All orgs - use client of role.
        if (IsAccessAllOrgs == "Y")
        {
            if (rw || AD_Client_ID == 0)
            {
                return "AD_Client_ID=" + AD_Client_ID;
            }

            return "AD_Client_ID IN (0," + AD_Client_ID + ")";
        }

        // Get client from org list.
        LoadOrgAccess(false);
        var set = new HashSet<string>();
        if (!rw)
        {
            set.Add("0");
        }

        // Positive list.
        foreach (var access in m_orgAccess!)
        {
            set.Add(access.AD_Client_ID.ToString());
        }

        var sb = new System.Text.StringBuilder();
        var oneOnly = true;
        foreach (var s in set)
        {
            if (sb.Length > 0)
            {
                sb.Append(',');
                oneOnly = false;
            }

            sb.Append(s);
        }

        if (oneOnly)
        {
            if (sb.Length > 0)
            {
                return "AD_Client_ID=" + sb;
            }

            Log.Log(LogLevel.Severe, "No Access Org records");
            return "AD_Client_ID=-1"; // no access record
        }

        return "AD_Client_ID IN(" + sb + ")";
    }

    /// <summary>Whether the role has client access.</summary>
    public bool IsClientAccess(int adClientId, bool rw)
    {
        if (adClientId == 0 && !rw) // can always read System
        {
            return true;
        }

        // Check access all orgs.
        if (IsAccessAllOrgs == "Y")
        {
            // User has access to the client when the role is defined on that client.
            return AD_Client_ID == adClientId;
        }

        LoadOrgAccess(false);
        // Positive list.
        foreach (var access in m_orgAccess!)
        {
            if (access.AD_Client_ID == adClientId)
            {
                if (!rw)
                {
                    return true;
                }

                if (!access.readOnly)
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>The organization access where-clause.</summary>
    public string? GetOrgWhere(bool rw)
    {
        if (IsAccessAllOrgs == "Y")
        {
            return null;
        }

        LoadOrgAccess(false);
        var set = new HashSet<string>();
        if (!rw)
        {
            set.Add("0");
        }

        // Positive list.
        foreach (var access in m_orgAccess!)
        {
            if (!rw)
            {
                set.Add(access.AD_Org_ID.ToString());
            }
            else if (!access.readOnly)
            {
                set.Add(access.AD_Org_ID.ToString());
            }
        }

        var sb = new System.Text.StringBuilder();
        var oneOnly = true;
        foreach (var s in set)
        {
            if (sb.Length > 0)
            {
                sb.Append(',');
                oneOnly = false;
            }

            sb.Append(s);
        }

        if (oneOnly)
        {
            if (sb.Length > 0)
            {
                return "AD_Org_ID=" + sb;
            }

            Log.Log(LogLevel.Severe, "No Access Org records");
            return "AD_Org_ID=-1"; // no access record
        }

        return "AD_Org_ID IN(" + sb + ")";
    }

    /// <summary>Whether the role has organization access.</summary>
    public bool IsOrgAccess(int adOrgId, bool rw)
    {
        if (IsAccessAllOrgs == "Y")
        {
            return true;
        }

        if (adOrgId == 0 && !rw) // can always read common org
        {
            return true;
        }

        LoadOrgAccess(false);
        // Positive list.
        foreach (var access in m_orgAccess!)
        {
            if (access.AD_Org_ID == adOrgId)
            {
                if (!rw)
                {
                    return true;
                }

                if (!access.readOnly)
                {
                    return true;
                }

                return false;
            }
        }

        return false;
    }
}
