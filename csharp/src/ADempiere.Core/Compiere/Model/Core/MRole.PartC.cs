#nullable disable warnings
using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model.Core;

/// <summary>
/// Role access checks — part C (report/export/load and table/column/record access).
/// Port of <c>org.compiere.model.MRole</c>.
/// </summary>
public partial class MRole
{
    /// <summary>Whether the role can report on a table.</summary>
    public bool CanReportTable(int adTableId)
    {
        if (IsCanReport != "Y") // role level block
        {
            Log.Warning("Role denied");
            return false;
        }

        if (!IsTableAccess(adTableId, true)) // no read-only access to table
        {
            return false;
        }

        var canReport = true;
        foreach (var access in m_tableAccess!)
        {
            if (!MTableAccess.ACCESSTYPERULE_Reporting.Equals(access.AccessTypeRule))
            {
                continue;
            }

            if (access.IsExclude == "Y") // exclude
            {
                if (access.AD_Table_ID == adTableId)
                {
                    canReport = access.IsCanReport == "Y";
                    Log.Fine("Exclude " + adTableId + " - " + canReport);
                    return canReport;
                }
            }
            else // include
            {
                canReport = false;
                if (access.AD_Table_ID == adTableId)
                {
                    canReport = access.IsCanReport == "Y";
                    Log.Fine("Include " + adTableId + " - " + canReport);
                    return canReport;
                }
            }
        }

        Log.Fine(adTableId + " - " + canReport);
        return canReport;
    }

    /// <summary>Whether the role can export a table.</summary>
    public bool CanExportTable(int adTableId)
    {
        if (IsCanExport != "Y") // role level block
        {
            Log.Warning("Role denied");
            return false;
        }

        if (!IsTableAccess(adTableId, true)) // no read-only access to table
        {
            return false;
        }

        if (!CanReportTable(adTableId)) // cannot export if we cannot report
        {
            return false;
        }

        var canExport = true;
        foreach (var access in m_tableAccess!)
        {
            if (!MTableAccess.ACCESSTYPERULE_Exporting.Equals(access.AccessTypeRule))
            {
                continue;
            }

            if (access.IsExclude == "Y") // exclude
            {
                canExport = access.IsCanExport == "Y";
                Log.Fine("Exclude " + adTableId + " - " + canExport);
                return canExport;
            }

            // Include
            canExport = access.IsCanExport == "Y";
            Log.Fine("Include " + adTableId + " - " + canExport);
            return canExport;
        }

        Log.Fine(adTableId + " - " + canExport);
        return canExport;
    }

    /// <summary>Whether the role can load a table (BR [1019]).</summary>
    public bool CanLoadTable(int adTableId)
    {
        if (IsCanLoad != "Y") // role level block
        {
            Log.Warning("Role denied");
            return false;
        }

        if (!IsTableAccess(adTableId, true)) // no read-only access to table
        {
            return false;
        }

        if (!CanReportTable(adTableId)) // cannot load if we cannot report
        {
            return false;
        }

        var canLoad = true;
        foreach (var access in m_tableAccess!)
        {
            if (!MTableAccess.ACCESSTYPERULE_Exporting.Equals(access.AccessTypeRule))
            {
                continue;
            }

            if (access.IsExclude == "Y") // exclude
            {
                canLoad = access.IsCanExport == "Y";
                Log.Fine("Exclude " + adTableId + " - " + canLoad);
                return canLoad;
            }

            // Include
            canLoad = access.IsCanExport == "Y";
            Log.Fine("Include " + adTableId + " - " + canLoad);
            return canLoad;
        }

        Log.Fine(adTableId + " - " + canLoad);
        return canLoad;
    }

    /// <summary>Whether the role has access to a table.</summary>
    public bool IsTableAccess(int adTableId, bool ro)
    {
        if (!IsTableAccessLevel(adTableId, ro)) // role-based access
        {
            return false;
        }

        LoadTableAccess(false);
        //
        var hasAccess = true; // assuming exclusive rule
        foreach (var access in m_tableAccess!)
        {
            if (access.AD_Table_ID != adTableId)
            {
                continue;
            }

            if (!MTableAccess.ACCESSTYPERULE_Accessing.Equals(access.AccessTypeRule))
            {
                continue;
            }

            if (access.IsExclude == "Y") // exclude
            {
                // If you exclude access to a table and select read-only,
                // you can only read data (otherwise no access).
                hasAccess = ro ? access.IsReadOnly == "Y" : false;
                Log.Fine("Exclude AD_Table_ID=" + adTableId
                         + " (ro=" + ro + ",TableAccessRO=" + access.IsReadOnly + ") = " + hasAccess);
                return hasAccess;
            }

            // Include: if you include access and select read-only,
            // you can only read data (otherwise full access).
            hasAccess = !ro || true;
            if (!ro)
            {
                hasAccess = access.IsReadOnly != "Y";
            }

            Log.Fine("Include AD_Table_ID=" + adTableId
                     + " (ro=" + ro + ",TableAccessRO=" + access.IsReadOnly + ") = " + hasAccess);
            return hasAccess;
        }

        if (!hasAccess)
        {
            Log.Fine("AD_Table_ID=" + adTableId + "(ro=" + ro + ") = " + hasAccess);
        }

        return hasAccess;
    }

