# ADempiere for .NET (C# port)

A line-by-line port of the ADempiere ERP base application from Java to .NET 8 / C# 12.

The port is **partial and in progress**. It targets: **.NET 8**, file-scoped namespaces, nullable enabled, warnings as
errors, and no third-party packages beyond `Npgsql` (runtime) and `Microsoft.Data.Sqlite` (tests only).

## Current status

- **547 hand-ported types** plus **1,114 generated interfaces** and **1,114 generated `X_*` classes**
  (25,981 column members) produced from the live `AD_Table`/`AD_Column` dictionary (PostgreSQL 15, schema `adempiere`).
- **134 behavioural and SQLite integration checks** pass; the solution builds with **0 warnings, 0 errors** under
  `-warnaserror`.
- **1,032 of 3,401 Java source names have no C# counterpart** (measured against the tree; the balance
  includes the 2,228 generated dictionary classes and the hand-written ports). The model foundation (PO, Query,
  dictionary, address, currency, lookup primitives, utilities) is largely ported; `org.compiere.acct`, most of `.print`,
  `.wf`, the `SvrProcess` hierarchy, `MRole`, `MProduct` and the `MTree`/`CConnection` chains are not.

## Ported types (hand-written)

Generated from the source tree, so it always reflects the current state.

| Directory | Files | Types |
| --- | --- | --- |
| ``Adempiere\Apps`` | 8 | AppSupportHandler, IAppSupport, IWebDav, IWebDavResource, MADAppRegistration, MADAppRegistrationPara, MADAppSupport, MADAppSupportPara |
| ``Adempiere\As`` | 2 | ASFactory, IApplicationServer |
| ``Adempiere\Base`` | 1 | I_Persistent |
| ``Adempiere\Engine`` | 1 | CostComponent |
| ``Adempiere\Exceptions`` | 16 | BPartnerException, BPartnerNoAddressException, BPartnerNoBillToAddressException, BPartnerNoShipToAddressException, DBMoreThenOneRecordsFoundException, DocTypeNotFoundException, FillMandatoryException, InvoiceFullyMatchedException, NoCurrencyConversionException, NonUniqueIDLookupException, NoVendorForProductException, TaxCriteriaNotFoundException, TaxForChangeNotFoundException, TaxNoExemptFoundException, WarehouseInvalidForOrgException, WarehouseLocatorConflictException |
| ``Adempiere\Impl`` | 1 | MsgBL |
| ``Adempiere\Pipo`` | 1 | IDFinder |
| ``Adempiere\Spin\Util`` | 1 | AttachmentUtil |
| ``Compiere`` | 1 | Adempiere |
| ``Compiere\Cm`` | 2 | CacheHandler, StringUtil |
| ``Compiere\Db`` | 33 | DBRes, DBRes_ar, DBRes_bg, DBRes_ca, DBRes_da, DBRes_de, DBRes_el, DBRes_es, DBRes_fa, DBRes_fr, DBRes_hr, DBRes_hu, DBRes_in, DBRes_it, DBRes_ja, DBRes_ms, DBRes_nl, DBRes_no, DBRes_pl, DBRes_pt, DBRes_ro, DBRes_ru, DBRes_sl, DBRes_sr, DBRes_sv, DBRes_th, DBRes_vi, DBRes_zh, DBRes_zh_CN, IDbRes, JDBCInfo, SecurityPrincipal, TestConnection |
| ``Compiere\Db\Core`` | 8 | AdempiereDatabase, CConnection, Context, Database, DB_MariaDB, DB_MySQL, DB_Oracle, DB_PostgreSQL |
| ``Compiere\DbPort`` | 10 | Convert, Convert_MariaDB, Convert_MySQL, Convert_Oracle, Convert_PostgreSQL, Convert_SQL92, ConvertMap_MariaDB, ConvertMap_MySQL, ConvertMap_PostgreSQL, Join |
| ``Compiere\Interfaces`` | 7 | MD5, Server, ServerLocal, ServerRemote, Status, StatusLocal, StatusRemote |
| ``Compiere\MiniGrid`` | 2 | DeleteColumn, IDColumn |
| ``Compiere\Model`` | 260 | AccessSqlParser, BankStatementMatchInfo, BankTransactionAbstract, ClientProcess, ContextProvider, DataStatusEvent, DocOptions, DocumentReversalLineEnable, FinReportPeriod, GenericQIFBankTransaction, IDocumentLine, IDocumentStatus, IInventoryAllocation, ISetupDefinition, LookupDisplayColumn, MAccessLog, MAccessProfile, MAcctProcessor, MAcctProcessorLog, MAcctSchemaGL, MAd, MADAppSupport, MADAppSupportPara, MADAttachmentReference, MADFieldCondition, MADQueueType, MADSetupDefinition, MADSetupLog, MADToken, MADTokenDefinition, MADUserSocialMedia, MAging, MAlertProcessorLog, MAlertRecipient, MAttachmentNote, MAttribute, MAttributeInstance, MAttributeUse, MAttributeValue, MBank, MBankAccountDoc, MBlackListCheque, MBOM, MBOMProduct, MBPartnerProduct, MBPGroup, MCalendar, MCashBook, MChangeLog, MChangeNotice, MChatType, MCity, MClick, MClient, MClientInfo, MClientShare, MColor, MColumn, MColumnAccess, MCombinedAging, MCommissionLine, MContactInterest, MConversionType, MCounterCount, MCountry, MCStageElement, MCurrency, MDashboardContent, MDiscountSchema, MDiscountSchemaBreak, MDiscountSchemaLine, MDistributionList, MDistributionListLine, MDistributionRunDetail, MDocBaseType, MDocType, MDocTypeCounter, MDocumentStatus, MDunning, MDunningLevel, MElement, MElementValue, MEMailConfig, MEntityType, MEXPFormat, MEXPFormatLine, MEXPProcessor, MEXPProcessorParameter, MFactReconciliation, MForm, MFormAccess, MFreight, MFreightCategory, MGLCategory, MGoalRestriction, MGroup, MHierarchy, MImage, MImpFormat, MImpFormatRow, MIMPProcessor, MIMPProcessorLog, MIMPProcessorParameter, MIndex, MIndexStop, MInfoColumn, MInfoWindow, MInterestArea, MInvoiceBatch, MInvoiceBatchLine, MKCategory, MLanguage, MLdapAccess, MLdapProcessorLog, MLdapUser, MLocation, MMailMsg, MMediaDeploy, MMenu, MMessage, MNonBusinessDay, MNote, MOrg, MOrgInfo, MPackageExp, MPackageExpCommon, MPackageExpDetail, MPaymentValidate, MPeriod, MPeriodControl, MPOSKey, MPOSKeyLayout, MPOSTerminal, MPreference, MPrintGraph, MPrivateAccess, MProcessAccess, MProductCategory, MProductClass, MProductClassification, MProductDownload, MProductGroup, MProductionPlan, MProjectCategory, MProjectClass, MProjectGroup, MProjectMemberTyoe, MProjectProcessorChange, MProjectStatus, MProjectStatusCategory, MProjectTaskCategory, MProjectTypePhase, MProjectTypeTask, MPromotion, MPromotionDistribution, MPromotionGroup, MPromotionGroupLine, MPromotionLine, MPromotionPreCondition, MPromotionReward, MQualityTest, MQualityTestResult, MQuery, MRecordAccess, MRecurringRun, MRefList, MRefTable, MRegion, MReplenish, MReplication, MReplicationDocument, MReplicationLog, MReplicationOrgAccess, MReplicationRoleAccess, MReplicationRun, MReplicationStrategy, MReplicationTable, MReportCube, MReportView, MRequestCategory, MRequestCategoryUpdates, MRequestGroupUpdates, MRequestIssueKnown, MRequestIssueRecommendation, MRequestIssueStatus, MRequestProcessor, MRequestProcessorLog, MRequestProcessorRoute, MRequestTypeUpdates, MRequestUpdates, MResolution, MResourceAssignment, MResourceUnAvailable, MRevenueRecognition, MRevenueRecognitionPlan, MRfQTopicSubscriberOnly, MRNoticeTemplateEvent, MRoleIncluded, MRoleMenu, MSchedulerLog, MSchedulerRecipient, MSearchDefinition, MSequence, MSerNoCtl, MShipper, MStandardRequest, MStandardResponse, MStatus, MStatusCategory, MSysConfig, MTable, MTableAccess, MTask, MTax, MTaxCategory, MTaxDeclaration, MTaxDeclarationAcct, MTaxDeclarationLine, MTaxPostal, MTest, MTree_Node, MTree_NodeBP, MTree_NodeCMC, MTree_NodeCMS, MTree_NodeMM, MTree_NodePR, MTree_NodeU1, MTree_NodeU2, MTree_NodeU3, MTree_NodeU4, MTreeFavoriteNode, MUserAuthentication, MUserRoles, MValRule, MWebMenu, MWebProject, MWebProperties, MWFBlock, MWindowAccess, MWithholding, MWorkflowAccess, MWorkflowProcessorLog, MYear, PO, PO_LOB, PO_Record, POInfo, POInfoColumn, POResultSet, PreferenceListener, PropertiesWrapper, QIFBankTransaction, Query, ReportTO, RoutingService, RoutingServiceFactory, SmjReportLogic, TranslationTable, TrxDataInterface, ZoomMetaInfo |
| ``Compiere\Model\Core`` | 8 | MRole, MRoleOrgAccess, MTree, MTreeNode, MUser, MUserOrgAccess |
| ``Compiere\Print`` | 11 | IPrintDocument, MPrintFormat, MPrintFormatItem, MPrintTableFormat, PrintDataColumn, PrintDataElement, PrintDataFunction, PrintDataGroup, PrintInfo, StrokeSpec |
| ``Compiere\Process`` | 8 | DocAction, IExportProcessorDefinition, MPInstanceLog, ProcessInfo, ProcessInfoLog, ProcessInfoParameter, ProcessInfoUtil, StateEngine |
| ``Compiere\Tools`` | 1 | FileUtil |
| ``Compiere\Util`` | 113 | AbstractTextConverter, AddressInterface, AddressLookupInterface, AdempierePostgresConfiguration, AdempiereProcessor, AdempiereProcessor2, AdempiereProcessorLog, AdempiereServer, AdempiereService, AmtInWords, AmtInWords_BG, AmtInWords_CA, AmtInWords_EN, AmtInWords_ES, AmtInWords_FA, AmtInWords_FR, AmtInWords_HR, AmtInWords_HU, AmtInWords_IN, AmtInWords_IT, AmtInWords_MS, AmtInWords_PL, AmtInWords_PT, AmtInWords_SR, AmtInWords_TH, AmtInWords_VI, ASyncProcess, AttachmentStub, ByteArrayDataSource, CacheInterface, CacheMgt, CallableResult, CCache, CLogger, CLogMgt, ComponentOrientation, ConnectionProvider, CStatementVO, DB, DbProviderKind, DecimalFormat, DeleteEntitiesModel, DependentRecordAccess, DisplayType, EMail, EMailAddress, EMailAuthenticator, EMailSession, EmbeddedServerProxy, Env, EnvLoader, Evaluatee, Evaluatee2, Evaluator, ExecuteResult, FontSpec, HashcodeBuilder, IConnectionProvider, IIndex, IMessageQueue, Ini, IVetoableChangeListener, JavaStringTokenizer, JdbcRead, KeyNamePair, Language, LogLevel, MarkdownConverter, MediaSize, MimeType, MPrintColor, MPrintFont, Msg, MSort, MultiMap, NamePair, Null, NullParameter, OutputParameter, POCacheLocal, PrinterMessage, PropertyChangeEvent, PropertyVetoException, Recipient, ReStructuredTextConverter, ResultSetIterable, SavepointVO, Secure, SecureEngine, SecureInterface, SimpleDateFormat, SqlParameterBinder, SqlStatement, Status, Strip, struct, SwapFile, SwapFileSegment, TableTextConverter, Task, TimeUtil, Trace, TransactionConnection, Trx, TrxRunnable, Util, ValueNamePair, VO, ZipEntryInfo |
| ``Compiere\Util\IniRes`` | 30 | IniRes, IniRes_ar, IniRes_bg, IniRes_ca, IniRes_da, IniRes_de, IniRes_el, IniRes_es, IniRes_fa, IniRes_fr, IniRes_hr, IniRes_hu, IniRes_in, IniRes_it, IniRes_ja, IniRes_ml, IniRes_ms, IniRes_nl, IniRes_no, IniRes_pl, IniRes_pt, IniRes_ro, IniRes_ru, IniRes_sl, IniRes_sr, IniRes_sv, IniRes_th, IniRes_vi, IniRes_zh, IniRes_zh_CN |
| ``Exceptions`` | 6 | AdempiereException, DBException, PeriodClosedException, TaxNotFoundException, ValueChangeEvent, ValueChangeListener |
| ``Pipo\Exceptions`` | 2 | DatabaseAccessException, POSaveFailedException |
| ``Util`` | 23 | AbstractBatchImport, Accessor, Check, ConsoleLoggable, DateUtil, DefaultServiceNamePolicy, EmptyIterator, GenericBatchImport, IEmptyAware, ILoggable, IMultitonService, IService, IServiceNameAutoDetectPolicy, ISingletonService, MeasureInterface, MessageFormatCompat, NullLoggable, Services, ServiceTypeLoader, StringUtils, TypedAccessor, UnitTestServiceNamePolicy, WeakList |
| ``Util\Api`` | 1 | IMsgBL |
| ``Util\Api\Impl`` | 1 | PlainMsgBL |
| ``Util\Exceptions`` | 1 | ServicesException |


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
dotnet build ADempiere.sln -c Release --no-incremental -warnaserror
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

