using System.Text;

namespace Compiere.Util;

/// <summary>
/// Application property file (<c>Adempiere.properties</c>) and the client/server flag.
/// Core port of <c>org.compiere.util.Ini</c>.
/// </summary>
/// <remarks>
/// Ported: property load/save, get/set (with <see cref="SecureEngine"/> encryption in client mode), boolean flags,
/// client mode, and the ADempiere home lookup.
/// <para>Not ported: the JMX/InitialContext lookups of <c>getAdempiereHome</c>, and the
/// <c>ModelValidationEngine.get().beforeSaveProperties()</c> callback in <c>saveProperties</c> (the engine does not
/// exist yet).</para>
/// <para>The Java <c>Properties</c> format is reproduced: comments, <c>key=value</c>/<c>key:value</c>, escapes and
/// backslash line continuations.</para>
/// </remarks>
public static class Ini
{
    /// <summary>Property: print preview.</summary>
    public const string P_PRINTPREVIEW = "PrintPreview";


    /// <summary>Property file name.</summary>
    public const string ADEMPIERE_PROPERTY_FILE = "Adempiere.properties";

    /// <summary>Application user ID key.</summary>
    public const string P_UID = "ApplicationUserID";

    /// <summary>Application password key.</summary>
    public const string P_PWD = "ApplicationPassword";

    /// <summary>Language key.</summary>
    public const string P_LANGUAGE = "Language";

    /// <summary>Connection key.</summary>
    public const string P_CONNECTION = "Connection";

    /// <summary>Save system records.</summary>
    public const string P_ADEMPIERESYS = "AdempiereSys";

    /// <summary>Log migration scripts.</summary>
    public const string P_LOGMIGRATIONSCRIPT = "LogMigrationScript";

    /// <summary>Cache windows.</summary>
    public const string P_CACHE_WINDOW = "CacheWindow";

    /// <summary>Today's date marker (first-run detection).</summary>
    public const string P_TODAY = "CDate";

    /// <summary>Environment variable holding ADempiere's home directory.</summary>
    public const string ADEMPIERE_HOME = "ADEMPIERE_HOME";

    private static Dictionary<string, string> s_prop = new(StringComparer.Ordinal);
    private static bool s_client;
    private static bool s_loaded;
    private static string? s_propertyFileName;

    /// <summary>Whether the application runs in client mode.</summary>
    public static bool IsClient() => s_client;

    /// <summary>Sets client mode.</summary>
    public static void SetClient(bool client) => s_client = client;

    /// <summary>Whether properties have been loaded.</summary>
    public static bool IsLoaded() => s_loaded;

    /// <summary>Returns the loaded properties (a copy).</summary>
    public static IDictionary<string, string> GetProperties() => new Dictionary<string, string>(s_prop, StringComparer.Ordinal);

    /// <summary>Replaces the property set (used by tests and setup).</summary>
    public static void SetProperties(IDictionary<string, string>? properties)
    {
        s_prop = properties is null
            ? new Dictionary<string, string>(StringComparer.Ordinal)
            : new Dictionary<string, string>(properties, StringComparer.Ordinal);

        // Replacing the property set invalidates the association with the file it came from.
        s_propertyFileName = null;
    }

    /// <summary>Loads the property file, returning whether this is a first run.</summary>
    public static bool LoadProperties(string? filename)
    {
        var loadOk = true;
        s_prop = new Dictionary<string, string>(StringComparer.Ordinal);

        try
        {
            if (filename is not null && File.Exists(filename))
            {
                foreach (var (key, value) in ParseProperties(File.ReadAllText(filename, Encoding.Latin1)))
                {
                    s_prop[key] = value;
                }
            }
            else
            {
                loadOk = false;
            }
        }
        catch (Exception ex)
        {
            CLogger.GetCLogger(typeof(Ini)).Log(LogLevel.Severe, filename + " - " + ex.Message, ex);
            loadOk = false;
        }

        var firstTime = !loadOk || !s_prop.TryGetValue(P_TODAY, out var today) || string.IsNullOrEmpty(today);
        if (firstTime)
        {
            CheckProperties();
        }

        if (!loadOk || firstTime)
        {
            SaveProperties(tryUserHome: true);
        }

        s_loaded = true;
        s_propertyFileName = filename;
        return firstTime;
    }

    /// <summary>Saves the properties to disk.</summary>
    public static void SaveProperties(bool tryUserHome)
    {
        var fileName = GetFileName(tryUserHome);

        try
        {
            var directory = Path.GetDirectoryName(fileName);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var builder = new StringBuilder();
            builder.Append("#Adempiere").Append(Environment.NewLine);
            foreach (var (key, value) in s_prop)
            {
                builder.Append(Escape(key)).Append('=').Append(Escape(value)).Append(Environment.NewLine);
            }

            File.WriteAllText(fileName, builder.ToString(), Encoding.Latin1);
        }
        catch (Exception ex)
        {
            CLogger.GetCLogger(typeof(Ini)).Log(LogLevel.Severe, "Cannot save Properties to " + fileName + " - " + ex.Message, ex);
        }
    }

    /// <summary>Sets a property, encrypting it in client mode.</summary>
    public static void SetProperty(string key, string? value)
    {
        ArgumentException.ThrowIfNullOrEmpty(key);

        if (!IsClient())
        {
            s_prop[key] = SecureInterface.CLEARVALUE_START + value + SecureInterface.CLEARVALUE_END;
            return;
        }

        if (value is null)
        {
            s_prop[key] = "";
            return;
        }

        s_prop[key] = SecureEngine.Encrypt(value) ?? "";
    }

