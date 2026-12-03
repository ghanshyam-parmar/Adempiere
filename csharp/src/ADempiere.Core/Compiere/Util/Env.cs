namespace Compiere.Util;

/// <summary>
/// The ADempiere context and the context/language helpers that <see cref="Language"/> and <see cref="Msg"/> need.
/// Partial port of <c>org.compiere.util.Env</c>.
/// </summary>
/// <remarks>
/// The remaining ~1,700 lines of the Java class resolve roles, clients, users, lookups and window/tab context and
/// therefore depend on <c>org.compiere.model</c>, which is a later slice.
/// <para>
/// Java keeps the context in a <c>java.util.Properties</c>; the port keeps an
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/> to <see cref="object"/>, stored per async flow
/// (<see cref="AsyncLocal{T}"/>) so that concurrent transactions cannot see each other's context.
/// </para>
/// <para>
/// Deviation: <see cref="GetLanguage"/> implements Java's AD_Language branch but not its
/// <c>getPreference(ctx, 0, "Language", false)</c> fallback, which needs an <c>AD_Preference</c> query. When no
/// AD_Language is set the method returns the base language, which is what Java returns when no preference exists.
/// </para>
/// </remarks>
public static class Env
{
    /// <summary>System line separator (Java's <c>Env.NL</c>).</summary>
    public static readonly string NL = Environment.NewLine;

    /// <summary>Context key of the language (Java's <c>Env.LANGUAGE</c>).</summary>
    public const string LANGUAGE = "#AD_Language";

    /// <summary>Context key of the user (Java's <c>Env.AD_USER_ID</c>).</summary>
    public const string AD_USER_ID = "#AD_User_ID";

    /// <summary>Context key of the organization (Java's <c>Env.AD_ORG_ID</c>).</summary>
    public const string AD_ORG_ID = "#AD_Org_ID";

    /// <summary>Context key of the client (Java's <c>Env.AD_CLIENT_ID</c>).</summary>
    public const string AD_CLIENT_ID = "#AD_Client_ID";

    private static readonly AsyncLocal<IDictionary<string, object?>?> Current = new();

    /// <summary>Returns the context of the current async flow, creating it on first use.</summary>
    public static IDictionary<string, object?> GetCtx()
        => Current.Value ??= new Dictionary<string, object?>(StringComparer.Ordinal);

    /// <summary>Replaces the context of the current async flow.</summary>
    public static void SetCtx(IDictionary<string, object?>? context) => Current.Value = context;

    /// <summary>Discards the context of the current async flow (used between tests).</summary>
    public static void ResetCtx() => Current.Value = null;

    /// <summary>Returns the global context value, or <c>""</c> (Java's <c>getContext(ctx, context)</c>).</summary>
    public static string GetContext(IDictionary<string, object?>? ctx, string? context)
    {
        if (ctx is null || context is null)
        {
            throw new ArgumentException("Require Context");
        }

        return ctx.TryGetValue(context, out var value) ? value?.ToString() ?? "" : "";
    }

    /// <summary>Returns a window context value, falling back to the <c>#</c>-prefixed global value.</summary>
    public static string GetContext(IDictionary<string, object?>? ctx, int windowNo, string? context, bool onlyWindow)
    {
        if (ctx is null)
        {
            throw new ArgumentException("No Ctx");
        }

        if (context is null)
        {
            throw new ArgumentException("Require Context");
        }

        if (ctx.TryGetValue(windowNo + "|" + context, out var value) && value is not null)
        {
            return value.ToString() ?? "";
        }

        // Explicit base values.
        if (context.StartsWith('#') || context.StartsWith('$'))
        {
            return GetContext(ctx, context);
        }

        if (onlyWindow)
        {
            return "";
        }

        return GetContext(ctx, "#" + context);
    }

    /// <summary>Returns a window context value.</summary>
    public static string GetContext(IDictionary<string, object?>? ctx, int windowNo, string? context)
        => GetContext(ctx, windowNo, context, onlyWindow: false);

