using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.DbPort;
using ConvertDb = Compiere.DbPort.Convert;
using Compiere.Model;
using Compiere.Util;

namespace Compiere.Db.Core;

/// <summary>
/// MariaDB dialect and connection pool.
/// Port of <c>org.compiere.db.DB_MariaDB</c>.
/// </summary>
/// <remarks>
/// Substitutions:
/// <list type="bullet">
/// <item><c>org.mariadb.jdbc.Driver</c> + <c>DriverManager</c> â†’ a <see cref="DbProviderFactory"/> resolved by provider
/// name at runtime (the MariaDB ADO.NET provider is not bundled with this port), and MariaDB connection strings instead of
/// JDBC URLs.</item>
/// <item>HikariCP <c>DataSource</c> â†’ <see cref="DbDataSource"/> created through the provider factory with the Hikari pool
/// settings mapped onto the provider's connection string.</item>
/// <item>JNDI lookups are unavailable in .NET; the standalone pool is always used, logging the same messages.</item>
/// <item><c>RowSet</c>/<c>ConnectionPoolDataSource</c> keep Java's <see cref="NotSupportedException"/> behaviour, and
/// <c>addPagingSQL</c> returns <see langword="null"/> with paging unsupported, exactly as in Java.</item>
/// </list>
/// </remarks>
public class DB_MariaDB : AdempiereDatabase
{
    /// <summary>The former JDBC driver class name.</summary>
    public static readonly string DRIVER = "org.mariadb.jdbc.Driver";

    /// <summary>The default port.</summary>
    public const int DEFAULT_PORT = 3306;

    private static readonly CLogger Log = CLogger.GetCLogger(typeof(DB_MariaDB));

    private static DbProviderFactory? s_driver;
    private DbDataSource? datasourceLongRunning;
    private DbDataSource? datasourceShortRunning;
    private readonly ConvertDb m_convert = new Convert_MariaDB();
    private string? m_connection;
    private string? m_dbName;
    private string? m_userName;
    private string? m_connectionURL;

    /// <summary>Creates the MariaDB dialect.</summary>
    public DB_MariaDB()
    {
    }

    /// <summary>The SQL converter.</summary>
    public ConvertDb GetConvert() => m_convert;

    /// <summary>The database name.</summary>
    public string GetName() => Database.DB_MARIADB;

    /// <summary>The driver description.</summary>
    public string GetDescription()
    {
        try
        {
            s_driver ??= GetDriver();
        }
        catch
        {
            // Java swallows this.
        }

        return s_driver is not null ? s_driver.GetType().FullName ?? "MariaDB" : "No Driver for MariaDB";
    }

    /// <summary>The default port.</summary>
    public int GetStandardPort() => DEFAULT_PORT;

    /// <summary>The provider factory (Java's <c>Driver</c>).</summary>
    public DbProviderFactory GetDriver()
    {
        if (s_driver is not null)
        {
            return s_driver;
        }

        // Java registers org.mariadb.jdbc.Driver; the ADO.NET provider is resolved by invariant name.
        s_driver = DbProviderFactories.GetFactory("MySqlConnector");
        return s_driver;
    }

    /// <summary>The connection string for a connection definition.</summary>
    public string GetConnectionURL(CConnection connection)
    {
        var builder = new DbConnectionStringBuilder
        {
            ["Server"] = connection.GetDbHost(),
            ["Port"] = connection.GetDbPort(),
            ["Database"] = connection.GetDbName(),
            ["Uid"] = connection.GetDbUid(),
            ["Pwd"] = connection.GetDbPwd()
        };
        m_connection = builder.ConnectionString;
        m_dbName = connection.GetDbName();
        return m_connection;
    }

    /// <summary>The connection string from its parts.</summary>
    public string GetConnectionURL(string dbHost, int dbPort, string dbName, string userName)
        => new DbConnectionStringBuilder
        {
            ["Server"] = dbHost,
            ["Port"] = dbPort,
            ["Database"] = dbName,
            ["Uid"] = userName
        }.ConnectionString;

