namespace Compiere.Util;

/// <summary>Known SQL dialects used for database-specific behavior in <see cref="DB"/>.</summary>
public enum DbProviderKind
{
    /// <summary>Unknown or generic ADO.NET provider.</summary>
    Generic,
    /// <summary>PostgreSQL.</summary>
    PostgreSql,
    /// <summary>Oracle.</summary>
    Oracle,
    /// <summary>MySQL.</summary>
    MySql,
    /// <summary>MariaDB.</summary>
    MariaDb,
    /// <summary>Microsoft SQL Server.</summary>
    SqlServer,
    /// <summary>SQLite.</summary>
    Sqlite
}
