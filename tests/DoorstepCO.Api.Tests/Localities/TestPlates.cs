using Microsoft.Data.Sqlite;

namespace DoorstepCO.Api.Tests.Localities;

/// <summary>
/// Temporary folder with a small plate database of fake addresses.
/// </summary>
public sealed class TestPlates : IDisposable
{
    public TestPlates()
    {
        Folder = Directory.CreateTempSubdirectory("doorstep-tests-").FullName;
        DatabasePath = Path.Combine(Folder, "placas.db");
        using var connection = new SqliteConnection($"Data Source={DatabasePath};Pooling=False");
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            CREATE TABLE placas (via TEXT, cruce TEXT, placa INTEGER, sur INTEGER, este INTEGER,
                localidad INTEGER, dudosa INTEGER, codigo_postal INTEGER, PRIMARY KEY (via, cruce, placa, sur, este)) WITHOUT ROWID;
            INSERT INTO placas VALUES
                ('KR200', '300A', 10, 0, 0, 11, 0, 111111),
                ('KR200', '300A', 10, 1, 0, 5, 1, NULL),
                ('KR200', '301', 12, 0, 1, 8, 0, 110811),
                ('KR210', '300', 1, 0, 0, 5, 0, 110511),
                ('KR210', '300', 3, 0, 0, 7, 0, 110711),
                ('KR210', '300', 5, 0, 0, 7, 0, 110711);
            """;
        command.ExecuteNonQuery();
    }

    public string Folder { get; }

    public string DatabasePath { get; }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        Directory.Delete(Folder, recursive: true);
    }
}
