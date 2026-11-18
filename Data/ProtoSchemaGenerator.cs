
using System.Text;
using Google.Protobuf.Reflection;
using Weckest.Database;

namespace GameEngine.Data;

public class ProtoSchemaGenerator
{
    private sealed record TableInfo(
        MessageDescriptor Message,
        TableOptions Options
    );

    public static void Generate(
        IEnumerable<FileDescriptor> files,
        string outputPath)
    {
        var sql = new StringBuilder();

        sql.AppendLine("-- Generated SQLite schema");
        sql.AppendLine("-- Do not edit manually");
        sql.AppendLine();

        var messages = files
            .SelectMany(f => f.MessageTypes)
            .ToList();

        var tables = messages
            .Select(message => new
            {
                Message = message,
                Options = GetTableOptions(message)
            })
            .Where(x => x.Options?.Enabled == true)
            .Select(x => new TableInfo(
                x.Message,
                x.Options!
            ))
            .ToList();

        // Generate regular entity tables.
        foreach (var table in tables)
        {
            GenerateTable(
                table.Message,
                tables,
                sql);
        }

        // Generate many-to-many junction tables.
        foreach (var table in tables)
        {
            GenerateManyToManyTables(
                table.Message,
                tables,
                sql);
        }

        // Generate tables for repeated primitive fields.
        foreach (var table in tables)
        {
            GenerateRepeatedPrimitiveTables(
                table.Message,
                sql);
        }

        Directory.CreateDirectory(
            Path.GetDirectoryName(outputPath)
                ?? Directory.GetCurrentDirectory());

        File.WriteAllText(outputPath, sql.ToString());

        Console.WriteLine(
            $"Generated SQLite schema: {outputPath}");
    }

    // ---------------------------------------------------------
    // Options
    // ---------------------------------------------------------

    private static TableOptions? GetTableOptions(
        MessageDescriptor message)
    {
        var options = message.GetOptions();

        if (options == null ||
            !options.HasExtension(DatabaseOptionsExtensions.Table))
        {
            return null;
        }

        return options.GetExtension(
            DatabaseOptionsExtensions.Table);
    }

    private static RelationshipOptions? GetRelationshipOptions(
        FieldDescriptor field)
    {
        var options = field.GetOptions();

        if (options == null ||
            !options.HasExtension(DatabaseOptionsExtensions.Relationship))
        {
            return null;
        }

        return options.GetExtension(
            DatabaseOptionsExtensions.Relationship);
    }

    private static ColumnOptions? GetColumnOptions(
        FieldDescriptor field)
    {
        var options = field.GetOptions();

        if (options == null ||
            !options.HasExtension(DatabaseOptionsExtensions.Column))
        {
            return null;
        }

        return options.GetExtension(
            DatabaseOptionsExtensions.Column);
    }

    private static string GetTableName(
        MessageDescriptor message)
    {
        var options = GetTableOptions(message);

        return !string.IsNullOrWhiteSpace(options?.Name)
            ? options.Name
            : message.Name;
    }

    private static FieldDescriptor? GetPrimaryKey(
        MessageDescriptor message)
    {
        return message.Fields
            .InFieldNumberOrder()
            .FirstOrDefault(field =>
                GetColumnOptions(field)?.PrimaryKey == true);
    }

    private static string GetColumnName(
        FieldDescriptor field)
    {
        var options = GetColumnOptions(field);

        return !string.IsNullOrWhiteSpace(options?.Name)
            ? options.Name
            : field.Name;
    }

    private static string ToPascalCase(string value)
    {
        return string.Concat(
            value.Split(
                new[] { '_', '-' },
                StringSplitOptions.RemoveEmptyEntries)
            .Select(part =>
                char.ToUpperInvariant(part[0]) + part[1..]));
    }

    private static string GetForeignKeyName(
        string configuredName,
        string defaultName)
    {
        return !string.IsNullOrWhiteSpace(configuredName)
            ? configuredName
            : defaultName;
    }