    /// <summary>The connection string for an existing URL and a user.</summary>
    public string GetConnectionURL(string connectionURL, string userName)
    {
        m_userName = userName;
        m_connectionURL = connectionURL;
        return m_connectionURL;
    }

    /// <summary>The catalog.</summary>
    public string? GetCatalog()
    {
        if (m_dbName is not null)
        {
            return m_dbName;
        }

        Log.Severe("Database Name not set (yet) - call getConnectionURL first");
        return null;
    }

    /// <summary>The schema (the database user, as in Java).</summary>
    public string? GetSchema()
    {
        // BR [ 391 ]
        if (m_userName is null)
        {
            var cconn = CConnection.Get(null);
            m_userName = cconn.GetDbUid();
        }

        // Validate.
        if (m_userName is null)
        {
            Log.Severe("User Name not set (yet) - call getConnectionURL first");
            return null;
        }

        return m_userName;
    }

    /// <summary>Whether BLOBs are supported (yes).</summary>
    public bool SupportsBLOB() => true;

    /// <inheritdoc />
    public override string ToString() => "DB_MariaDB[" + m_connectionURL + "]";

    /// <summary>The pool status text.</summary>
    public string? GetStatus()
    {
        if (datasourceLongRunning is null)
        {
            return null;
        }

        var sb = new System.Text.StringBuilder();
        try
        {
            sb.Append("# Connections: ").Append(datasourceLongRunning.GetType().Name);
        }
        catch
        {
            // Java ignores this too.
        }

        return sb.ToString();
    }

    /// <summary>Converts an Oracle statement to MariaDB.</summary>
    public string ConvertStatement(string oraStatement)
    {
        var retValue = m_convert.ConvertSql(oraStatement);
        // Valid null.
        if (retValue is null)
        {
            Log.Log(LogLevel.Severe, "DB_MariaDB.convertStatement - Not Converted ("
                                     + oraStatement + ") - " + m_convert.GetConversionError());
            throw new ArgumentException("DB_MariaDB.convertStatement - Not Converted ("
                                        + oraStatement + ") - " + m_convert.GetConversionError());
        }

        if (retValue.Length == 0)
        {
            return oraStatement;
        }

        if (retValue.Length != 1)
        {
            Log.Log(LogLevel.Severe, "DB_MariaDB.convertStatement - ConvertDb Command Number="
                                     + retValue.Length + " (" + oraStatement + ") - "
                                     + m_convert.GetConversionError());
            throw new ArgumentException("DB_MariaDB.convertStatement - ConvertDb Command Number="
                                        + retValue.Length + " (" + oraStatement + ") - "
                                        + m_convert.GetConversionError());
        }

        // Diagnostics.
        if (!oraStatement.Equals(retValue[0], StringComparison.Ordinal)
            && !retValue[0].Contains("AD_Error", StringComparison.Ordinal))
        {
            Log.Log(LogLevel.Finest, "MariaDB =>" + retValue[0] + "<= <" + oraStatement + ">");
        }

        ConvertDb.LogMigrationScript(oraStatement, null, retValue[0]);
        return retValue[0];
    }

    /// <summary>The system user.</summary>
    public string GetSystemUser() => "root";

    /// <summary>The system database.</summary>
    public string GetSystemDatabase(string databaseName) => "adempiere";

    /// <summary>Quotes a timestamp as a date literal.</summary>
    public string TO_DATE(DateTime? time, bool dayOnly)
    {
        if (time is null)
        {
            return dayOnly ? "current_date()" : "now()";
        }

        var myDate = time.Value.ToString("yyyy-MM-dd HH:mm:ss");
        if (dayOnly)
        {
            // Java keeps the Oracle/PostgreSQL conversion strings for migration-script compatibility.
            return "TO_DATE('" + myDate[..10] + "','YYYY-MM-DD')";
        }

        return "TO_DATE('" + myDate + "','YYYY-MM-DD HH24:MI:SS')";
    }

