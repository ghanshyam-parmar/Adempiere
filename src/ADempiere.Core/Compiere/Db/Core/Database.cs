using Compiere.Util;

namespace Compiere.Db.Core;

/// <summary>
/// Database factory: resolves an <see cref="AdempiereDatabase"/> for a database type or JDBC-style URL.
/// Port of <c>org.compiere.db.Database</c>.
/// </summary>
public class Database
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(Database));

    /// <summary>Database type: Oracle.</summary>
    public static string DB_ORACLE = "Oracle";

    /// <summary>Database type: PostgreSQL.</summary>
    public static string DB_POSTGRESQL = "PostgreSQL";

    /// <summary>Database type: MySQL.</summary>
    public static string DB_MYSQL = "MySQL";

    /// <summary>Database type: MariaDB.</summary>
    public static string DB_MARIADB = "MariaDB";

    /// <summary>The supported database names.</summary>
    public static string[] DB_NAMES = [DB_ORACLE, DB_POSTGRESQL, DB_MYSQL, DB_MARIADB];

    /// <summary>The implementing classes, aligned with <see cref="DB_NAMES"/>.</summary>
    public static Type[] DB_CLASSES = [typeof(DB_Oracle), typeof(DB_PostgreSQL), typeof(DB_MySQL), typeof(DB_MariaDB)];

    /// <summary>The connection timeout in seconds.</summary>
    public static int CONNECTION_TIMEOUT = 10;

    /// <summary>Creates the database implementation for a type, or <see langword="null"/>.</summary>
    public static AdempiereDatabase? GetDatabase(string? type)
    {
        for (var i = 0; i < DB_NAMES.Length; i++)
        {
            if (DB_NAMES[i].Equals(type))
            {
                return (AdempiereDatabase?)Activator.CreateInstance(DB_CLASSES[i]);
            }
        }

        return null;
    }

    /// <summary>Creates the database implementation matching a JDBC-style URL, or <see langword="null"/>.</summary>
    public static AdempiereDatabase? GetDatabaseFromURL(string? url)
    {
        if (url is null)
        {
            Log.Severe("No Database URL");
            return null;
        }

        if (url.Contains("oracle", StringComparison.Ordinal))
        {
            return new DB_Oracle();
        }

        if (url.Contains("postgresql", StringComparison.Ordinal))
        {
            return new DB_PostgreSQL();
        }

        if (url.Contains("mysql", StringComparison.Ordinal))
        {
            return new DB_MySQL();
        }

        if (url.Contains("mariadb", StringComparison.Ordinal))
        {
            return new DB_MariaDB();
        }

        Log.Severe("No Database for " + url);
        return null;
    }
}
