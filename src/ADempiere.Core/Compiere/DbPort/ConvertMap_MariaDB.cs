namespace Compiere.DbPort;

/// <summary>
/// Oracle-to-MariaDB SQL conversion map.
/// Port of <c>org.compiere.dbPort.ConvertMap_MariaDB</c>.
/// </summary>
public static class ConvertMap_MariaDB
{
    private static SortedDictionary<string, string>? s_mariaDB;

    /// <summary>The pattern/replacement map for MariaDB.</summary>
    public static SortedDictionary<string, string> GetConvertMap()
    {
        if (s_mariaDB is null || s_mariaDB.Count == 0)
        {
            InitConvertMap();
        }

        return s_mariaDB!;
    }

    /// <summary>Initialises the map.</summary>
    private static void InitConvertMap()
    {
        s_mariaDB = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["\\bNUMBER[^\\(]\\b"] = "DECIMAL(22, 10) ",
            ["\\bNUMBER[\\s]?\\("] = "DECIMAL(",
            ["\\bVARCHAR2\\b"] = "VARCHAR",
            ["\\bNVARCHAR2\\b"] = "VARCHAR",
            ["\\bNCHAR\\b"] = "CHAR",
            ["\\bCLOB\\b"] = "TEXT",
            ["\\bLIMIT\\b"] = "`limit`",
            ["\\bSEPARATOR\\b"] = "`separator`",
            ["\\bUNDO\\b"] = "`undo`",
            ["\\bLINES\\b"] = "`lines`",
            ["\\bCACHE\\b"] = "",
            ["\\bUSING INDEX\\b"] = "",
            ["\\bTABLESPACE\\s\\w+\\b"] = "",
            ["\\bSTORAGE\\([\\w\\s]+\\)"] = "",
            ["\\bBITMAP INDEX\\b"] = "INDEX",
            ["\\bSYSDATE\\b"] = "SysDate()",
            ["\\bUSER\\b"] = "user()",
            ["\\bDUMP\\b"] = "MD5",
            ["END CASE"] = "END",
            ["\\bgetDate\\b\\(\\)"] = "CURRENT_TIMESTAMP",
            ["\\bNVL\\b"] = "COALESCE",
            ["\\bTO_DATE\\b"] = "TO_DATE",
            ["\\bDBMS_OUTPUT.PUT_LINE\\b"] = "",
            ["\\bTO_NCHAR\\b"] = "",
            ["\\bGLOBAL TEMPORARY\\b"] = "TEMPORARY",
            ["\\bON COMMIT DELETE ROWS\\b"] = "",
            ["\\bON COMMIT PRESERVE ROWS\\b"] = "",
            ["\\bCASCADE CONSTRAINTS\\b"] = "",
            ["\\sFROM\\s+DUAL\\b"] = "",
            ["\\bELSIF\\b"] = "ELSEIF",
            ["\\bREC \\b"] = "AS REC ",
            ["\\bSTART WITH\\b"] = "START",
            ["\\bINCREMENT BY\\b"] = "INCREMENT"
        };
    }
}
