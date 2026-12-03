using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Proxy model for LdapProcessorLog.
/// Port of <c>org.compiere.model.MLdapProcessorLog</c>.
/// </summary>
public class MLdapProcessorLog : X_AD_LdapProcessorLog
{
    /// <summary>Loads the record by ID.</summary>
    public MLdapProcessorLog(IDictionary<string, object?> ctx, int mLdapProcessorLogId, string? trxName = null)
        : base(ctx, mLdapProcessorLogId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MLdapProcessorLog(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}