using Microsoft.Data.Sqlite;

namespace GameEngine.Data;

public static class DatabaseInitializer
{
    public static void Initialize(
        string databasePath,
        string schemaPath)
    {
        if (File.Exists(databasePath))
        {
            Console.WriteLine("Database already exists. Skipping initialization.");
            return;
        }

        if (!File.Exists(schemaPath))
        {
            throw new FileNotFoundException(
                "Database schema file not found.",
                schemaPath);
        }

        Directory.CreateDirectory(
            Path.GetDirectoryName(databasePath)!);

        string schema = File.ReadAllText(schemaPath);

        using var connection = new SqliteConnection(
            $"Data Source={databasePath}");

        connection.Open();

        using var command = connection.CreateCommand();
        command.CommandText = schema;
        command.ExecuteNonQuery();
    }
}
