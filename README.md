# ADempiere for .NET (C# port)

A line-by-line port of the ADempiere ERP base application from Java to .NET 8 / C# 12.

The port is **partial and in progress**. It targets: **.NET 8**, file-scoped namespaces, nullable enabled, warnings as
errors, and no third-party packages beyond `Npgsql` (runtime) and `Microsoft.Data.Sqlite` (tests only).

## Current status

- **308 hand-ported types** plus **1,114 generated interfaces** and **1,114 generated `X_*` classes**
  (25,981 column members) produced from the live `AD_Table`/`AD_Column` dictionary (PostgreSQL 15, schema `adempiere`).
- **134 behavioural and SQLite integration checks** pass; the solution builds with **0 warnings, 0 errors** under
  `-warnaserror`.
- ~2,270 of 3,401 Java files remain unported. The model foundation (PO, Query, dictionary, address, currency, lookup
  primitives, utilities) is largely ported; `org.compiere.acct`, `.print`, `.wf` and the `MTree`/`CConnection` chains
  are not.

## Ported types (hand-written)

Generated from the source tree, so it always reflects the current state.

| Directory | Files | Types |
| --- | --- | --- |
| `Compiere` | 1 | Adempiere |
| `Compiere\Cm` | 1 | StringUtil |
| `Compiere\Db` | 32 | DBRes, DBRes_ar, DBRes_bg, DBRes_ca, DBRes_da, DBRes_de, DBRes_el, DBRes_es, DBRes_fa, DBRes_fr, DBRes_hr, DBRes_hu, DBRes_in, DBRes_it, DBRes_ja, DBRes_ms, DBRes_nl, DBRes_no, DBRes_pl, DBRes_pt, DBRes_ro, DBRes_ru, DBRes_sl, DBRes_sr, DBRes_sv, DBRes_th, DBRes_vi, DBRes_zh, DBRes_zh_CN, IDbRes, JDBCInfo, SecurityPrincipal |
| `Compiere\DbPort` | 10 | Convert, Convert_MariaDB, Convert_MySQL, Convert_Oracle, Convert_PostgreSQL, Convert_SQL92, ConvertMap_MariaDB, ConvertMap_MySQL, ConvertMap_PostgreSQL, Join |
| `Compiere\Model` | 139 | AccessSqlParser, MAccessLog, MAccessProfile, MAcctProcessorLog, MAcctSchemaGL, MADAppSupportPara, MADAttachmentReference, MADFieldCondition, MADSetupLog, MAging, MAlertProcessorLog, MAttachmentNote, MAttributeInstance, MAttributeUse, MAttributeValue, MBank, MBlackListCheque, MBPartnerProduct, MChangeLog, MChangeNotice, MClick, MClient, MClientShare, MColumn, MColumnAccess, MCommissionLine, MConversionType, MCounterCount, MCountry, MCStageElement, MCurrency, MDiscountSchemaLine, MDistributionRunDetail, MDocBaseType, MDocumentStatus, MElement, MEMailConfig, MEntityType, MEXPProcessor, MEXPProcessorParameter, MFactReconciliation, MFormAccess, MFreight, MFreightCategory, MGroup, MImpFormatRow, MIMPProcessorLog, MIMPProcessorParameter, MIndex, MInfoColumn, MInfoWindow, MInvoiceBatchLine, MKCategory, MLanguage, MLdapAccess, MLdapProcessorLog, MLocation, MMailMsg, MMediaDeploy, MMessage, MNonBusinessDay, MOrg, MOrgInfo, MPaymentValidate, MPreference, MPrintGraph, MPrivateAccess, MProcessAccess, MProductDownload, MProductGroup, MProductionPlan, MProjectClass, MProjectProcessorChange, MProjectTypeTask, MPromotion, MPromotionDistribution, MPromotionGroup, MPromotionGroupLine, MPromotionLine, MPromotionPreCondition, MPromotionReward, MQualityTestResult, MQuery, MRecordAccess, MRecurringRun, MRefList, MRefTable, MRegion, MReplenish, MReplicationDocument, MReplicationLog, MReplicationOrgAccess, MReplicationRoleAccess, MReportView, MRequestCategoryUpdates, MRequestGroupUpdates, MRequestIssueKnown, MRequestIssueRecommendation, MRequestIssueStatus, MRequestProcessorLog, MRequestProcessorRoute, MRequestTypeUpdates, MRequestUpdates, MResolution, MResourceAssignment, MRevenueRecognition, MRfQTopicSubscriberOnly, MRNoticeTemplateEvent, MRoleMenu, MSchedulerLog, MSchedulerRecipient, MSequence, MSerNoCtl, MShipper, MStandardRequest, MStandardResponse, MSysConfig, MTable, MTableAccess, MTaxDeclarationAcct, MTaxDeclarationLine, MTaxPostal, MTest, MTreeFavoriteNode, MUserRoles, MValRule, MWebMenu, MWebProperties, MWindowAccess, MWorkflowAccess, MWorkflowProcessorLog, PO, PO_Record, POInfo, POInfoColumn, POResultSet, PropertiesWrapper, Query, TranslationTable |
| `Compiere\Print` | 2 | PrintDataFunction, PrintDataGroup |
| `Compiere\Process` | 4 | DocAction, MPInstanceLog, ProcessInfoParameter, StateEngine |
| `Compiere\Tools` | 1 | FileUtil |
| `Compiere\Util` | 73 | AdempierePostgresConfiguration, AmtInWords, AmtInWords_BG, AmtInWords_CA, AmtInWords_EN, AmtInWords_ES, AmtInWords_FA, AmtInWords_FR, AmtInWords_HR, AmtInWords_HU, AmtInWords_IN, AmtInWords_IT, AmtInWords_MS, AmtInWords_PL, AmtInWords_PT, AmtInWords_SR, AmtInWords_TH, AmtInWords_VI, CacheInterface, CacheMgt, CCache, CLogger, CLogMgt, ComponentOrientation, ConnectionProvider, DB, DbProviderKind, DecimalFormat, DeleteEntitiesModel, DependentRecordAccess, DisplayType, Env, Evaluatee, Evaluatee2, Evaluator, FontSpec, HashcodeBuilder, IConnectionProvider, Ini, IVetoableChangeListener, JavaStringTokenizer, JdbcRead, KeyNamePair, Language, LogLevel, MediaSize, MimeType, MPrintColor, MPrintFont, Msg, MSort, NamePair, PropertyChangeEvent, PropertyVetoException, ResultSetIterable, Secure, SecureEngine, SecureInterface, SimpleDateFormat, SqlParameterBinder, SqlStatement, struct, Trace, TransactionConnection, Trx, TrxRunnable, Util, ValueNamePair, ZipEntryInfo |
| `Exceptions` | 4 | AdempiereException, DBException, ValueChangeEvent, ValueChangeListener |
| `Pipo\Exceptions` | 2 | DatabaseAccessException, POSaveFailedException |
| `Util` | 23 | AbstractBatchImport, Accessor, Check, ConsoleLoggable, DateUtil, DefaultServiceNamePolicy, EmptyIterator, GenericBatchImport, IEmptyAware, ILoggable, IMultitonService, IService, IServiceNameAutoDetectPolicy, ISingletonService, MeasureInterface, MessageFormatCompat, NullLoggable, Services, ServiceTypeLoader, StringUtils, TypedAccessor, UnitTestServiceNamePolicy, WeakList |
| `Util\Api` | 1 | IMsgBL |
| `Util\Api\Impl` | 1 | PlainMsgBL |
| `Util\Exceptions` | 1 | ServicesException |