    /// <summary>Whether the role's user level allows access to the table's access level.</summary>
    public bool IsTableAccessLevel(int adTableId, bool ro)
    {
        if (ro) // role can always read
        {
            return true;
        }

        LoadTableInfo(false);
        // Access level: 1 = Org, 2 = Client, 4 = System, 3 = Org+Client, 6 = Client+System, 7 = All.
        var roleAccessLevel = m_tableAccessLevel!.GetValueOrDefault(adTableId);
        if (roleAccessLevel is null)
        {
            Log.Fine("NO - No AccessLevel - AD_Table_ID=" + adTableId);
            return false;
        }

        // Access to all user levels.
        if (roleAccessLevel == ACCESSLEVEL_All)
        {
            return true;
        }

        // User level = SCO.
        var userLevel = UserLevel;
        if (userLevel[0] == 'S'
            && (roleAccessLevel == ACCESSLEVEL_SystemOnly || roleAccessLevel == ACCESSLEVEL_SystemPlusClient))
        {
            return true;
        }

        if (userLevel[1] == 'C'
            && (roleAccessLevel == ACCESSLEVEL_ClientOnly || roleAccessLevel == ACCESSLEVEL_SystemPlusClient))
        {
            return true;
        }

        if (userLevel[2] == 'O'
            && (roleAccessLevel == ACCESSLEVEL_Organization || roleAccessLevel == ACCESSLEVEL_ClientPlusOrganization))
        {
            return true;
        }

        Log.Fine("NO - AD_Table_ID=" + adTableId + ", UserLevel=" + userLevel + ", AccessLevel=" + roleAccessLevel);
        return false;
    }

    /// <summary>Whether the role has access to a column.</summary>
    public bool IsColumnAccess(int adTableId, int adColumnId, bool ro)
    {
        if (!IsTableAccess(adTableId, ro)) // no access to table
        {
            return false;
        }

        LoadColumnAccess(false);
        var retValue = true; // assuming exclusive
        foreach (var access in m_columnAccess!)
        {
            if (access.IsExclude == "Y") // exclude
            {
                if (access.AD_Table_ID == adTableId && access.AD_Column_ID == adColumnId)
                {
                    retValue = ro ? access.IsReadOnly == "Y" : false;
                    if (!retValue)
                    {
                        Log.Fine("Exclude AD_Table_ID=" + adTableId + ", AD_Column_ID=" + adColumnId
                                 + " (ro=" + ro + ",ColumnAccessRO=" + access.IsReadOnly + ") = " + retValue);
                    }

                    return retValue;
                }
            }
            else // include
            {
                if (access.AD_Table_ID == adTableId)
                {
                    retValue = false;
                    if (access.AD_Column_ID == adColumnId)
                    {
                        retValue = !ro ? access.IsReadOnly != "Y" : true;
                        if (!retValue)
                        {
                            Log.Fine("Include AD_Table_ID=" + adTableId + ", AD_Column_ID=" + adColumnId
                                     + " (ro=" + ro + ",ColumnAccessRO=" + access.IsReadOnly + ") = " + retValue);
                        }

                        return retValue;
                    }
                }
            }
        }

        if (!retValue)
        {
            Log.Fine("AD_Table_ID=" + adTableId + ", AD_Column_ID=" + adColumnId + " (ro=" + ro + ") = " + retValue);
        }

        return retValue;
    }

    /// <summary>Whether the role has access to a record.</summary>
    public bool IsRecordAccess(int adTableId, int recordId, bool ro)
    {
        LoadRecordAccess(false);
        var negativeList = true;
        foreach (var ra in m_recordAccess!)
        {
            if (ra.AD_Table_ID != adTableId)
            {
                continue;
            }

            if (ra.IsExclude == "Y") // exclude
            {
                if (ra.Get_ValueAsInt(ra.GetColumnIndex("Record_ID")) == recordId)
                {
                    return ro ? ra.IsReadOnly == "Y" : false;
                }
            }
            else // include
            {
                negativeList = false; // has to be defined
                if (ra.Get_ValueAsInt(ra.GetColumnIndex("Record_ID")) == recordId)
                {
                    return !ro || true;
                }
            }
        }

        return negativeList;
    }
}
