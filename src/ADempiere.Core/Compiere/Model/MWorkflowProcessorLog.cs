using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Proxy model over <c>X_AD_WorkflowProcessorLog</c>.
/// Port of <c>org.compiere.model.MWorkflowProcessorLog</c>.
/// </summary>
public class MWorkflowProcessorLog : X_AD_WorkflowProcessorLog
{
    /// <summary>Loads the record by ID.</summary>
    public MWorkflowProcessorLog(IDictionary<string, object?> ctx, int mWorkflowProcessorLogId, string? trxName = null)
        : base(ctx, mWorkflowProcessorLogId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MWorkflowProcessorLog(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}