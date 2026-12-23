using System.IO;
using System.Text.Json;
using Atmosphere.Core;
using Microsoft.Data.Sqlite;

namespace Atmosphere.Desktop.Storage;

public sealed class SqliteSettingsStore : ISettingsStore
{
    private static readonly string Folder =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Atmosphere");

    public AppSettings Load()
    {
        using var db = Open();
        using var command = db.CreateCommand();
        command.CommandText = "SELECT json FROM settings WHERE id = 1";
        return command.ExecuteScalar() is string json
            ? JsonSerializer.Deserialize<AppSettings>(json) ?? new() : new();
    }

    public void Save(AppSettings settings)
    {
        using var db = Open();
        using var command = db.CreateCommand();
        command.CommandText = "INSERT OR REPLACE INTO settings (id, json) VALUES (1, $json)";
        command.Parameters.AddWithValue("$json", JsonSerializer.Serialize(settings));
        command.ExecuteNonQuery();
    }

    private static SqliteConnection Open()
    {
        Directory.CreateDirectory(Folder);
        var db = new SqliteConnection($"Data Source={Path.Combine(Folder, "settings.db")}");
        db.Open();
        using var command = db.CreateCommand();
        command.CommandText = "CREATE TABLE IF NOT EXISTS settings (id INTEGER PRIMARY KEY, json TEXT NOT NULL)";
        command.ExecuteNonQuery();
        return db;
    }
}