    /// <summary>Returns the AD_Language of <paramref name="ctx"/>, or the base language.</summary>
    public static string GetAD_Language(IDictionary<string, object?>? ctx)
    {
        if (ctx is not null)
        {
            var lang = GetContext(ctx, LANGUAGE);
            if (!string.IsNullOrEmpty(lang))
            {
                return lang;
            }
        }

        return Language.GetBaseAD_Language();
    }

    /// <summary>Returns the language of <paramref name="ctx"/>, or the base language.</summary>
    public static Language GetLanguage(IDictionary<string, object?>? ctx)
    {
        if (ctx is not null)
        {
            var lang = GetAD_Language(ctx);
            if (!string.IsNullOrEmpty(lang))
            {
                return Language.GetLanguage(lang);
            }
        }

        return Language.GetBaseLanguage();
    }

    /// <summary>Returns whether the context is a sales-order transaction (default <see langword="true"/>).</summary>
    public static bool IsSOTrx(IDictionary<string, object?>? ctx)
    {
        var value = GetContext(ctx, "IsSOTrx");
        return value != "N";
    }

    /// <summary>Returns whether <paramref name="adLanguage"/> is the base language.</summary>
    /// <remarks>
    /// The Java table-name parameter is ignored, exactly as in the Java implementation, whose body is commented out
    /// and simply delegates to <c>Language.isBaseLanguage</c>.
    /// </remarks>
    public static bool IsBaseLanguage(string? adLanguage, string? tableName)
        => Language.IsBaseLanguage(adLanguage);

    /// <summary>Returns whether <paramref name="language"/> is the base language.</summary>
    public static bool IsBaseLanguage(Language language, string? tableName)
    {
        ArgumentNullException.ThrowIfNull(language);
        return language.IsBaseLanguage();
    }

    /// <summary>Returns whether <paramref name="ctx"/> uses the base language for <paramref name="tableName"/>.</summary>
    public static bool IsBaseLanguage(IDictionary<string, object?>? ctx, string? tableName)
        => Language.IsBaseLanguage(GetAD_Language(ctx));

    /// <summary>Returns the global context value as an integer, or 0.</summary>
    public static int GetContextAsInt(IDictionary<string, object?>? ctx, string? context)
    {
        if (ctx is null || context is null)
        {
            throw new ArgumentException("Require Context");
        }

        var s = GetContext(ctx, context);
        if (s.Length == 0)
        {
            s = GetContext(ctx, 0, context, onlyWindow: false); // search 0 and defaults
        }

        if (s.Length == 0)
        {
            return 0;
        }

        try
        {
            return int.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
        }
        catch (FormatException ex)
        {
            CLogger.GetCLogger("org.compiere.util.Env").Log(
                LogLevel.Severe, "(" + context + ") = " + s, ex);
        }

        return 0;
    }

    /// <summary>Returns the login client ID.</summary>
    public static int GetAD_Client_ID(IDictionary<string, object?>? ctx) => GetContextAsInt(ctx, AD_CLIENT_ID);

    /// <summary>Returns the login organization ID.</summary>
    public static int GetAD_Org_ID(IDictionary<string, object?>? ctx) => GetContextAsInt(ctx, AD_ORG_ID);

    /// <summary>Returns the login user ID.</summary>
    public static int GetAD_User_ID(IDictionary<string, object?>? ctx) => GetContextAsInt(ctx, AD_USER_ID);

    /// <summary>The current role id from the context (Java's <c>Env.getAD_Role_ID(ctx)</c>).</summary>
    public static int GetAD_Role_ID(IDictionary<string, object?> ctx) => GetContextAsInt(ctx, "#AD_Role_ID");

    /// <summary>Whether the current client is multi-lingual (Java's <c>Env.isMultiLingualDocument</c>).</summary>
    public static bool IsMultiLingualDocument(IDictionary<string, object?>? ctx)
        => Compiere.Model.MClient.Get(ctx ?? GetCtx()).Get_ValueAsString("IsMultiLingualDocument") == "Y";
}
