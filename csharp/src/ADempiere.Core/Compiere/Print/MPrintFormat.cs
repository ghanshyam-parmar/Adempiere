using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Util;

namespace Compiere.Print;

/// <summary>
/// Print format (report/document layout with its items).
/// Port of <c>org.compiere.print.MPrintFormat</c>.
/// </summary>
/// <remarks>
/// Documented gap: <c>getAccessiblePrintFormats(...)</c> returns a JDBC <c>RowSet</c>, which has no ADO.NET counterpart in
/// this port (the other closure classes store row lists when they need scrolling); it is omitted.
/// </remarks>
public partial class MPrintFormat : X_AD_PrintFormat
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MPrintFormat));

    private MPrintFormatItem[]? m_items;
    private string? m_translationViewLanguage;
    private Language m_language;
    private MPrintTableFormat? m_tFormat;

    /// <summary>Loads a print format by ID.</summary>
    public MPrintFormat(IDictionary<string, object?> ctx, int adPrintFormatId, string? trxName = null)
        : base(ctx, adPrintFormatId, trxName)
    {
        m_language = Env.GetLanguage(ctx);
        if (adPrintFormatId == 0)
        {
            SetStandardHeaderFooter(true);
            SetIsTableBased(true);
            IsForm = "N";
            IsDefault = "N";
        }

        m_items = GetItems();
    }

    /// <summary>Creates a print format from the current reader row.</summary>
    public MPrintFormat(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
        m_language = Env.GetLanguage(ctx);
        m_items = GetItems();
    }

    /// <summary>The language of the format.</summary>
    public Language GetLanguage() => m_language;

    /// <summary>Sets the language.</summary>
    public void SetLanguage(Language? language)
    {
        if (language is not null)
        {
            m_language = language;
        }

        m_translationViewLanguage = null;
    }

    /// <summary>The ordered column ids (by sort number).</summary>
    public int[] GetOrderAD_Column_IDs()
    {
        // SortNo -> AD_Column_ID.
        var map = new SortedDictionary<int, int>();
        foreach (var item in m_items!)
        {
            // Sort order and column must be > 0.
            if (item.SortNo != 0 && item.AD_Column_ID != 0)
            {
                map[item.SortNo] = item.AD_Column_ID;
            }
        }

        return [.. map.Values];
    }

    /// <summary>The ids of the printed columns.</summary>
    public int[] GetAD_Column_IDs()
    {
        var list = new List<int>();
        foreach (var item in m_items!)
        {
            if (item.AD_Column_ID != 0 && item.IsPrinted == "Y")
            {
                list.Add(item.AD_Column_ID);
            }
        }

        return [.. list];
    }

    private void SetItems(MPrintFormatItem[]? items)
    {
        if (items is not null)
        {
            m_items = items;
        }
    }

    /// <summary>The items of the format (active, access-filtered, ordered by sequence).</summary>
    public MPrintFormatItem[] GetItems()
    {
        var list = new List<MPrintFormatItem>();
        const string Sql = "SELECT * FROM AD_PrintFormatItem pfi "
                           + "WHERE pfi.AD_PrintFormat_ID=? AND pfi.IsActive='Y'"
                           // Display restrictions - passwords, etc.
                           + " AND NOT EXISTS (SELECT * FROM AD_Field f "
                           + "WHERE pfi.AD_Column_ID=f.AD_Column_ID"
                           + " AND (f.IsEncrypted='Y' OR f.ObscureType IS NOT NULL))"
                           + "ORDER BY SeqNo";
        var role = MRole.GetDefault(GetCtx(), false);
        try
        {
            using var statement = DB.PrepareStatement(Sql, [GetID()], Get_TrxName());
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                var pfi = new MPrintFormatItem(GetCtx(), reader, Get_TrxName());
                if (role.IsColumnAccess(Get_ValueAsInt(GetColumnIndex("AD_Table_ID")),
                        pfi.AD_Column_ID, true))
                {
                    list.Add(pfi);
                }
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, Sql, e);
        }

        return [.. list];
    }

    /// <summary>The number of items (-1 when unknown).</summary>
    public int GetItemCount() => m_items?.Length ?? -1;

    /// <summary>The item at an index.</summary>
    public MPrintFormatItem GetItem(int index)
    {
        if (index < 0 || index >= m_items!.Length)
        {
            throw new IndexOutOfRangeException("Index=" + index + " - Length=" + m_items!.Length);
        }

        return m_items[index];
    }

    /// <summary>Copies the item translations from the base rows.</summary>
    public void SetTranslation()
    {
        var sql = "UPDATE AD_PrintFormatItem_Trl t"
                  + " SET (PrintName, PrintNameSuffix)="
                  + " (SELECT PrintName, PrintNameSuffix FROM AD_PrintFormatItem i WHERE i.AD_PrintFormatItem_ID=t.AD_PrintFormatItem_ID) "
                  + "WHERE AD_PrintFormatItem_ID IN"
                  + " (SELECT AD_PrintFormatItem_ID FROM AD_PrintFormatItem WHERE AD_PrintFormat_ID=" + GetID() + ")";
        var no = DB.ExecuteUpdate(sql, parameters: null, Get_TrxName());
        Log.Fine("setTranslation #" + no);
    }

    /// <summary>Sets the standard header/footer flag (and zeroes the margins when set).</summary>
    public void SetStandardHeaderFooter(bool standardHeaderFooter)
    {
        IsStandardHeaderFooter = standardHeaderFooter ? "Y" : "N";
        if (standardHeaderFooter)
        {
            FooterMargin = 0;
            HeaderMargin = 0;
        }
    }

    /// <summary>Sets the table-based flag (clearing form mode when set).</summary>
    public void SetIsTableBased(bool tableBased)
    {
        Set_ValueNoCheck("IsTableBased", tableBased ? "Y" : "N");
        if (tableBased)
        {
            IsForm = "N";
        }
    }

    /// <summary>Sets the translation-view language.</summary>
    public void SetTranslationLanguage(Language? language)
    {
        if (language is null || language.IsBaseLanguage())
        {
            Log.Info("Ignored - " + language);
            m_translationViewLanguage = null;
        }
        else
        {
            Log.Info("Language=" + language.GetAD_Language());
            m_translationViewLanguage = language.GetAD_Language();
            m_language = language;
        }
    }

    /// <summary>Whether a translation view is active.</summary>
    public bool IsTranslationView() => m_translationViewLanguage is not null;

    /// <summary>Restricts a translation-view query to the current language.</summary>
    public void SetTranslationViewQuery(MQuery? query)
    {
        // Set the table name and add a restriction when the query is a view and a language is set.
        if (m_translationViewLanguage is not null && query is not null
                                                  && query.GetTableName()!.ToUpperInvariant()
                                                      .EndsWith("_V", StringComparison.Ordinal))
        {
            query.SetTableName(query.GetTableName() + "t");
            query.AddRestriction("AD_Language", MQuery.EQUAL, m_translationViewLanguage);
        }
    }

    /// <summary>Sets the table format id (reloading the cached table format).</summary>
    public void SetAD_PrintTableFormat_ID(int adPrintTableFormatId)
    {
        Set_ValueNoCheck("AD_PrintTableFormat_ID", adPrintTableFormatId);
        m_tFormat = MPrintTableFormat.Get(GetCtx(), adPrintTableFormatId,
            Get_ValueAsInt(GetColumnIndex("AD_PrintFont_ID")));
    }

    /// <summary>The table format.</summary>
    public MPrintTableFormat? GetTableFormat()
        => m_tFormat ??= MPrintTableFormat.Get(GetCtx(),
            Get_ValueAsInt(GetColumnIndex("AD_PrintTableFormat_ID")),
            Get_ValueAsInt(GetColumnIndex("AD_PrintFont_ID")));

    /// <inheritdoc />
    public override string ToString()
        => "MPrintFormat[ID=" + GetID() + ",Name=" + Name
           + ",Language=" + GetLanguage() + ",Items=" + GetItemCount() + "]";

    /// <summary>Java's <c>loadSpecial</c> returns <see langword="null"/> (copy support only).</summary>
    protected override object? LoadSpecial(System.Data.Common.DbDataReader reader, int index) => null;

    /// <summary>Java's <c>saveNewSpecial</c> (copy support only).</summary>
    protected override string SaveNewSpecial(object? value, int index) => value?.ToString() ?? "NULL";
}