    private static string Quote(string identifier)
    {
        return $"`{identifier.Replace("`", "``")}`";
    }

    private static bool IsMessageField(FieldDescriptor field)
    {
        return field.FieldType == FieldType.Message ||
               field.FieldType == FieldType.Group;
    }

    private static bool IsDatabaseTable(
        MessageDescriptor message,
        List<TableInfo> tables)
    {
        return tables.Any(table => table.Message == message);
    }

    // ---------------------------------------------------------
    // Regular tables
    // ---------------------------------------------------------

    private static void GenerateTable(
        MessageDescriptor message,
        List<TableInfo> tables,
        StringBuilder sql)
    {
        string tableName = GetTableName(message);

        Console.WriteLine(
            $"Generating table: {message.FullName}");

        var columns = new List<string>();
        var foreignKeys = new HashSet<string>(
            StringComparer.OrdinalIgnoreCase);

        var columnNames = new HashSet<string>(
            StringComparer.OrdinalIgnoreCase);

        var indexes = new List<string>();

        // Generate scalar columns and singular references.
        foreach (var field in message.Fields.InFieldNumberOrder())
        {
            if (field.IsRepeated)
                continue;

            string columnName = GetColumnName(field);

            // Singular message fields are only persisted when
            // explicitly marked as REFERENCE.
            if (IsMessageField(field))
            {
                var relationship = GetRelationshipOptions(field);

                if (relationship?.Type != RelationshipType.Reference)
                {
                    Console.WriteLine(
                        $"  Skipping nested message field: {field.Name}");

                    continue;
                }

                var targetMessage = field.MessageType;

                if (!IsDatabaseTable(targetMessage, tables))
                {
                    Console.WriteLine(
                        $"Warning: Reference target " +
                        $"{targetMessage.FullName} is not a database table.");

                    continue;
                }

                var targetPrimaryKey = GetPrimaryKey(targetMessage);

                if (targetPrimaryKey == null)
                {
                    Console.WriteLine(
                        $"Warning: {targetMessage.Name} has no primary key.");

                    continue;
                }

                string foreignKeyName = GetForeignKeyName(
                    relationship.ForeignKey,
                    $"{ToPascalCase(field.Name)}Id");

                AddColumn(
                    columns,
                    columnNames,
                    $"    {Quote(foreignKeyName)} INTEGER" +
                    (GetColumnOptions(field)?.Nullable == false
                        ? " NOT NULL"
                        : ""));

                foreignKeys.Add(
                    $"    FOREIGN KEY ({Quote(foreignKeyName)}) " +
                    $"REFERENCES {Quote(GetTableName(targetMessage))} " +
                    $"({Quote(GetColumnName(targetPrimaryKey))})");

                Console.WriteLine(
                    $"  Reference: {tableName}.{foreignKeyName} -> " +
                    GetTableName(targetMessage));

                continue;
            }

            var columnOptions = GetColumnOptions(field);

            string columnType =
                SqliteTypeMapper.GetSqlType(field);

            string definition =
                $"    {Quote(columnName)} {columnType}";

            if (columnOptions?.PrimaryKey == true)
            {
                definition += " PRIMARY KEY";
            }
            else if (columnOptions?.Nullable == false ||
                     field.IsRequired)
            {
                definition += " NOT NULL";
            }

            if (columnOptions?.Unique == true)
                definition += " UNIQUE";

            AddColumn(
                columns,
                columnNames,
                definition);

            if (columnOptions?.Indexed == true)
            {
                indexes.Add(
                    $"CREATE INDEX IF NOT EXISTS " +
                    $"{Quote($"IX_{tableName}_{columnName}")} " +
                    $"ON {Quote(tableName)} ({Quote(columnName)});");
            }
        }

        // Find ONE_TO_MANY relationships where this table
        // is the child table.
        foreach (var parent in tables)
        {
            foreach (var field in parent.Message.Fields.InFieldNumberOrder())
            {
                if (!field.IsRepeated ||
                    !IsMessageField(field) ||
                    field.MessageType != message)
                {
                    continue;
                }

                var relationship = GetRelationshipOptions(field);

                if (relationship?.Type != RelationshipType.OneToMany)
                    continue;

                var parentPrimaryKey =
                    GetPrimaryKey(parent.Message);

                if (parentPrimaryKey == null)
                {
                    Console.WriteLine(
                        $"Warning: {parent.Message.Name} has no primary key.");

                    continue;
                }

                string foreignKeyName = GetForeignKeyName(
                    relationship.ForeignKey,
                    $"{parent.Message.Name}Id");

                AddColumn(
                    columns,
                    columnNames,
                    $"    {Quote(foreignKeyName)} INTEGER NOT NULL");

                foreignKeys.Add(
                    $"    FOREIGN KEY ({Quote(foreignKeyName)}) " +
                    $"REFERENCES {Quote(GetTableName(parent.Message))} " +
                    $"({Quote(GetColumnName(parentPrimaryKey))})");

                Console.WriteLine(
                    $"  One-to-many: {tableName}.{foreignKeyName} -> " +
                    GetTableName(parent.Message));
            }
        }

        if (columns.Count == 0)
        {
            Console.WriteLine(
                $"Warning: {tableName} has no columns.");

            return;
        }

        sql.AppendLine(
            $"CREATE TABLE IF NOT EXISTS {Quote(tableName)} (");

        sql.AppendLine(
            string.Join(",\n", columns.Concat(foreignKeys)));

        sql.AppendLine(");");
        sql.AppendLine();

        foreach (var index in indexes)
        {
            sql.AppendLine(index);
        }

        if (indexes.Count > 0)
            sql.AppendLine();
    }

