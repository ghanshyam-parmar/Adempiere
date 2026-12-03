using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Proxy model for AlertProcessorLog.
/// Port of <c>org.compiere.model.MAlertProcessorLog</c>.
/// </summary>
public class MAlertProcessorLog : X_AD_AlertProcessorLog
{
    /// <summary>Loads the record by ID.</summary>
    public MAlertProcessorLog(IDictionary<string, object?> ctx, int mAlertProcessorLogId, string? trxName = null)
        : base(ctx, mAlertProcessorLogId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MAlertProcessorLog(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}