## Layout

```
csharp/
  ADempiere.sln
  src/ADempiere.Core/                 the port
    Compiere/Util/                    org.compiere.util
    Compiere/Model/                   org.compiere.model
    Compiere/Process/                 org.compiere.process
    Compiere/DbPort/                  org.compiere.dbPort
    Compiere/Db/                      org.compiere.db
    Compiere/Cm/, Compiere/Tools/     org.compiere.cm, org.compiere.tools
    Domains/Models/                   1,114 generated I_* / X_* classes
  tests/ADempiere.Core.Checks/        offline check runner (SQLite in-memory fixtures)
  samples/ADempiere.PostgresSmoke/    read-only verification against the live PostgreSQL dictionary
  tools/ADempiere.DomainGenerator/    generates I_*/X_* from AD_Table/AD_Column
```

## Build and verify

```
cd csharp
dotnet build ADempiere.sln -c Release -warnaserror
dotnet run --project tests/ADempiere.Core.Checks -c Release
```

The checks are offline: they build self-describing `AD_Table`/`AD_Column`/`AD_Element` fixtures in `Microsoft.Data.Sqlite`
in-memory databases. Nothing writes to the live database; the `PostgresSmoke` sample is read-only.

Live connection is configured through environment variables (never committed):

```
ADEMPIERE_DB_HOST, ADEMPIERE_DB_PORT, ADEMPIERE_DB_NAME, ADEMPIERE_DB_USER, ADEMPIERE_DB_PASSWORD
```

