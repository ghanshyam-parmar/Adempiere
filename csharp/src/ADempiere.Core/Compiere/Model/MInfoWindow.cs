using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Proxy model for InfoWindow.
/// Port of <c>org.compiere.model.MInfoWindow</c>.
/// </summary>
public class MInfoWindow : X_AD_InfoWindow
{
    /// <summary>Loads the record by ID.</summary>
    public MInfoWindow(IDictionary<string, object?> ctx, int mInfoWindowId, string? trxName = null)
        : base(ctx, mInfoWindowId, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MInfoWindow(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }
}