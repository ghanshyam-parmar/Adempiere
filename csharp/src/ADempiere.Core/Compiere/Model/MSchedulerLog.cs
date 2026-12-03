using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Proxy model for SchedulerLog.
/// Port of <c>org.compiere.model.MSchedulerLog</c>.
/// </summary>
public class MSchedulerLog : X_AD_SchedulerLog
{
    /// <summary>Loads the record by ID.</summary>
    public MSchedulerLog(IDictionary<string, object?> ctx, int mSchedulerLogId, string? trxName = null)
        : base(ctx, mSchedulerLogId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MSchedulerLog(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}