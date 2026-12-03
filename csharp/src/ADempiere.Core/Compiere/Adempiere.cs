namespace Compiere;

/// <summary>
/// Application-wide constants and home-directory resolution.
/// Partial port of <c>org.compiere.Adempiere</c>.
/// </summary>
/// <remarks>
/// The Java class also boots the application (connection, client, system, workflows, archive engines), which depends
/// on <c>CConnection</c>, <c>MClient</c>, <c>MSystem</c>, <c>Login</c>, <c>Ini</c> and the model layer. Only the
/// members used by <see cref="Msg"/> are ported here; the remainder belongs to a later slice.
/// <para>
/// Deviation: <see cref="GetAdempiereHome"/> reads the <c>ADEMPIERE_HOME</c> environment variable, where Java calls
/// <c>Ini.getAdempiereHome()</c> (which reads the same variable through the Ini file layer, not yet ported).
/// </para>
/// </remarks>
public static class Adempiere
{
    /// <summary>Product name (Java's <c>NAME</c>).</summary>
    public const string Name = "ADempiere\u00AE";

    /// <summary>Copyright notice (Java's <c>COPYRIGHT</c>).</summary>
    public const string Copyright = "\u00A9 1999-2023 ADempiere\u00AE";

    /// <summary>Returns the ADempiere home directory.</summary>
    public static string GetAdempiereHome()
    {
        // Try the environment (Java: Ini.getAdempiereHome()).
        var retValue = Environment.GetEnvironmentVariable("ADEMPIERE_HOME");

        // Look in the current directory.
        var userDir = Environment.CurrentDirectory;
        if (string.IsNullOrEmpty(retValue) && userDir.Contains("Adempiere", StringComparison.Ordinal))
        {
            retValue = userDir;
            var pos = retValue.IndexOf("Adempiere", StringComparison.Ordinal);
            retValue = retValue[(pos + 9)..];
        }

        return string.IsNullOrEmpty(retValue)
            ? Path.DirectorySeparatorChar + "Adempiere"
            : retValue;
    }
}
