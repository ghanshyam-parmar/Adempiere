using System.Data;
using System.Data.Common;
using Adempiere.Exceptions;
using Compiere.Model;

namespace Compiere.Util;

/// <summary>
/// Provider-neutral database access helpers.
/// Initial ADO.NET port of the connection, statement, transaction-routing, and scalar-query core of
/// <c>org.compiere.util.DB</c>.
/// </summary>
/// <remarks>
/// The Java <c>DB</c> is 2,600 lines and also owns SQL dialect translation, model-aware queries, sequences,
/// database-version checks, connection UI and rowset proxies. This implementation intentionally covers the
/// reusable core only: a configured provider, explicit transaction connections, parameterized updates, scalar
/// queries and resource closing. No SQL text is rewritten apart from positional <c>?</c> parameter names.
/// </remarks>
public static class DB
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(DB));
    private static IConnectionProvider? connectionProvider;

    /// <summary>Installs the provider used to create connections.</summary>
    public static void SetConnectionProvider(IConnectionProvider provider)
    {
        ArgumentNullException.ThrowIfNull(provider);
        Volatile.Write(ref connectionProvider, provider);
    }

    /// <summary>Current provider, or <see langword="null"/> before configuration.</summary>
    public static IConnectionProvider? GetConnectionProvider() => Volatile.Read(ref connectionProvider);

    /// <summary>Returns whether a connection provider is configured.</summary>
    public static bool IsConfigured => GetConnectionProvider() is not null;

    /// <summary>Creates a unique transaction name and registers it.</summary>
    public static string CreateTrxName(string? prefix = null) => Trx.CreateTrxName(prefix);

    /// <summary>Gets a named transaction, optionally creating it.</summary>
    public static Trx? GetTrx(string trxName, bool createNew = true) => Trx.Get(trxName, createNew);

    /// <summary>Creates a read/write auto-commit connection.</summary>
    public static TransactionConnection GetConnectionRW(bool createNew = true)
    {
        if (!createNew)
        {
            throw new NotSupportedException("Unpooled connection reuse is managed by the ADO.NET provider.");
        }

        return CreateConnection(autoCommit: true, IsolationLevel.ReadCommitted);
    }

    /// <summary>Creates a new non-auto-commit connection for internal transaction work.</summary>
    public static TransactionConnection GetConnectionID()
        => CreateConnection(autoCommit: false, IsolationLevel.ReadCommitted);

    /// <summary>Creates a new read-only auto-commit connection.</summary>
    /// <remarks>
    /// ADO.NET providers differ in how read-only mode is configured; the base Java implementation also left
    /// <c>setReadOnly</c> disabled to avoid returning a read-only pooled connection to the write pool. This port
    /// returns a normal auto-commit connection; use provider-specific connection configuration when needed.
    /// </remarks>
    public static TransactionConnection GetConnectionRO()
        => CreateConnection(autoCommit: true, IsolationLevel.ReadCommitted);

    /// <summary>Creates a connection with the requested commit and isolation settings.</summary>
    public static TransactionConnection CreateConnection(bool autoCommit, IsolationLevel isolationLevel)
    {
        var provider = GetConnectionProvider()
            ?? throw new InvalidOperationException("No database connection provider is configured.");
        return provider.CreateConnection(autoCommit, isolationLevel);
    }

    /// <summary>Returns true if a connection can be opened.</summary>
    public static bool IsConnected()
    {
        try
        {
            using var connection = GetConnectionRW();
            return true;
        }
        catch (Exception ex)
        {
            Log.Warning("Database connection check failed: " + ex.Message);
            return false;
        }
    }

    /// <summary>Reports configured database kind (Java's <c>isOracle()</c>).</summary>
    public static bool IsOracle() => GetConnectionProvider()?.IsOracle ?? false;

    /// <summary>Reports configured database kind.</summary>
    public static bool IsPostgreSQL() => GetConnectionProvider()?.IsPostgreSQL ?? false;

    /// <summary>Reports configured database kind.</summary>
    public static bool IsMySQL() => GetConnectionProvider()?.IsMySQL ?? false;

    /// <summary>Reports configured database kind.</summary>
    public static bool IsMariaDB() => GetConnectionProvider()?.IsMariaDB ?? false;

    /// <summary>Returns configured database information, or <c>No Database</c>.</summary>
    public static string GetDatabaseInfo() => GetConnectionProvider()?.GetDatabaseInfo() ?? "No Database";

    /// <summary>Creates a prepared statement on the named transaction, or on a new auto-commit connection.</summary>
    public static SqlStatement PrepareStatement(string sql, string? trxName = null)
        => PrepareStatement(sql, parameters: null, trxName);

    /// <summary>Creates a prepared statement and binds positional parameters.</summary>
    public static SqlStatement PrepareStatement(
        string sql,
        IReadOnlyList<object?>? parameters,
        string? trxName = null,
        int timeoutSeconds = 0)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sql);

        TransactionConnection? ownedConnection = null;
        DbCommand? command = null;
        try
        {
            TransactionConnection connection;
            if (trxName is null)
            {
                ownedConnection = GetConnectionRW();
                connection = ownedConnection;
            }
            else
            {
                var trx = Trx.Get(trxName, createNew: true)
                          ?? throw new InvalidOperationException($"Could not create transaction '{trxName}'.");
                connection = trx.GetConnection();
            }

            command = connection.CreateCommand(sql);
            if (timeoutSeconds > 0)
            {
                command.CommandTimeout = timeoutSeconds;
            }

            command.CommandText = SqlParameterBinder.Bind(command, sql, parameters);
            var statement = new SqlStatement(command, ownedConnection);
            command = null;
            ownedConnection = null;
            return statement;
        }
        catch
        {
            command?.Dispose();
            ownedConnection?.Dispose();
            throw;
        }
    }

    /// <summary>Executes an update and throws <see cref="DBException"/> on failure.</summary>
    public static int ExecuteUpdateEx(string sql, IReadOnlyList<object?>? parameters, string? trxName = null, int timeoutSeconds = 0)
    {
        try
        {
            using var statement = PrepareStatement(sql, parameters, trxName, timeoutSeconds);
            return statement.ExecuteUpdate();
        }
        catch (DBException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new DBException(ex, sql, parameters);
        }
    }

    /// <summary>Executes an update without parameters and throws on failure.</summary>
    public static int ExecuteUpdateEx(string sql, string? trxName = null, int timeoutSeconds = 0)
        => ExecuteUpdateEx(sql, parameters: null, trxName, timeoutSeconds);

    /// <summary>Executes an update and returns <c>-1</c> on failure, logging the exception.</summary>
    public static int ExecuteUpdate(string sql, IReadOnlyList<object?>? parameters = null, string? trxName = null, int timeoutSeconds = 0)
    {
        try
        {
            return ExecuteUpdateEx(sql, parameters, trxName, timeoutSeconds);
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, sql, ex);
            return -1;
        }
    }

    /// <summary>Executes a scalar query, returning the first value as an integer or <c>-1</c> when no row exists.</summary>
    public static int GetSQLValueEx(string? trxName, string sql, params object?[] parameters)
    {
        try
        {
            using var statement = PrepareStatement(sql, parameters, trxName);
            var value = statement.ExecuteScalar();
            return value is null or DBNull
                ? -1
                : Convert.ToInt32(value, System.Globalization.CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (ex is not DBException)
        {
            throw new DBException(ex, sql, parameters);
        }
    }

    /// <summary>Executes a scalar query, returning the first value as an integer, or <c>-1</c> on failure.</summary>
    public static int GetSQLValue(string? trxName, string sql, params object?[] parameters)
    {
        try
        {
            return GetSQLValueEx(trxName, sql, parameters);
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, sql, ex);
            return -1;
        }
    }

    /// <summary>Executes a scalar query, returning the first value as a string or <see langword="null"/>.</summary>
    public static string? GetSQLValueStringEx(string? trxName, string sql, params object?[] parameters)
    {
        try
        {
            using var statement = PrepareStatement(sql, parameters, trxName);
            var value = statement.ExecuteScalar();
            return value is null or DBNull ? null : Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (ex is not DBException)
        {
            throw new DBException(ex, sql, parameters);
        }
    }

    /// <summary>Executes a scalar query, returning the first value as a decimal or <see langword="null"/>.</summary>
    public static decimal? GetSQLValueBDEx(string? trxName, string sql, params object?[] parameters)
    {
        try
        {
            using var statement = PrepareStatement(sql, parameters, trxName);
            var value = statement.ExecuteScalar();
            return value is null or DBNull
                ? null
                : Convert.ToDecimal(value, System.Globalization.CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (ex is not DBException)
        {
            throw new DBException(ex, sql, parameters);
        }
    }

    /// <summary>Commits a named transaction.</summary>
    /// <returns>True when committed; true for a null transaction name (auto-commit scope).</returns>
    public static bool Commit(bool throwException, string? trxName)
    {
        if (trxName is null)
        {
            return true;
        }

        var trx = Trx.Get(trxName, createNew: false);
        if (trx is not null)
        {
            return trx.Commit(throwException);
        }

        if (throwException)
        {
            throw new InvalidOperationException($"Could not load transaction with identifier: {trxName}");
        }

        return false;
    }

    /// <summary>Rolls back a named transaction, or no-ops for null (auto-commit) scope.</summary>
    public static bool Rollback(bool throwException, string? trxName)
    {
        if (trxName is null)
        {
            return true;
        }

        var trx = Trx.Get(trxName, createNew: false);
        if (trx is null)
        {
            if (throwException)
            {
                throw new InvalidOperationException($"Could not load transaction with identifier: {trxName}");
            }

            return false;
        }

        return trx.Rollback(throwException);
    }

    /// <summary>Closes an ADO.NET reader.</summary>
    public static void Close(DbDataReader? reader) => reader?.Dispose();

    /// <summary>Closes an ADO.NET command.</summary>
    public static void Close(DbCommand? command) => command?.Dispose();

    /// <summary>Closes both an ADO.NET reader and command.</summary>
    public static void Close(DbDataReader? reader, DbCommand? command)
    {
        reader?.Dispose();
        command?.Dispose();
    }

    /// <summary>Clears the configured provider, for isolated tests and application shutdown.</summary>
    public static void ResetConnectionProvider() => Volatile.Write(ref connectionProvider, null);

    /// <summary>Returns the next ID for a table, using the context's client.</summary>
    public static int GetNextID(IDictionary<string, object?> ctx, string tableName, string? trxName = null)
    {
        if (ctx is null)
        {
            throw new ArgumentException("Context missing");
        }

        if (string.IsNullOrEmpty(tableName))
        {
            throw new ArgumentException("TableName missing");
        }

        return GetNextID(Env.GetAD_Client_ID(ctx), tableName, trxName);
    }

    /// <summary>Returns the next ID for a table.</summary>
    /// <remarks>
    /// Java can take a native database sequence when <c>SYSTEM_NATIVE_SEQUENCE</c> is enabled; that mode is not
    /// ported, so the port always uses <see cref="MSequence.GetNextID"/> and logs the substitution.
    /// </remarks>
    public static int GetNextID(int adClientId, string tableName, string? trxName = null)
    {
        var systemNativeSequence = MSysConfig.GetBooleanValue("SYSTEM_NATIVE_SEQUENCE", false);
        if (systemNativeSequence)
        {
            Log.Warning("SYSTEM_NATIVE_SEQUENCE is not ported; using AD_Sequence for " + tableName);
        }

        return MSequence.GetNextID(adClientId, tableName, trxName);
    }

    /// <summary>Separator between SQL statements in generated DDL.</summary>
    public const string SQLSTATEMENT_SEPARATOR = "\n/\n";

    /// <summary>Quotes a string as an SQL literal (Java's <c>DB.TO_STRING</c>).</summary>
    public static string To_String(string? value) => "'" + (value ?? "").Replace("'", "''", StringComparison.Ordinal) + "'";

    /// <summary>Formats a timestamp as an SQL literal (Java's <c>DB.TO_DATE</c>).</summary>
    public static string To_Date(DateTime value, bool dayOnly)
        => "'" + value.ToString(dayOnly ? "yyyy-MM-dd" : "yyyy-MM-dd HH:mm:ss",
            System.Globalization.CultureInfo.InvariantCulture) + "'";

    /// <summary>Quotes and truncates a string as an SQL literal (Java's <c>DB.TO_STRING(String,int)</c>).</summary>
    public static string To_String(string? value, int maxLength)
        => To_String(value is not null && value.Length > maxLength ? value[..maxLength] : value);

    /// <summary>Returns a single timestamp value, or <see langword="null"/>.</summary>
    public static DateTime? GetSQLValueTS(string? trxName, string sql)
        => GetSQLValueTS(trxName, sql, null);

    /// <summary>Returns a single timestamp value, or <see langword="null"/>.</summary>
    public static DateTime? GetSQLValueTS(string? trxName, string sql, object?[]? parameters)
    {
        using var command = PrepareStatement(sql, parameters, trxName);
        var result = command.ExecuteScalar();
        return result is null or DBNull ? null : Convert.ToDateTime(result, System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>The current time from the database.</summary>
    /// <remarks>
    /// Java sends <c>SELECT getdate() FROM DUAL</c> (Oracle syntax); the port uses the standard
    /// <c>CURRENT_TIMESTAMP</c>, which works on PostgreSQL and SQLite.
    /// </remarks>
    public static DateTime? GetCurrentTimeFromDatabase()
        => GetSQLValueTS(null, "SELECT CURRENT_TIMESTAMP");

    /// <summary>Creates <c>T_Selection</c> rows for a process instance.</summary>
    public static int CreateT_Selection(int adPInstanceId, IList<int>? ids, string? trxName)
    {
        if (ids is null || ids.Count == 0)
        {
            return 0;
        }

        var count = 0;
        foreach (var id in ids)
        {
            count += ExecuteUpdate(
                "INSERT INTO T_Selection (AD_PInstance_ID, T_Selection_ID) VALUES (?,?)",
                new object?[] { adPInstanceId, id }, trxName);
        }

        return count;
    }

    /// <summary>Creates <c>T_Selection_Browse</c> rows (column/value pairs) for a process instance.</summary>
    public static int CreateT_Selection_Browse(int adPInstanceId,
        IDictionary<int, Dictionary<string, object?>>? selection, string? trxName)
    {
        if (selection is null || selection.Count == 0)
        {
            return 0;
        }

        var count = 0;
        foreach (var (recordId, values) in selection)
        {
            foreach (var (columnName, value) in values)
            {
                count += ExecuteUpdate(
                    "INSERT INTO T_Selection_Browse (AD_PInstance_ID, T_Selection_ID, ColumnName, Value) VALUES (?,?,?,?)",
                    new object?[] { adPInstanceId, recordId, columnName, value?.ToString() }, trxName);
            }
        }

        return count;
    }

    /// <summary>Quotes a timestamp as an SQL date literal (day precision), Java's <c>DB.TO_DATE(Timestamp)</c>.</summary>
    public static string To_Date(DateTime value) => To_Date(value, true);

    /// <summary>Returns the (id, name) pairs of a two-column query (Java's <c>DB.getKeyNamePairs</c>).</summary>
    public static KeyNamePair[] GetKeyNamePairs(string sql, bool firstOnly = false, params object?[]? parameters)
    {
        var list = new List<KeyNamePair>();
        using var statement = PrepareStatement(sql, parameters, null);
        using var reader = statement.ExecuteReader();
        while (reader.Read())
        {
            var id = reader.IsDBNull(0) ? 0 : reader.GetInt32(0);
            var name = reader.IsDBNull(1) ? null : reader.GetString(1);
            list.Add(new KeyNamePair(id, name ?? ""));
            if (firstOnly)
            {
                break;
            }
        }

        return [.. list];
    }

    /// <summary>The integer values of the first column of a query (Java's <c>DB.getIDsEx</c>).</summary>
    public static int[] GetIDsEx(string? trxName, string sql, params object?[] parameters)
    {
        var ids = new List<int>();
        using var statement = PrepareStatement(sql, parameters, trxName);
        using var reader = statement.ExecuteReader();
        while (reader.Read())
        {
            if (!reader.IsDBNull(0))
            {
                ids.Add(reader.GetInt32(0));
            }
        }

        return [.. ids];
    }
}