    // ---------------------------------------------------------
    // Many-to-many relationships
    // ---------------------------------------------------------

    private static void GenerateManyToManyTables(
        MessageDescriptor message,
        List<TableInfo> tables,
        StringBuilder sql)
    {
        string parentTable = GetTableName(message);

        var parentPrimaryKey = GetPrimaryKey(message);

        if (parentPrimaryKey == null)
        {
            Console.WriteLine(
                $"Skipping many-to-many relationships for {message.Name}: " +
                "no primary key.");

            return;
        }

        foreach (var field in message.Fields.InFieldNumberOrder())
        {
            if (!field.IsRepeated ||
                !IsMessageField(field))
            {
                continue;
            }

            var relationship = GetRelationshipOptions(field);

            if (relationship?.Type != RelationshipType.ManyToMany)
                continue;

            var targetMessage = field.MessageType;

            if (!IsDatabaseTable(targetMessage, tables))
            {
                Console.WriteLine(
                    $"Warning: Many-to-many target " +
                    $"{targetMessage.FullName} is not a database table.");

                continue;
            }

            var targetPrimaryKey = GetPrimaryKey(targetMessage);

            if (targetPrimaryKey == null)
            {
                Console.WriteLine(
                    $"Warning: {targetMessage.Name} has no primary key.");

                continue;
            }

            string joinTable = GetForeignKeyName(
                relationship.JoinTable,
                $"{parentTable}_{ToPascalCase(field.Name)}");

            string parentForeignKey = GetForeignKeyName(
                relationship.ForeignKey,
                $"{message.Name}Id");

            string targetForeignKey = GetForeignKeyName(
                relationship.TargetForeignKey,
                $"{targetMessage.Name}Id");

            Console.WriteLine(
                $"Generating many-to-many table: {joinTable}");

            var definitions = new List<string>
            {
                "    `Id` INTEGER PRIMARY KEY AUTOINCREMENT",

                $"    {Quote(parentForeignKey)} INTEGER NOT NULL",

                $"    {Quote(targetForeignKey)} INTEGER NOT NULL",

                "    `Position` INTEGER NOT NULL",

                $"    UNIQUE ({Quote(parentForeignKey)}, `Position`)",

                $"    FOREIGN KEY ({Quote(parentForeignKey)}) " +
                $"REFERENCES {Quote(parentTable)} " +
                $"({Quote(GetColumnName(parentPrimaryKey))})",

                $"    FOREIGN KEY ({Quote(targetForeignKey)}) " +
                $"REFERENCES {Quote(GetTableName(targetMessage))} " +
                $"({Quote(GetColumnName(targetPrimaryKey))})"
            };

            sql.AppendLine(
                $"CREATE TABLE IF NOT EXISTS {Quote(joinTable)} (");

            sql.AppendLine(
                string.Join(",\n", definitions));

            sql.AppendLine(");");
            sql.AppendLine();

            // Index the target FK for reverse lookups.
            sql.AppendLine(
                $"CREATE INDEX IF NOT EXISTS " +
                $"{Quote($"IX_{joinTable}_{targetForeignKey}")} " +
                $"ON {Quote(joinTable)} ({Quote(targetForeignKey)});");

            sql.AppendLine();
        }
    }