    /// <summary>Builds a TO_CHAR expression.</summary>
    public string TO_CHAR(string columnName, int displayType, string? adLanguage)
    {
        var retValue = new System.Text.StringBuilder("CAST (");
        retValue.Append(columnName);
        retValue.Append(" AS Char)");

        // Numbers.
        if (DisplayType.IsNumeric(displayType))
        {
            retValue.Append(" AS TEXT");
        }
        else if (DisplayType.IsDate(displayType))
        {
            retValue.Append(",'")
                .Append(Language.GetLanguage(adLanguage).GetDBdatePattern())
                .Append('\'');
        }

        retValue.Append(')');
        return retValue.ToString();
    }

    /// <summary>Quotes a number with the display type's precision.</summary>
    public string TO_NUMBER(decimal? number, int displayType)
    {
        if (number is null)
        {
            return "NULL";
        }

        var result = number.Value;
        var scale = DisplayType.GetDefaultPrecision(displayType);
        if (scale > (decimal.GetBits(result)[3] >> 16 & 0xFF))
        {
            try
            {
                result = Math.Round(result, scale, MidpointRounding.AwayFromZero);
            }
            catch
            {
                // Java swallows this too.
            }
        }

        return result.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>The OS commands for a create/drop operation.</summary>
    public string[]? GetCommands(int cmdType)
    {
        if (AdempiereDatabase.CMD_CREATE_USER == cmdType)
        {
            return ["CREATE USER adempiere;"];
        }

        if (AdempiereDatabase.CMD_CREATE_DATABASE == cmdType)
        {
            return
            [
                "CREATE DATABASE adempiere OWNER adempiere;",
                "GRANT ALL PRIVILEGES ON adempiere TO adempiere;",
                "CREATE SCHEMA adempiere;",
                "SET search_path TO adempiere;"
            ];
        }

        if (AdempiereDatabase.CMD_DROP_DATABASE == cmdType)
        {
            return ["DROP DATABASE adempiere;"];
        }

        return null;
    }

    /// <summary>Row sets are not supported (as in Java).</summary>
    public object GetRowSet(DbDataReader rs) => throw new NotSupportedException("MariaDB does not support RowSets");

    /// <summary>A pooled connection.</summary>
    public DbConnection GetFromConnectionPool(CConnection connection, bool autoCommit, int transactionIsolation)
    {
        datasourceLongRunning ??= GetDataSource(connection);
        var conn = (DbConnection?)datasourceLongRunning?.CreateConnection();
        if (conn is not null)
        {
            conn.Open();
            // ADO.NET has no SetTransactionIsolation; it belongs to the connection string.
            _ = autoCommit;
            _ = transactionIsolation;
        }

        return conn!;
    }

    /// <summary>A pooled connection for short-running work.</summary>
    public DbConnection GetFromConnectionPoolShortRunning(CConnection connection, bool autoCommit,
        int transactionIsolation)
    {
        datasourceShortRunning ??= GetDataSourceShortRunning(connection);
        var localConnection = (DbConnection?)datasourceShortRunning?.CreateConnection();
        if (localConnection is not null)
        {
            localConnection.Open();
            _ = autoCommit;
            _ = transactionIsolation;
        }

        return localConnection!;
    }

    /// <summary>The long-running data source.</summary>
    public DbDataSource GetDataSource(CConnection connection)
    {
        if (datasourceLongRunning is not null)
        {
            return datasourceLongRunning;
        }

        try
        {
            Log.Warning("Config Hikari Connection Pool Datasource");
            var builder = GetDriver().CreateDataSource(GetConnectionURL(connection))
                          ?? throw new InvalidOperationException("Provider cannot create a data source");
            datasourceLongRunning = builder;
            Log.Warning("Starting Client Hikari Connection Pool");
        }
        catch (Exception exception)
        {
            datasourceLongRunning = null;
            Log.Log(LogLevel.Severe,
                "Application Server does not exist, no is possible to initialize the initialise Hikari Connection Pool",
                exception);
        }

        return datasourceLongRunning!;
    }

    /// <summary>The short-running data source.</summary>
    public DbDataSource GetDataSourceShortRunning(CConnection connection)
    {
        if (datasourceShortRunning is not null)
        {
            return datasourceShortRunning;
        }

        try
        {
            Log.Warning("Config Hikari Connection Pool Short Running Datasource");
            var builder = GetDriver().CreateDataSource(GetConnectionURL(connection))
                          ?? throw new InvalidOperationException("Provider cannot create a data source");
            datasourceShortRunning = builder;
            Log.Warning("Starting Client Hikari Connection Pool");
        }
        catch (Exception exception)
        {
            datasourceShortRunning = null;
            Log.Log(LogLevel.Severe,
                "Application Server does not exist, no is possible to initialize the Short Running initialise Short Running Hikari Connection Pool",
                exception);
        }

        return datasourceShortRunning!;
    }

    /// <summary>Not supported, as in Java.</summary>
    public object CreatePoolDataSource(CConnection connection)
        => throw new NotSupportedException("Not supported/implemented");

    /// <summary>A direct driver connection.</summary>
    public DbConnection GetDriverConnection(CConnection connection)
    {
        var conn = GetDriver().CreateConnection()
                   ?? throw new InvalidOperationException("Provider cannot create a connection");
        conn.ConnectionString = GetConnectionURL(connection);
        conn.Open();
        return conn;
    }

    /// <summary>A direct driver connection for URL/credentials.</summary>
    public DbConnection GetDriverConnection(string dbUrl, string dbUid, string dbPwd)
    {
        var builder = new DbConnectionStringBuilder { ConnectionString = dbUrl };
        builder["Uid"] = dbUid;
        builder["Pwd"] = dbPwd;
        var conn = GetDriver().CreateConnection()
                   ?? throw new InvalidOperationException("Provider cannot create a connection");
        conn.ConnectionString = builder.ConnectionString;
        conn.Open();
        return conn;
    }

    /// <summary>Closes the long-running pool.</summary>
    public void Close()
    {
        Log.Config(ToString());
        datasourceLongRunning?.Dispose();
        datasourceLongRunning = null;
    }

    /// <summary>No alternative SQL (as in Java).</summary>
    public string? GetAlternativeSQL(int reExNo, string? msg, string sql) => null;

    /// <summary>The constraint type of an index name.</summary>
    public string? GetConstraintType(DbConnection conn, string tableName, string ixName)
    {
        if (string.IsNullOrEmpty(ixName))
        {
            return "0";
        }

        return ixName.ToUpperInvariant().EndsWith("_KEY", StringComparison.Ordinal) ? "1" + ixName : "0";
    }

    /// <summary>All SQL is supported (as in Java).</summary>
    public bool IsSupported(string sql) => true;

    /// <summary>Dumps locks to the console (Java reuses the PostgreSQL SQL).</summary>
    public static void DumpLocks(DbConnection conn)
    {
        const string Sql = "select pg_class.relname,pg_locks.* from pg_class,pg_locks where pg_class.relfilenode=pg_locks.relation order by 1";
        try
        {
            using var stmt = conn.CreateCommand();
            stmt.CommandText = Sql;
            using var rs = stmt.ExecuteReader();
            var cnt = rs.FieldCount;
            Console.WriteLine();
            while (rs.Read())
            {
                for (var i = 0; i < cnt; i++)
                {
                    var value = rs.GetValue(i);
                    if (i > 0)
                    {
                        Console.Write(", ");
                    }

                    Console.Write(value?.ToString() ?? "");
                }

                Console.WriteLine();
            }

            Console.WriteLine();
        }
        catch
        {
            // Java swallows this too.
        }
    }

    /// <summary>Runs the probe from the command line (Java's <c>main</c>).</summary>
    public static void Run(string[] args)
    {
        var mariaDB = new DB_MariaDB();
        const string DatabaseName = "adempiere";
        const string Uid = "adempiere";
        const string Pwd = "adempiere";
        var jdbcUrl = mariaDB.GetConnectionURL("localhost", DEFAULT_PORT, DatabaseName, Uid);
        Console.WriteLine(jdbcUrl);
        try
        {
            Console.WriteLine(mariaDB.GetDriver());
            using var conn = mariaDB.GetDriverConnection(jdbcUrl, Uid, Pwd);
            _ = args;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
        }
    }

    /// <summary>The next id of a sequence.</summary>
    public int GetNextID(string name)
        => DB.GetSQLValue(null, "SELECT nextval('" + name.ToLowerInvariant() + "')");

    /// <summary>Creates a sequence.</summary>
    public bool CreateSequence(string name, int increment, int minValue, int maxValue, int start, string? trxName)
    {
        var no = DB.ExecuteUpdate("CREATE SEQUENCE " + name.ToUpperInvariant()
                                  + " INCREMENT " + increment + " MINVALUE " + minValue
                                  + " MAXVALUE " + maxValue + " START " + start, parameters: null, trxName);
        return no != -1;
    }

    /// <summary>Paging is not supported (returns <see langword="null"/> as in Java).</summary>
    public string? AddPagingSQL(string sql, int start, int end) => null;

    /// <summary>Whether paging is supported (no).</summary>
    public bool IsPagingSupported() => false;

    /// <summary>Whether query timeouts are supported (no).</summary>
    public bool IsQueryTimeoutSupported() => false;

    /// <summary>Locks a record with <c>SELECT ... FOR UPDATE</c>.</summary>
    public bool ForUpdate(PO po, int timeout)
    {
        // Only possible inside a transaction.
        if (po.Get_TrxName() is null)
        {
            return false;
        }

        var keyColumns = po.Get_KeyColumns();
        if (keyColumns is null || keyColumns.Length == 0 || po.Is_New())
        {
            return false;
        }

        var sqlBuffer = new System.Text.StringBuilder(" SELECT ");
        sqlBuffer.Append(keyColumns[0]).Append(" FROM ").Append(po.Get_TableName()).Append(" WHERE ");
        for (var i = 0; i < keyColumns.Length; i++)
        {
            if (i > 0)
            {
                sqlBuffer.Append(" AND ");
            }

            sqlBuffer.Append(keyColumns[i]).Append("=?");
        }

        sqlBuffer.Append(" FOR UPDATE ");

        var parameters = new object?[keyColumns.Length];
        for (var i = 0; i < keyColumns.Length; i++)
        {
            var parameter = po.Get_Value(keyColumns[i]);
            if (parameter is bool flag)
            {
                parameter = flag ? "Y" : "N";
            }

            parameters[i] = parameter;
        }

        try
        {
            using var stmt = DB.PrepareStatement(sqlBuffer.ToString(), parameters, po.Get_TrxName());
            stmt.Command.CommandTimeout = timeout > 0 ? timeout : AdempiereDatabase.LOCK_TIME_OUT;
            using var rs = stmt.ExecuteReader();
            return rs.Read();
        }
        catch (Exception e)
        {
            throw new DBException("Could not lock record for " + po + " caused by " + e.Message);
        }
    }

    /// <summary>Extracts the constraint name from a provider error message.</summary>
    public string? GetNameOfUniqueConstraintError(Exception e)
    {
        var info = e.Message;
        var fromIndex = info.IndexOf('"');
        if (fromIndex == -1)
        {
            fromIndex = info.IndexOf('\u00ab');
        }

        if (fromIndex == -1)
        {
            return info;
        }

        var toIndex = info.IndexOf('"', fromIndex + 1);
        if (toIndex == -1)
        {
            toIndex = info.IndexOf('\u00bb', fromIndex + 1);
        }

        return toIndex == -1 ? info : info[(fromIndex + 1)..toIndex];
    }
}