## Conventions

- Java namespace `org.compiere.model` → `Compiere.Model`; `org.adempiere.*` → `Adempiere.*`;
  `org.compiere.util` → `Compiere.Util`; generated models → `Adempiere.Core.Domains.Models`.
- `BigDecimal` → `decimal?`, `Timestamp` → `DateTime?`, `Properties ctx` → `IDictionary<string, object?>`,
  `getX()` → a property or `GetX()`, `Iterator` → `IEnumerator`, `RuntimeException` → `Exception`.
- Java semantics are preserved deliberately, including quirks: JDBC NULL coercion, `string.CompareOrdinal`,
  flag columns compared as `"Y"`/`"N"`, `MessageFormat` behaviour, and `.properties` parsing.
- A class is only listed as ported when it is complete; members that need an unported dependency are not stubbed.

## Notable deviations from Java

1. **`PO` deletes/inserts are parameterised** through `Npgsql`/SQLite rather than built as literal SQL strings.
2. **`PO.delete`** does not call `ModelValidationEngine`, `MSession` migration logging or write change-log rows — those
   classes are not ported. Cascade deletion and restrict checks (`PO_Record`) are implemented.
3. **`PO.get_Translation`** is implemented; `_Trl` lookups fall back to the base value when no row exists.
4. **`MTable`/`MColumn`** are substantial but not complete: `getColumns`, identity, flags, display types and cached
   lookups exist; DDL generation and `syncDatabase` are not ported (they need `AdempiereDatabase`/`CConnection`).
5. **`MClient`** covers the cache, `get`/`getAll`, language and locale resolution; client creation and mail are pending.
6. **Version/UUID columns** are typed as `string` because the dictionary stores them as text.
7. **Test-harness `main()` methods** are not ported when they call `Adempiere.startup`.
8. **Non-ASCII text**: several Java sources are UTF-8 bytes mis-decoded as Latin-1 (`MilhÃ£o`); the port uses the correct
   characters where the original encoding could be recovered.
9. **`DB_PostgreSQL.NATIVE_MARKER`** is declared locally in `Convert_PostgreSQL` until `DB_PostgreSQL` is ported.
11. **`java.awt` substitution**: `MPrintColor`/`MPrintFont` expose `Rgb` and `FontSpec` (immutable value types) instead of `java.awt.Color`/`Font`, because .NET has no base-framework equivalents on non-Windows targets; the stored code/hex and `family-STYLE-size` encodings are unchanged.
10. **`CConnection`, `DB_*` and the `Statement*Proxy` classes are not ported**: they depend on Swing (`JOptionPane`),
    JNDI, `javax.sql.DataSource` and the application-server abstraction (`ASFactory`, `Server`), so a faithful port
    needs those layers or an explicit substitution decision.

