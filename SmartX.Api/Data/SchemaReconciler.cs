namespace SmartX.Api.Data;

using System.Data;
using System.Data.Common;
using Microsoft.EntityFrameworkCore;

/// <summary>
/// compares  existing db file against columns added to entity model after creation
/// </summary>
public static class SchemaReconciler
{
    #region Fields

    // this field lists every table that must exist for older database files getting brought forward without migrations
    // the statements mirror what EnsureCreated produces for the same entities
    private static readonly (string Table, string CreateSql)[] ExpectedTables =
    {
        ("Commands",
            "CREATE TABLE IF NOT EXISTS \"Commands\" (" +
            "\"Id\" INTEGER NOT NULL CONSTRAINT \"PK_Commands\" PRIMARY KEY AUTOINCREMENT, " +
            "\"Label\" TEXT NOT NULL, " +
            "\"IssuedUtc\" TEXT NOT NULL, " +
            "\"IsUndone\" INTEGER NOT NULL, " +
            "\"UndoneUtc\" TEXT NULL);"),
        ("CommandChanges",
            "CREATE TABLE IF NOT EXISTS \"CommandChanges\" (" +
            "\"Id\" INTEGER NOT NULL CONSTRAINT \"PK_CommandChanges\" PRIMARY KEY AUTOINCREMENT, " +
            "\"CommandId\" INTEGER NOT NULL, " +
            "\"SensorId\" TEXT NOT NULL, " +
            "\"MacAddress\" TEXT NOT NULL, " +
            "\"DisplayName\" TEXT NOT NULL, " +
            "\"PreviousState\" REAL NULL, " +
            "\"NewState\" REAL NULL, " +
            "\"SequenceIndex\" INTEGER NOT NULL, " +
            "CONSTRAINT \"FK_CommandChanges_Commands_CommandId\" FOREIGN KEY (\"CommandId\") REFERENCES \"Commands\" (\"Id\") ON DELETE CASCADE); " +
            "CREATE INDEX IF NOT EXISTS \"IX_CommandChanges_CommandId\" ON \"CommandChanges\" (\"CommandId\");"),
        ("ActionEvents",
            "CREATE TABLE IF NOT EXISTS \"ActionEvents\" (" +
            "\"Id\" INTEGER NOT NULL CONSTRAINT \"PK_ActionEvents\" PRIMARY KEY AUTOINCREMENT, " +
            "\"OccurredUtc\" TEXT NOT NULL, " +
            "\"Kind\" INTEGER NOT NULL, " +
            "\"Token\" TEXT NOT NULL, " +
            "\"Label\" TEXT NOT NULL, " +
            "\"MacAddress\" TEXT NULL); " +
            "CREATE INDEX IF NOT EXISTS \"IX_ActionEvents_OccurredUtc\" ON \"ActionEvents\" (\"OccurredUtc\");")
    };

    // this field lists every column that must exist for older database files getting brough forward without migrations
    private static readonly (string Table, string Column, string Definition)[] ExpectedColumns =
    {
        ("Attachments", "IsEncrypted", "INTEGER NOT NULL DEFAULT 1"),
        ("Sensors", "OverrideState", "REAL NULL")
    };

    #endregion

    #region Methods

    //------------------------------
    // this method adds any expected column that is missing from the existing database file
    // returns a task representing the async operation
    public static async Task ReconcileAsync(SmartXDbContext context, CancellationToken cancellationToken = default)
    {
        // gets db connection from context
        DbConnection connection = context.Database.GetDbConnection();
        bool wasClosed = connection.State == ConnectionState.Closed;

        // if the connections was closes, its opened
        if (wasClosed)
        {
            await connection.OpenAsync(cancellationToken);
        }

        // this try catch iterates through expected columns, checks if exist in the db
        try
        {
            // this loop creates any table that the entity model expects but the database file is missing
            for (int i = 0; i < ExpectedTables.Length; i++)
            {
                (string table, string createSql) = ExpectedTables[i];
                using DbCommand createCmd = connection.CreateCommand();
                // this create statement uses compile constants from expected tables
                createCmd.CommandText = createSql;
                await createCmd.ExecuteNonQueryAsync(cancellationToken);
                Console.WriteLine($"[SchemaReconciler] Ensured table {table} exists.");
            }

            for (int i = 0; i < ExpectedColumns.Length; i++)
            {
                (string table, string column, string definition) = ExpectedColumns[i];

                HashSet<string> existingColumns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                using (DbCommand pragmaCmd = connection.CreateCommand())
                {
                    // this alter statement uses compile constants from expected columns
                    pragmaCmd.CommandText = $"PRAGMA table_info('{table}');";

                    using DbDataReader reader = await pragmaCmd.ExecuteReaderAsync(cancellationToken);
                    while (await reader.ReadAsync(cancellationToken))
                    {
                        string name = reader.GetString(1);
                        existingColumns.Add(name);
                    }
                }

                // if the column is missing, it's added to the table
                if (existingColumns.Count > 0 && !existingColumns.Contains(column))
                {
                    using DbCommand alterCmd = connection.CreateCommand();
                    // this alter statement uses compile constants from expected columns
                    alterCmd.CommandText = $"ALTER TABLE {table} ADD COLUMN {column} {definition};";
                    await alterCmd.ExecuteNonQueryAsync(cancellationToken);
                    Console.WriteLine($"[SchemaReconciler] Added missing column {column} to table {table}.");
                }
            }
        }
        // this block makes sure the connection gets closed
        finally
        {
            if (wasClosed)
            {
                await connection.CloseAsync();
            }
        }

    }

    #endregion
}
