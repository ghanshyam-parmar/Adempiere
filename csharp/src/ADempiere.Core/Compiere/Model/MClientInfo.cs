using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Client information (calendars, trees, accounting schema, discount policy).
/// Port of <c>org.compiere.model.MClientInfo</c>.
/// </summary>
/// <remarks>
/// <c>getMAcctSchema1()</c> and <c>getC_Currency_ID()</c> need <c>MAcctSchema</c>, which is not ported; they return
/// <see langword="null"/>/0 and say so, rather than loading a partially-populated schema.
/// </remarks>
public class MClientInfo : X_AD_ClientInfo
{
    private static readonly CCache<int, MClientInfo> s_cache = new("AD_ClientInfo", 2);

    private bool m_createNew;

    /// <summary>Returns the cached client info.</summary>
    public static MClientInfo Get(IDictionary<string, object?> ctx, int clientId)
    {
        var cached = s_cache.Get(clientId);
        if (cached is not null)
        {
            return cached;
        }

        var clientInfo = Get(ctx, clientId, null);
        s_cache.Put(clientId, clientInfo);
        return clientInfo;
    }

    /// <summary>Returns the client info for a client.</summary>
    public static MClientInfo Get(IDictionary<string, object?> ctx, int clientId, string? trxName)
        => new Query(ctx, Table_Name, "AD_Client_ID=?", trxName)
            .SetParameters(clientId)
            .First<MClientInfo>()!;

    /// <summary>Returns the client info of the current client.</summary>
    public static MClientInfo Get(IDictionary<string, object?> ctx) => Get(ctx, Env.GetAD_Client_ID(ctx));

    /// <summary>Creates an empty client info (multi-key table).</summary>
    public MClientInfo(IDictionary<string, object?> ctx, int ignored, string? trxName = null)
        : base(ctx, ignored, trxName)
    {
        if (ignored != 0)
        {
            throw new ArgumentException("Multi-Key");
        }
    }

    /// <summary>Creates client info from the current reader row.</summary>
    public MClientInfo(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Creates client info for a client with the primary trees.</summary>
    public MClientInfo(MClient client, int adTreeOrgId, int adTreeBPartnerId,
        int adTreeProjectId, int adTreeSalesRegionId, int adTreeProductId,
        int adTreeCampaignId, int adTreeActivityId, string? trxName)
        : base(client.GetCtx(), 0, trxName)
    {
        Set_ValueNoCheck("AD_Client_ID", client.GetAD_Client_ID()); // to make sure
        Set_ValueNoCheck("AD_Org_ID", 0);
        Set_ValueNoCheck("IsDiscountLineAmt", "N");
        //
        Set_ValueNoCheck("AD_Tree_Menu_ID", 10); // HARDCODED
        //
        Set_ValueNoCheck("AD_Tree_Org_ID", adTreeOrgId);
        Set_ValueNoCheck("AD_Tree_BPartner_ID", adTreeBPartnerId);
        Set_ValueNoCheck("AD_Tree_Project_ID", adTreeProjectId);
        Set_ValueNoCheck("AD_Tree_SalesRegion_ID", adTreeSalesRegionId);
        Set_ValueNoCheck("AD_Tree_Product_ID", adTreeProductId);
        Set_ValueNoCheck("AD_Tree_Campaign_ID", adTreeCampaignId);
        Set_ValueNoCheck("AD_Tree_Activity_ID", adTreeActivityId);
        //
        m_createNew = true;
    }

    /// <summary>The primary accounting schema, or <see langword="null"/> (requires <c>MAcctSchema</c>).</summary>
    public X_C_AcctSchema? GetMAcctSchema1()
    {
        // Gap: MAcctSchema is not ported, so no schema object can be returned.
        return null;
    }

    /// <summary>The currency of the primary accounting schema, or 0 (requires <c>MAcctSchema</c>).</summary>
    public int GetC_Currency_ID()
    {
        // Gap: MAcctSchema is not ported, so the schema currency cannot be resolved.
        return 0;
    }

    /// <inheritdoc />
    public override bool Save()
    {
        if (Get_ValueAsInt(GetColumnIndex("AD_Org_ID")) != 0)
        {
            Set_ValueNoCheck("AD_Org_ID", 0);
        }

        // Java distinguishes explicit save()/saveUpdate(); PO.Save() dispatches on new-record state, so the flag only
        // tracks whether this instance was built by the tree constructor.
        if (m_createNew)
        {
            m_createNew = false;
        }

        return base.Save();
    }
}