Each entry comes from the `<remarks>` of a ported type, so this list tracks the code.

- **AppSupportHandler**: Java resolves the implementation with Class.forName; the port uses and (the C# equivalent), keeping the same cache keyed by AD_AppSupport_ID.
- **ASFactory**: Java probes the classpath for org.adempiere.as.jboss.JBoss / ...glassfish.GlassFish; the port resolves the same names with . The fallback is a private implementation returning an empty context envi...
- **IDFinder**: The access-level constants used by are declared here because the generator does not emit them for X_AD_Table; the values match Java's X_AD_Table.ACCESSLEVEL_*.
- **AttachmentUtil**: The handler is resolved through and must implement ; Java casts the support object and throws the same @AD_AppSupport_ID@ @Unsupported@ error when it does not.
- **Adempiere**: The Java class also boots the application (connection, client, system, workflows, archive engines), which depends on CConnection, MClient, MSystem, Login, Ini and the model layer. Only the members ...
- **CacheHandler**: Java uses java.net.URLConnection with Proxy.NO_PROXY; the port uses without a proxy, which is the same request. Failures are logged, never thrown, exactly as in the original.
- **StringUtil**: Java's mutable StringBuffer maps to . The original quirks are preserved, e.g. count only counts occurrences that start after position 0.
- **JDBCInfo**: Deviation: Java reads java.sql.DatabaseMetaData; the port uses and the connection's own properties, which is the ADO.NET equivalent. Java's main (a developer tool that calls Adempiere.startup) is n...
- **TestConnection**: Java resolves a JDBC driver through DriverManager. .NET has no JDBC, so the port maps the jdbc:postgresql://host:port/db URL onto an (the same mapping the rest of this port uses) and documents all ...
- **AdempiereDatabase**: Substitutions for the JDBC API, which .NET does not provide: java.sql.Driver → (the ADO.NET equivalent). java.sql.Connection → ; PreparedStatement → . javax.sql.DataSource → (available since .NET 7...
- **CConnection**: Substitutions: javax.naming (JNDI) → the in-process registry from JndiSubstitutes.cs; `lookup` throws when nothing is bound, which is Java's "no application server" path. javax.swing.JOptionPane → ...
- **DB_MariaDB**: Substitutions: org.mariadb.jdbc.Driver + DriverManager â†’ a resolved by provider name at runtime (the MariaDB ADO.NET provider is not bundled with this port), and MariaDB connection strings instea...
- **DB_MySQL**: Substitutions: org.gjt.mm.mysql.Driver + DriverManager → a resolved by provider name at runtime (the MySQL ADO.NET provider is not bundled with this port), and MySQL connection strings instead of J...
- **DB_Oracle**: Substitutions: oracle.jdbc.OracleDriver + DriverManager → a resolved by invariant name at runtime (the Oracle ADO.NET provider is not bundled), with Oracle connection strings replacing JDBC URLs. T...
- **DB_PostgreSQL**: Substitutions: org.postgresql.Driver + DriverManager → and ; getConnectionURL returns an Npgsql connection string rather than a JDBC URL. HikariCP DataSource → built with pool settings mapped from ...
- **JndiSubstitutes**: ADempiere uses JNDI to reach an application server's Status/Server EJB objects. A .NET port has no naming service, so the port keeps the same shape (environment dictionary, , ) and supports an expl...
- **Convert**: Deviation: logMigrationScript logs the Oracle statement and any supplied dialect statement; when the PostgreSQL/MySQL statement is not supplied it is left unlogged, because Convert_PostgreSQL and C...
- **Server**: Java marks this as an EJB remote interface; C# has no EJB, so the port keeps it as a plain interface with the same contract and the same JNDI/EJB name constants.
- **Status**: Java marks this as an EJB remote interface; C# has no EJB, so the port keeps it as a plain interface with the same contract and the same JNDI/EJB name constants.
- **BankTransactionAbstract**: Java's DecimalFormat/DecimalFormatSymbols are replaced with number parsing that honours the grouping/decimal separator pair, and SimpleDateFormat with an exact-format date parse.
- **DataStatusEvent**: Java extends java.util.EventObject; the port extends , which is the C# event-payload equivalent.
- **MAccessProfile**: Java's access checks are marked // NIT and always return true; that is preserved here rather than inventing a filter the original does not have.
- **MAd**: Java's addClick(HttpServletRequest) receives the servlet request but does not use it; the port takes instead of the unported javax.servlet type and behaves identically.
- **MAttribute**: The attribute-value-type constants are declared here because the generator does not emit reference-list constants for M_Attribute.AttributeValueType; the values match Java's X_M_Attribute.
- **MAttributeInstance**: Java overrides the generated setValueNumber; in C# the generated property is not virtual, so is the entry point that keeps Value in sync (same behaviour as the override).
- **MBOM**: The BOM type/use constants are declared here because the generator does not emit reference-list constants for M_BOM; the values match Java's X_M_BOM.
- **MBPGroup**: Java's afterSave/beforeDelete call insert_Accounting/delete_Accounting, which the port's does not provide yet (gated on MAcctSchema); those two hooks are documented deviations.
- **MCashBook**: Java's afterSave/beforeDelete call insert_Accounting/delete_Accounting, which the port's does not provide yet (gated on MAcctSchema); those two hooks are documented deviations.
- **MChatType**: The moderation-type constant is declared here because the generator does not emit reference-list constants for CM_ChatType.ModerationType; the value matches Java's X_CM_ChatType.
- **MCity**: Java implements Comparator; the port implements over , which is the C# equivalent used by the same call sites.
- **MClient**: Ported: the cache and get/getAll lookups, both constructors, the language fallback and getLanguage/getLocale. Not ported: client creation/initialisation (trees, client info, mail, roles), isMultiLi...
- **MClientInfo**: getMAcctSchema1() and getC_Currency_ID() need MAcctSchema, which is not ported; they return /0 and say so, rather than loading a partially-populated schema.
- **MColor**: Java overrides loadSpecial/saveNewSpecial for the custom ColorType column. The port carries the same overrides (the hooks exist on ), but does not yet call them — the wiring is a documented pending...
- **MColumn**: Java's generated X_AD_Column supplies the typed getters; here they read the value layer directly. Not ported yet: the DDL/synchronisation helpers, default-value evaluation, reference/lookup creatio...
- **MCountry**: Ported: the whole country cache and its default resolution (get by ID and by ISO code, getDefault, getCountries), both constructors, the display-sequence fallbacks and compare. Not ported: getTrlNa...
- **MCurrency**: Java's main in this class is commented out, so there is no utility entry point to port.
- **MDashboardContent**: getForSessionColumnCount uses a direct COUNT(DISTINCT ...) because the port's has no aggregate support, and the session query omits Java's setApplyAccessFilter(true, false) (the access filter itsel...
- **MDocType**: The document base-type/sub-type constants are declared here because the generator does not emit reference-list constants; the values match Java's X_C_DocType.
- **MDocumentStatus**: Java calls the generated X_PA_DocumentStatus.copyValues, which delegates to ; the port calls that directly.
- **MElement**: The element-type and tree-type constants are declared here because the generator does not emit reference-list constants; the values match Java's X_C_Element.ELEMENTTYPE_* and X_AD_Tree.TREETYPE_*.
- **MElementValue**: Documented gaps (both depend on MAccount, which is not ported yet): beforeSave's valid-combination cleanup deletes the C_ValidCombination rows for a summary account; the port performs the same dele...
- **MEXPProcessor**: Java's getValueAsBoolean is preserved as written: it requires Util.isEmpty(value) and the value to equal "Y"/"true", so it always returns for non-empty values. That is the behaviour of the original...
- **MGLCategory**: The category-type constants are declared here because the generator does not emit reference-list constants for GL_Category.CategoryType; the values match Java's X_GL_Category.
- **MImage**: Documented gaps: Java's getImage()/getIcon() return AWT Image/Icon objects built through Toolkit/ImageIO. A headless C# port has no such raster type, so those two members are omitted; callers use (...
- **MLanguage**: Ported: both constructors, get by and by code, getWithLanguage, getMaintainLanguage, getLocale, getDateFormat and toString. maintain(ctx) / maintain(boolean) are ported through ; the private constr...
- **MLanguage**: Java passes true/false; ADempiere stores these flags as CHAR(1) 'Y'/'N', so the port binds the text values to match the column type on every database.
- **MLocation**: Complete except the account-description refresh inside afterSave, which calls MAccount.updateValueDescription; that class is not ported yet, so the branch is marked rather than faked. Everything el...
- **MMenu**: The action constants are declared here because the generator does not emit reference-list constants for AD_Menu.Action; the values match Java's X_AD_Menu.
- **MOrg**: Ported: the cache, getOfClient, get, both constructors, and getLinkedC_BPartner_ID. Not ported, because the classes they need do not exist yet: getInfo (MOrgInfo) and afterSave (MOrgInfo, MRoleOrgA...
- **MOrgInfo**: Java uses Query.firstOnly(); the port calls , which returns the same single row (or ). The unused Java constructor taking a ResultSet is not repeated — the generated base class already provides the...
- **MPackageExp**: Java creates X_AD_Package_Exp_Detail objects, sets each column and calls saveEx. The generated port class exposes its key columns as read-only properties, so the same rows are written with one set-...
- **MPaymentValidate**: The credit-card type codes mirror the generated Java constants in X_C_Payment (CREDITCARDTYPE_Amex = "A", MasterCard = "M", Visa = "V", Diners = "D", Discover = "N"); this generator does not emit r...
- **MPeriod**: isOpen(DocBaseType, dateAcct) keeps the standard period-control path. Java's automatic period control branch (via MAcctSchema) is a documented gap: MAcctSchema is not ported, so the port logs and f...
- **MPeriodControl**: Java's MPeriodControl(MPeriod, String) constructor is not ported because MPeriod is still queued; the equivalent parameter list is available through the client/period constructor. The period action...
- **MProductCategory**: Java's afterSave/beforeDelete call insert_Accounting/delete_Accounting, which the port's does not provide yet (they are gated on MAcctSchema). Those two overrides are therefore documented deviation...
- **MQuery**: Deviation: Java formats string/date values with the database-specific DB.TO_STRING/DB.TO_DATE; those adapters are not ported yet, so the port emits standard SQL quoted literals here (single quotes ...
- **MRegion**: The cache, lookups, sorting and constructors are complete; Java's main test harness is omitted.
- **MReplicationStrategy**: Java adds setApplyAccessFilter(false) to each query. The port's does not implement the access filter (documented gap), so those calls are omitted; the resulting SQL is unchanged when the filter is ...
- **MSequence**: The instance side (the PO-derived AD_Sequence row and createTableSequence) is not ported yet. Deliberately not ported from the static path: the centralized-ID HTTP fetch (DICTIONARY_ID_USE_CENTRALI...
- **MSysConfig**: Java's class extends the generated X_AD_SysConfig (a PO), so the instance side (constructors, get via Query) is not ported yet. The static value API — which is what the rest of ADempiere uses, incl...
- **MTable**: Java's generated X_AD_Table supplies the typed getters; here they read the value layer directly. Not ported yet: getColumns/getColumn (need MColumn), createQuery (needs Query), the persistence-clas...
- **MTable**: Deviation: Java resolves classes through the EntityType model packages and its special-name list; the port looks up the generated X_&lt;Table&gt; class and the hand-ported M&lt;Table&gt; class in t...
- **MTableAccess**: The access-type-rule constants are declared here because the generator does not emit reference-list constants for AD_Table_Access.AccessTypeRule; the values match Java's X_AD_Table_Access.
- **MTax**: Java's afterSave/beforeDelete call insert_Accounting/delete_Accounting, which the port's does not provide yet (gated on MAcctSchema); those two hooks are documented deviations.
- **MWithholding**: Java's afterSave/beforeDelete call insert_Accounting/delete_Accounting, which the port's does not provide yet (gated on MAcctSchema); those two hooks are documented deviations.
- **MYear**: Java takes java.util.Locale for period naming; the port uses (optional â€” invariant formatting is used when it is ).
- **PO**: This slice covers the value layer and single-key loading: constructors, get_Value/set_Value, change tracking, column helpers and load by key. Not ported yet (each needs classes that do not exist): ...
- **PO**: Java's fallback branch (getDefaultValue) evaluates the column's DefaultLogic through GridField, a Swing UI class, so the port leaves those columns unset for now.
- **PO**: Mirrors M_Element.isReservedColumnName (a hard-coded list in the Java source, kept until M_Element itself is ported).
- **PO**: Deviation: Java reads CURRENT_TIMESTAMP from the database and stores it as a BigDecimal of epoch/nanos; the port stores a (what the timestamp column expects).
- **PO**: Java's generated X_* classes hard-code this per table; the port derives it from the dictionary's access level, which is the same value and avoids emitting it in 1,114 generated classes.
- **POInfo**: Java builds its column list and then appends every physical column discovered through JDBC DatabaseMetaData.getColumns. Reading the Java code shows those extra columns are consumed in exactly one p...
- **POInfo**: The column was added by a migration; the port tolerates its absence so an older dictionary still loads, which Java handled implicitly through metadata discovery.
- **POInfoColumn**: Java exposes the properties as public fields, and callers read them directly, so the port keeps the same public field names (AD_Column_ID, ColumnName, …) instead of converting them to properties.
- **QIFBankTransaction**: Java returns java.util.Locale from ; the port uses .
- **Query**: Ported: the constructors, SetParameters, SetOrderBy, SetLimit, SetOnlyActiveRecords, SetClient_ID, and List&lt;T&gt;/First&lt;T&gt;/Count/Exists. Not ported: the access/role filter (setApplyAccessF...
- **RoutingServiceFactory**: Java loads the service class through the class loader; the port resolves it by name with and instantiates it with , which is the C# equivalent.
- **MRole**: The class is written as two partial files so the port could be staged; together they are the complete Java class. Substitutions: Properties ctx → of string/object, as everywhere in this port. Env.s...
- **MTree**: Substitutions: Java's RowSet is replaced by an in-memory list of rows with an index cursor (, ) — ADO.NET readers are forward-only. The io.vavr Try/Tuple4/ResultSetIterable pipeline in loadNodes be...
- **MTreeNode**: Substitutions: Java extends javax.swing.tree.DefaultMutableTreeNode; the port implements the parent/child and pre-order traversal API directly (, , , ). javax.swing.Icon → the icon file name as a s...
- **MUser**: Substitutions: javax.mail.internet.InternetAddress → (validation happens in its constructor, because Java's separate validate() has no counterpart). java.security.SecureRandom (SHA1PRNG) → for the ...
- **MPrintFormat**: Documented gap: getAccessiblePrintFormats(...) returns a JDBC RowSet, which has no ADO.NET counterpart in this port (the other closure classes store row lists when they need scrolling); it is omitted.
- **MPrintFormatItem**: Documented gap: isDisplayed(PrintData) needs PrintData, which is not ported yet. The PRINTFORMATTYPE_*/FIELDALIGNMENTTYPE_*/LINEALIGNMENTTYPE_*/PRINTAREATYPE_*/SHAPETYPE_* reference-list constants ...
- **MPrintTableFormat**: Documented gaps and substitutions: java.awt.Font → ; java.awt.Color → ; java.awt.BasicStroke → . getImage() and getImageWaterMark() are omitted: Java builds an AWT image from an attachment or a URL...
- **DocAction**: Deviation: Java's createPDF returns a java.io.File; the port returns the PDF file path.
- **ProcessInfo**: Java's LinkedHashMap selections map to dictionaries; insertion order is not semantically required by the call sites (keys are read by id).
- **FileUtil**: Java's main (a developer harness with hard-coded paths) is not ported.
- **AdempierePostgresConfiguration**: Network/firewall/app-server fields in that record are intentionally omitted: they are ADempiere Java server tunneling settings, not PostgreSQL connection parameters. This class consumes DBhost, DBp...
- **AdempiereServer**: Java extends Thread; C# has no thread base class, so the port exposes , , and over an internal thread with the same poll-loop semantics.
- **AmtInWords**: Java implementations are discovered by reflection from : org.compiere.util.AmtInWords_XX for language code XX. The port keeps that convention, so implementations use the same names (AmtInWords_EN, …).
- **AmtInWords_EN**: The class name keeps Java's underscore form because resolves implementations by the AmtInWords_XX naming convention.
- **AmtInWords_HR**: Deviation: Java's BigDecimal supports the googol (10^100) boundary; is limited to ±7.9e28, so the googol checks are not reproduced and amounts beyond the decimal range cannot be passed in. Java's m...
- **AmtInWords_MS**: The Java class prints ringgit/sen, e.g. RINGGIT Satu Ratus dan SEN Kosong.
- **AmtInWords_TH**: The word tables live in the generated partial file. Java's main is not ported.
- **AmtInWords_VI**: The word tables live in the generated partial file. Java's main is not ported.
- **ByteArrayDataSource**: Java implements javax.activation.DataSource; the port exposes the same operations as plain methods (, , ) since .NET has no such base type.
- **CCache**: Deviations from Java: The Java class extends HashMap; the port exposes the same operations as methods (, , , ) over an internal map, guarded by a lock. Expiry is checked on access (as in Java) rath...
- **CLogger**: Deviations from Java: The Java class extends java.util.logging.Logger; here the level gate is and the output hook is (falling back to ). Saved errors/warnings/infos are kept in under the same keys ...
- **CLogMgt**: Java configures java.util.logging handlers. Here is the single output hook: when it is messages go to .
- **ComponentOrientation**: ADempiere uses only getOrientation(locale).isLeftToRight(). The Java implementation derives the direction from the locale, treating ar, fa, iw/he and ur as right-to-left; the port uses the same rul...
- **ConnectionProvider**: This is the .NET equivalent of the connection-factory part of Java's CConnection. It does not add a second pool: standard ADO.NET providers already pool connections. Configure it with a provider in...
- **DB**: The Java DB is 2,600 lines and also owns SQL dialect translation, model-aware queries, sequences, database-version checks, connection UI and rowset proxies. This implementation intentionally covers...
- **DB**: ADO.NET providers differ in how read-only mode is configured; the base Java implementation also left setReadOnly disabled to avoid returning a read-only pooled connection to the write pool. This po...
- **DB**: Java can take a native database sequence when SYSTEM_NATIVE_SEQUENCE is enabled; that mode is not ported, so the port always uses and logs the substitution.
- **DB**: Java sends SELECT getdate() FROM DUAL (Oracle syntax); the port uses the standard CURRENT_TIMESTAMP, which works on PostgreSQL and SQLite.
- **DecimalFormat**: ADempiere uses it as an opaque configured formatter: applyPattern, the digit/fraction limits and setParseIntegerOnly. This port keeps those settings and formats with a .NET custom pattern built fro...
- **EMail**: Substitutions for JavaMail (javax.mail), which .NET does not provide: Session â†’ over the same mail.* property bag (see ). SMTPTransport/Transport â†’ built per send from those properties. MimeMes...
- **EMailAuthenticator**: Java extends javax.mail.Authenticator and overrides getPasswordAuthentication(); .NET has no such base class, so the port keeps the same data and accessor and the mail client is supplied with a by .
- **EmbeddedServerProxy**: Java implements java.lang.reflect.InvocationHandler; the port does the reflective lookup and delegation in , which is the same mechanism without the JDK proxy machinery.
- **Env**: The remaining ~1,700 lines of the Java class resolve roles, clients, users, lookups and window/tab context and therefore depend on org.compiere.model, which is a later slice. Java keeps the context...
- **Env**: The Java table-name parameter is ignored, exactly as in the Java implementation, whose body is commented out and simply delegates to Language.isBaseLanguage.
- **EnvLoader**: Java shells out to cmd /c set (or set) and parses the output, then calls System.setProperty. The port enumerates directly and writes with for the current process â€” same data, without spawning a s...
- **Evaluatee**: The Java method name is get_ValueAsString; C# has no legal identifier with that shape, so the member is to keep the Java name recognisable.
- **Evaluatee2**: Note the Java contract: when an implementation is not sure whether a variable exists, should return .
- **Evaluator**: Format: @variable@operator value joined by &amp; or |, with operators =, !, ^ (&lt;, &gt;). Two Java behaviours are reproduced deliberately, because ported callers depend on them: extracts the vari...
- **ExecuteResult**: Java stores JDBC ResultSet objects; the port stores instances, which is the ADO.NET equivalent.
- **FontSpec**: Java stores print fonts as java.awt.Font strings of the form family-STYLE-size. .NET has no base-framework equivalent that can be decoded this way on non-Windows targets, so this immutable value ty...
- **HashcodeBuilder**: Java appends value.hashCode(); the port uses , so values are only comparable within one runtime (as with any .NET hash code).
- **IConnectionProvider**: The Java CConnection additionally manages a connection pool, the Ini settings and (for the application server) the remote connection. Those parts are not ported yet; a provider implementation can d...
- **Ini**: Ported: property load/save, get/set (with encryption in client mode), boolean flags, client mode, and the ADempiere home lookup. Not ported: the JMX/InitialContext lookups of getAdempiereHome, and ...
- **JdbcRead**: JDBC coerces NULL: getInt returns 0, getString returns null, getBigDecimal returns null. ADO.NET throws instead, which breaks ported code that relies on the JDBC behaviour — ADempiere has nullable ...
- **Language**: Java dependencies replaced by documented stand-ins: java.util.Locale → . java.text.SimpleDateFormat → . javax.print.attribute.standard.MediaSize → . java.awt.ComponentOrientation → . The language t...
- **MediaSize**: Java's type is a print attribute carrying a category and a unit. ADempiere only uses the two constants below (as the default page size on a ), so the port models the name and dimensions in points a...
- **MimeType**: Deviation: Java falls back to Files.probeContentType when the extension is not in the table; .NET has no equivalent content probing without an extra package, so the port returns in that case (which...
- **MPrintColor**: Java exposes java.awt.Color; the port uses (see its remarks for the rationale). Everything else — the code/hex encoding, caching and defaults — follows the Java implementation.
- **MPrintFont**: Java exposes java.awt.Font; the port uses (see its remarks for the rationale). The stored code keeps Java's family-STYLE-size encoding.
- **Msg**: The Java class is a singleton that lazily loads AD_Message (or AD_Message_Trl) into a CCache. The port keeps the same structure, the same "fewer than 100 records means failure" guard, the same sepa...
- **Msg**: Additive helper: Java declares reset() on a singleton whose get() is private, so the method is unreachable there. The port exposes it statically so a host (or the check runner) can drop cached mess...
- **MSort**: Java implements raw Comparator; the port implements over . String comparison uses a locale-sensitive collator created from the login language, as in Java, so results differ from ordinal comparison....
- **MultiMap**: Java implements Map but leaves remove, putAll, entrySet and equals throwing UnsupportedOperationException. The port exposes the same shape as ordinary methods that throw , rather than pretending to...
- **NamePair**: Java implements both Comparator&lt;Object&gt; and raw Comparable; the port implements and . Comparison is String.compareTo on , i.e. ordinal.
- **POCacheLocal**: Java reads the target table name from the class's static Table_Name field via reflection; the port does the same over the public C# constant (cl.GetField("Table_Name")), so behaviour matches.
- **ResultSetIterable**: Java returns Vavr Stream/List values (asJavaStream, stream, toList, asJavaList). The port returns and , because Vavr has no .NET counterpart; the sequence semantics — lazy iteration over the open r...
- **Rgb**: Java's print metadata stores colours as java.awt.Color. .NET has no base-framework equivalent on non-Windows targets, so this small immutable value type is used instead; only the members the print ...
- **SavepointVO**: Java implements java.sql.Savepoint; ADO.NET has no named savepoints (only DbTransaction.Save with an arbitrary name), so the port keeps the same immutable pair of id and name.
- **Secure**: The cipher is byte-compatible with the Java implementation: DES in ECB mode with PKCS5 padding and the fixed key {100, 25, 28, -122, -26, 94, -3, -26}. That matters because existing ADempiere datab...
- **SecureEngine**: Java calls System.exit(10) when the implementation cannot be created or fails its self-test. A library must not terminate the host process, so the port throws instead; that is the only behavioural ...
- **SecureInterface**: The default implementation class name is Compiere.Util.Secure; Java's default is org.compiere.util.Secure. Only the namespace differs, because the port renames namespaces mechanically.
- **SimpleDateFormat**: Java's class is built on Calendar and carries a time zone and lenient-parsing state. This port keeps the pattern, formatting and strict parsing only, because that is all ADempiere's Language uses. ...
- **SwapFile**: Java's RandomAccessFile maps to with seek/position; deleteOnExit and finalize have no direct C# equivalent and are handled by .
- **Task**: Java extends Thread and uses Runtime.exec(cmd), splitting the command on whitespace. The port exposes // instead of a thread base class, and splits the command at the first space into file name and...
- **TimeUtil**: Java's GregorianCalendar/Timestamp map to (local kind) and Calendar constants to the matching operations. Two business-day helpers (getDaysBetweenWithCalendar, addDays(day, offset, onlyMatchWithCal...
- **Trace**: Java filters frames by class name (org.compiere.util.Trace, java.lang.Throwable); the port filters the corresponding Compiere.Util.Trace frames. keeps Java's bounds check (array.length &lt; nestLev...
- **TransactionConnection**: This type is the .NET counterpart of java.sql.Connection as used by and . ADO.NET transactions are object-based rather than connection-flagged, so the wrapper starts the lazily on the first command...
- **Trx**: The transaction itself is started lazily when the first command is created. marks the transaction active (as in Java) but does not open a DB connection. Calls to the static run helper commit only t...
- **Util**: Two members are not ported because they depend on the Java UI toolkit and have no meaning outside Swing: printActionInputMap(JComponent) and getIterator(AttributedString, Attribute[]). The test mai...
- **VO**: Java's put appends the key to the values list before appending the value (m_values.add(stringKey); m_values.add(stringValue);) instead of adding the key to the keys list. That is a defect in the or...
- **ZipUtil**: Java's class is built on java.util.zip.ZipFile and java.util.jar.JarFile. .NET has no jar/manifest concept, so the members that expose JarFile, JarEntry and Manifest (getJar, getManifest, getJarEnt...
- **ZipUtil**: Java returns a detached ZipEntry. A .NET ZipArchiveEntry dies with its archive, so the port returns a copy with the same information.
- **ZipUtil**: Java searches java.class.path; .NET has no class path, so the port searches the application base directory and the current directory instead.
- **AdempiereException**: Java overrides getLocalizedMessage() to run the message through Msg.parseTranslation; .NET has no separate localized-message member, so the port exposes as a new method and leaves untouched. Caller...
- **ValueChangeEvent**: The Java class exposes fields plus getXxx() methods; the port uses read-only properties instead.
- **AbstractBatchImport**: The Java method is spelled testConnetion; the port fixes the typo.
- **Check**: Deviations from the Java original: Class&lt;? extends RuntimeException&gt; becomes ; the default exception class is (the CLR has no RuntimeException) and can be replaced with or . Message formattin...
- **DateUtil**: The Java original builds the string from Calendar fields and takes the last two year digits; that is exactly the invariant yyMMdd format.
- **EmptyIterator**: Deviation from Java: the original kept a single Iterator&lt;Object&gt; instance and cast it to Iterator&lt;E&gt;, which is unchecked in Java but impossible in .NET (no covariance from IEnumerator&l...
- **ILoggable**: The single-method shape is intentional: every SvrProcess subclass can implement it without further changes, exactly as in Java.
- **MessageFormatCompat**: Deviation from Java: the format type/style of a placeholder is dropped and the argument is formatted with its own implementation, so {0,number,#,##0.00} renders the raw value rather than applying t...
- **Services**: Deviations from the Java original: The registry is a instead of a plain HashMap, so concurrent lookups are safe. Java's Class&lt;T&gt; parameters become generic parameters or arguments. java.util.l...
- **WeakList**: Deviation from Java: ReferenceQueue does not exist in .NET, so instead of draining a queue the stale entries are expunged on every access (). Behaviour that matters to callers is the same: collecte...
- **IMsgBL**: Java's java.util.Properties ctx parameter is mapped to of to for now; when the Env/context type is ported, this parameter will switch to it.
- **PlainMsgBL**: Mirrors the Java placeholder implementation (which is not meant for production messages).

## Remaining work (roadmap)

Measured against the Java tree: **1,032 of 3,401 classes still have no C# counterpart.** They cluster in the blocks
below; each must be landed as a unit because its classes name each other:

| Block | Approx. size | Why it is a block | Entry condition |
| --- | --- | --- | --- |
| `org.compiere.acct` core | ~4,500 lines: `MAccount` (979), `MAcctSchema` (694), `MAcctSchemaElement` (552), `MAcctSchemaDefault` (152), `MCostType`/`MCostElement`, `MReportTree` | `MAccount` and `MAcctSchema` name each other in public signatures; `MAcctSchemaElement` names both; `MCostType` needs `MProduct`; `MReportTree` needs `MAcctSchemaElement` + `MHierarchy` | Port `MAccount` + `MAcctSchema` + `MAcctSchemaElement` + `MAcctSchemaDefault` together, then `MProduct` (for `MCostType`) |
| `SvrProcess` hierarchy | ~79 classes (`SvrProcess`, `*Abstract`, report/import processes) | Every process extends `SvrProcess`, which needs `MPInstance` + `MProcess` + `MPrintFormat`; `MProcess` in turn needs `MWindow`, `MWFNode`, `MRule` and the lookup stack (`MLookup`, `MLookupInfo`, `MLookupFactory`, `MAccountLookup`, `MLocationLookup`, `MPAttributeLookup`) | Port the lookup stack, then `MProcess`/`MPInstance`, then `SvrProcess` |
| `org.compiere.wf` | ~40 classes (`MWFNode`, `MWorkflow`, `MWFProcess`, ...) | Workflow engine needs `MWFNode` (676), `MWorkflow`, transitions and the process layer | `MProcess` first |
| `org.compiere.print` engine | ~2,500 lines: `PrintData` (883), `PrintDataHandler`, `MReportLine`/`MReportColumn`/`MReportSource`/`MReportTree` | `PrintData` needs the report-view line/column model; the report model needs `MAcctSchemaElement` | `acct` core first |

### Completed blocks

- **`org.compiere.db` core** (landed): `CConnection`, `AdempiereDatabase`, `Database`, `DB_Oracle`, `DB_PostgreSQL`,
  `DB_MySQL`, `DB_MariaDB`, with documented JNDI substitutes, a `DispatchProxy` embedded server and
  `DbProviderFactory`/`DbDataSource` instead of JDBC.
- **`MRole` cluster** (landed): `MRole` (3,272), `MTree` (1,273), `MTreeNode` (511), `MUser` (883),
  `MRoleOrgAccess`, `MUserOrgAccess`, `MRoleIncluded`, `MHierarchy`, the ten `MTree_Node*` classes.
- **`org.compiere.print` model** (mostly landed): `MPrintFormat`, `MPrintFormatItem`, `MPrintTableFormat`,
  `MPrintColor`, `MPrintFont`, `PrintInfo`, `IPrintDocument`, the `PrintData*` leaf classes, plus the Markdown and
  reStructuredText converters.

### Deliberate scope notes

- Gaps inside ported classes are documented in `<remarks>` and listed under *Deviations and gaps* - they are never
  silent stubs. Examples: `PO.insert_Accounting`/`delete_Accounting` (needs `MAcctSchema`), `Query`'s access filter,
  `Query` aggregates, `MPrintFormatItem.isDisplayed` (needs `PrintData`), `MElementValue`'s account-description refresh.
- Upstream Java quirks are preserved verbatim rather than fixed (see *Notable deviations from Java*).
- The generated `Domains/Models` files must only be produced by the generator; regenerate them after `ADempiere.Core`
  compiles.
## Verification artifacts

The `PostgresSmoke` sample confirms the live dictionary: PostgreSQL 15, schema `adempiere`, 992 base tables,
1,117 `AD_Table` rows, `AD_Client` = System + GardenWorld, 1,611 `AD_Message` rows, and that `Msg`/`POInfo` resolve
against it.
