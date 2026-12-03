using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Proxy model for RequestProcessorLog.
/// Port of <c>org.compiere.model.MRequestProcessorLog</c>.
/// </summary>
public class MRequestProcessorLog : X_R_RequestProcessorLog, AdempiereProcessorLog
{
    /// <summary>Loads the record by ID.</summary>
    public MRequestProcessorLog(IDictionary<string, object?> ctx, int mRequestProcessorLogId, string? trxName = null)
        : base(ctx, mRequestProcessorLogId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MRequestProcessorLog(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    DateTime? AdempiereProcessorLog.GetCreated() => Created;

    string? AdempiereProcessorLog.GetSummary() => Summary;

    string? AdempiereProcessorLog.GetDescription() => Description;

    bool AdempiereProcessorLog.IsError() => IsError == "Y";

    string? AdempiereProcessorLog.GetReference() => Reference;

    string? AdempiereProcessorLog.GetTextMsg() => TextMsg;
}