## Deviations and gaps (extracted from the code remarks)

Each entry comes from the `<remarks>` of the ported type, so this list tracks the code.

- **Adempiere**: The Java class also boots the application (connection, client, system, workflows, archive engines), which depends on CConnection, MClient, MSystem, Login, Ini and the model layer. Only the members ...
- **JDBCInfo**: Deviation: Java reads java.sql.DatabaseMetaData; the port uses and the connection's own properties, which is the ADO.NET equivalent. Java's main (a developer tool that calls Adempiere.startup) is n...
- **Convert**: Deviation: logMigrationScript logs the Oracle statement and any supplied dialect statement; when the PostgreSQL/MySQL statement is not supplied it is left unlogged, because Convert_PostgreSQL and C...
- **MClient**: Ported: the cache and get/getAll lookups, both constructors, the language fallback and getLanguage/getLocale. Not ported: client creation/initialisation (trees, client info, mail, roles), isMultiLi...
- **MColumn**: Java's generated X_AD_Column supplies the typed getters; here they read the value layer directly. Not ported yet: the DDL/synchronisation helpers, default-value evaluation, reference/lookup creatio...
- **MCountry**: Ported: the whole country cache and its default resolution (get by ID and by ISO code, getDefault, getCountries), both constructors, the display-sequence fallbacks and compare. Not ported: getTrlNa...
- **MLanguage**: Ported: both constructors, get by and by code, getWithLanguage, getMaintainLanguage, getLocale, getDateFormat and toString. maintain(ctx) / maintain(boolean) are ported through ; the private constr...
- **MLocation**: Complete except the account-description refresh inside afterSave, which calls MAccount.updateValueDescription; that class is not ported yet, so the branch is marked rather than faked. Everything el...
- **MOrg**: Ported: the cache, getOfClient, get, both constructors, and getLinkedC_BPartner_ID. Not ported, because the classes they need do not exist yet: getInfo (MOrgInfo) and afterSave (MOrgInfo, MRoleOrgA...
- **MQuery**: Deviation: Java formats string/date values with the database-specific DB.TO_STRING/DB.TO_DATE; those adapters are not ported yet, so the port emits standard SQL quoted literals here (single quotes ...
- **MSequence**: The instance side (the PO-derived AD_Sequence row and createTableSequence) is not ported yet. Deliberately not ported from the static path: the centralized-ID HTTP fetch (DICTIONARY_ID_USE_CENTRALI...
- **MSysConfig**: Java's class extends the generated X_AD_SysConfig (a PO), so the instance side (constructors, get via Query) is not ported yet. The static value API — which is what the rest of ADempiere uses, incl...
- **MTable**: Java's generated X_AD_Table supplies the typed getters; here they read the value layer directly. Not ported yet: getColumns/getColumn (need MColumn), createQuery (needs Query), the persistence-clas...
- **MTable**: Deviation: Java resolves classes through the EntityType model packages and its special-name list; the port looks up the generated X_&lt;Table&gt; class and the hand-ported M&lt;Table&gt; class in t...
- **PO**: This slice covers the value layer and single-key loading: constructors, get_Value/set_Value, change tracking, column helpers and load by key. Not ported yet (each needs classes that do not exist): ...
- **PO**: Deviation: Java reads CURRENT_TIMESTAMP from the database and stores it as a BigDecimal of epoch/nanos; the port stores a (what the timestamp column expects).
- **POInfo**: Java builds its column list and then appends every physical column discovered through JDBC DatabaseMetaData.getColumns. Reading the Java code shows those extra columns are consumed in exactly one p...
- **Query**: Ported: the constructors, SetParameters, SetOrderBy, SetLimit, SetOnlyActiveRecords, SetClient_ID, and List&lt;T&gt;/First&lt;T&gt;/Count/Exists. Not ported: the access/role filter (setApplyAccessF...
- **DocAction**: Deviation: Java's createPDF returns a java.io.File; the port returns the PDF file path.
- **FileUtil**: Java's main (a developer harness with hard-coded paths) is not ported.
- **AmtInWords_HR**: Deviation: Java's BigDecimal supports the googol (10^100) boundary; is limited to ±7.9e28, so the googol checks are not reproduced and amounts beyond the decimal range cannot be passed in. Java's m...
- **AmtInWords_TH**: The word tables live in the generated partial file. Java's main is not ported.
- **AmtInWords_VI**: The word tables live in the generated partial file. Java's main is not ported.
- **CCache**: Deviations from Java: The Java class extends HashMap; the port exposes the same operations as methods (, , , ) over an internal map, guarded by a lock. Expiry is checked on access (as in Java) rath...
- **CLogger**: Deviations from Java: The Java class extends java.util.logging.Logger; here the level gate is and the output hook is (falling back to ). Saved errors/warnings/infos are kept in under the same keys ...
- **Env**: The remaining ~1,700 lines of the Java class resolve roles, clients, users, lookups and window/tab context and therefore depend on org.compiere.model, which is a later slice. Java keeps the context...
- **IConnectionProvider**: The Java CConnection additionally manages a connection pool, the Ini settings and (for the application server) the remote connection. Those parts are not ported yet; a provider implementation can d...
- **Ini**: Ported: property load/save, get/set (with encryption in client mode), boolean flags, client mode, and the ADempiere home lookup. Not ported: the JMX/InitialContext lookups of getAdempiereHome, and ...
- **MimeType**: Deviation: Java falls back to Files.probeContentType when the extension is not in the table; .NET has no equivalent content probing without an extra package, so the port returns in that case (which...
- **Msg**: The Java class is a singleton that lazily loads AD_Message (or AD_Message_Trl) into a CCache. The port keeps the same structure, the same "fewer than 100 records means failure" guard, the same sepa...
- **Secure**: The cipher is byte-compatible with the Java implementation: DES in ECB mode with PKCS5 padding and the fixed key {100, 25, 28, -122, -26, 94, -3, -26}. That matters because existing ADempiere datab...
- **Util**: Two members are not ported because they depend on the Java UI toolkit and have no meaning outside Swing: printActionInputMap(JComponent) and getIterator(AttributedString, Attribute[]). The test mai...
- **ZipUtil**: Java's class is built on java.util.zip.ZipFile and java.util.jar.JarFile. .NET has no jar/manifest concept, so the members that expose JarFile, JarEntry and Manifest (getJar, getManifest, getJarEnt...
- **Check**: Deviations from the Java original: Class&lt;? extends RuntimeException&gt; becomes ; the default exception class is (the CLR has no RuntimeException) and can be replaced with or . Message formattin...
- **EmptyIterator**: Deviation from Java: the original kept a single Iterator&lt;Object&gt; instance and cast it to Iterator&lt;E&gt;, which is unchecked in Java but impossible in .NET (no covariance from IEnumerator&l...
- **MessageFormatCompat**: Deviation from Java: the format type/style of a placeholder is dropped and the argument is formatted with its own implementation, so {0,number,#,##0.00} renders the raw value rather than applying t...
- **Services**: Deviations from the Java original: The registry is a instead of a plain HashMap, so concurrent lookups are safe. Java's Class&lt;T&gt; parameters become generic parameters or arguments. java.util.l...
- **WeakList**: Deviation from Java: ReferenceQueue does not exist in .NET, so instead of draining a queue the stale entries are expunged on every access (). Behaviour that matters to callers is the same: collecte...

## Verification artifacts

The `PostgresSmoke` sample confirms the live dictionary: PostgreSQL 15, schema `adempiere`, 992 base tables,
1,117 `AD_Table` rows, `AD_Client` = System + GardenWorld, 1,611 `AD_Message` rows, and that `Msg`/`POInfo` resolve
against it.