    // ---------------------------------------------------------
    // Repeated primitive collections
    // ---------------------------------------------------------

    private static void GenerateRepeatedPrimitiveTables(
        MessageDescriptor message,
        StringBuilder sql)
    {
        string parentTable = GetTableName(message);

        var primaryKey = GetPrimaryKey(message);

        if (primaryKey == null)
        {
            Console.WriteLine(
                $"Skipping collections for {message.Name}: no primary key.");

            return;
        }

        string parentId = GetColumnName(primaryKey);

        foreach (var field in message.Fields.InFieldNumberOrder())
        {
            if (!field.IsRepeated ||
                IsMessageField(field))
            {
                continue;
            }

            string collectionTable =
                $"{parentTable}_{ToPascalCase(field.Name)}";

            string foreignKey =
                $"{message.Name}Id";

            string valueType =
                SqliteTypeMapper.GetSqlType(field);

            Console.WriteLine(
                $"Generating collection table: {collectionTable}");

            var definitions = new List<string>
            {
                "    `Id` INTEGER PRIMARY KEY AUTOINCREMENT",

                $"    {Quote(foreignKey)} INTEGER NOT NULL",

                "    `Position` INTEGER NOT NULL",

                $"    `Value` {valueType} NOT NULL",

                $"    UNIQUE ({Quote(foreignKey)}, `Position`)",

                $"    FOREIGN KEY ({Quote(foreignKey)}) " +
                $"REFERENCES {Quote(parentTable)} ({Quote(parentId)})"
            };

            sql.AppendLine(
                $"CREATE TABLE IF NOT EXISTS {Quote(collectionTable)} (");

            sql.AppendLine(
                string.Join(",\n", definitions));

            sql.AppendLine(");");
            sql.AppendLine();

            sql.AppendLine(
                $"CREATE INDEX IF NOT EXISTS " +
                $"{Quote($"IX_{collectionTable}_{foreignKey}")} " +
                $"ON {Quote(collectionTable)} ({Quote(foreignKey)});");

            sql.AppendLine();
        }
    }

    // ---------------------------------------------------------
    // Helpers
    // ---------------------------------------------------------

    private static void AddColumn(
        List<string> columns,
        HashSet<string> columnNames,
        string definition)
    {
        // Extract the identifier between the first pair of backticks.
        int start = definition.IndexOf('`') + 1;
        int end = definition.IndexOf('`', start);

        if (start <= 0 || end < 0)
            throw new InvalidOperationException(
                $"Could not extract column name from: {definition}");

        string columnName =
            definition[start..end];

        if (!columnNames.Add(columnName))
        {
            Console.WriteLine(
                $"Warning: Duplicate column '{columnName}' skipped.");

            return;
        }

        columns.Add(definition);
    }
}