    /// <summary>Sets a boolean property as <c>Y</c>/<c>N</c>.</summary>
    public static void SetProperty(string key, bool value) => SetProperty(key, value ? "Y" : "N");

    /// <summary>Sets an integer property.</summary>
    public static void SetProperty(string key, int value)
        => SetProperty(key, value.ToString(System.Globalization.CultureInfo.InvariantCulture));

    /// <summary>Returns the property value, decrypting it, or <c>""</c>.</summary>
    public static string GetProperty(string? key)
    {
        if (key is null || !s_prop.TryGetValue(key, out var retStr) || string.IsNullOrEmpty(retStr))
        {
            return "";
        }

        return SecureEngine.Decrypt(retStr) ?? "";
    }

    /// <summary>Returns whether the property equals <c>"Y"</c>.</summary>
    public static bool IsPropertyBool(string key) => GetProperty(key) == "Y";

    /// <summary>Returns whether windows are cached.</summary>
    public static bool IsCacheWindow() => GetProperty(P_CACHE_WINDOW) == "Y";

    /// <summary>Returns the ADempiere home directory.</summary>
    public static string GetAdempiereHome()
        => Environment.GetEnvironmentVariable(ADEMPIERE_HOME) is { Length: > 0 } env
            ? env
            : Path.DirectorySeparatorChar + "Adempiere";

    /// <summary>Sets the ADempiere home directory for this process.</summary>
    public static void SetAdempiereHome(string? home)
    {
        if (!string.IsNullOrEmpty(home))
        {
            Environment.SetEnvironmentVariable(ADEMPIERE_HOME, home);
        }
    }

    /// <summary>Returns the property file path.</summary>
    public static string GetFileName(bool tryUserHome)
    {
        if (!string.IsNullOrEmpty(s_propertyFileName))
        {
            return s_propertyFileName!;
        }

        var home = tryUserHome ? GetAdempiereHome() : Environment.CurrentDirectory;
        return Path.Combine(home, ADEMPIERE_PROPERTY_FILE);
    }

    /// <summary>Sets first-run defaults.</summary>
    private static void CheckProperties()
    {
        if (!s_prop.ContainsKey(P_TODAY))
        {
            s_prop[P_TODAY] = DateTime.Now.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        }

        if (!s_prop.ContainsKey(P_ADEMPIERESYS))
        {
            s_prop[P_ADEMPIERESYS] = "N";
        }
    }

    /// <summary>Parses a Java <c>.properties</c> document.</summary>
    internal static IEnumerable<KeyValuePair<string, string>> ParseProperties(string content)
    {
        ArgumentNullException.ThrowIfNull(content);

        var lines = content.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Split('\n');
        var logical = new StringBuilder();

        foreach (var rawLine in lines)
        {
            var line = logical.Length == 0 ? rawLine.TrimStart() : rawLine.TrimStart();

            if (logical.Length == 0 && (line.Length == 0 || line[0] is '#' or '!'))
            {
                continue;
            }

            if (line.EndsWith('\\'))
            {
                logical.Append(line.AsSpan(0, line.Length - 1));
                continue;
            }

            logical.Append(line);
            var text = logical.ToString();
            logical.Clear();

            if (text.Length == 0)
            {
                continue;
            }

            var separator = -1;
            for (var i = 0; i < text.Length; i++)
            {
                if (text[i] is '=' or ':')
                {
                    separator = i;
                    break;
                }

                if (char.IsWhiteSpace(text[i]))
                {
                    separator = i;
                    break;
                }

                if (text[i] == '\\')
                {
                    i++;
                }
            }

            if (separator < 0)
            {
                yield return new KeyValuePair<string, string>(Unescape(text.Trim()), "");
                continue;
            }

            var key = Unescape(text[..separator].Trim());
            var value = text[(separator + 1)..].TrimStart();
            yield return new KeyValuePair<string, string>(key, Unescape(value));
        }
    }

    private static string Unescape(string value)
    {
        var builder = new StringBuilder(value.Length);
        for (var i = 0; i < value.Length; i++)
        {
            var c = value[i];
            if (c != '\\' || i + 1 >= value.Length)
            {
                builder.Append(c);
                continue;
            }

            i++;
            var next = value[i];
            switch (next)
            {
                case 'u' when i + 4 < value.Length:
                    var hex = value.Substring(i + 1, 4);
                    if (ushort.TryParse(hex, System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture, out var code))
                    {
                        builder.Append((char)code);
                        i += 4;
                    }
                    else
                    {
                        builder.Append("\\u");
                    }

                    break;
                case 't':
                    builder.Append('\t');
                    break;
                case 'n':
                    builder.Append('\n');
                    break;
                case 'r':
                    builder.Append('\r');
                    break;
                default:
                    builder.Append(next);
                    break;
            }
        }

        return builder.ToString();
    }

    private static string Escape(string value)
    {
        var builder = new StringBuilder(value.Length);
        foreach (var c in value)
        {
            switch (c)
            {
                case '\\':
                    builder.Append("\\\\");
                    break;
                case '=':
                case ':':
                    builder.Append('\\').Append(c);
                    break;
                case '\n':
                    builder.Append("\\n");
                    break;
                case '\r':
                    builder.Append("\\r");
                    break;
                default:
                    builder.Append(c);
                    break;
            }
        }

        return builder.ToString();
    }
}
