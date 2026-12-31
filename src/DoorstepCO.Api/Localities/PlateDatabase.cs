using DoorstepCO.Core.Localities;
using Microsoft.Data.Sqlite;

namespace DoorstepCO.Api.Localities;

/// <summary>
/// Read-only access to placas.db: every plate of Bogotá's cadastre with its official locality and postal code.
/// </summary>
internal sealed class PlateDatabase
{
    private const string FindPlatesSql =
        "SELECT placa, sur, este, localidad, dudosa, codigo_postal FROM placas WHERE via = $road AND cruce = $cross";

    private const string FindBlocksSql = """
        SELECT cruce, sur, este, localidad, MAX(plates)
        FROM (
            SELECT cruce, sur, este, localidad, COUNT(*) AS plates
            FROM placas WHERE via = $road
            GROUP BY cruce, sur, este, localidad)
        GROUP BY cruce, sur, este
        """;

    private readonly string _connectionString;

    public PlateDatabase(string path)
    {
        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"The plate database was not found at '{path}'.", path);
        }

        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = path,
            Mode = SqliteOpenMode.ReadOnly,
        }.ToString();
    }

    /// <summary>
    /// Returns the plates at a crossing, with roads written as in <see cref="AddressKey"/>.
    /// </summary>
    public IReadOnlyList<Plate> FindPlates(string road, string cross)
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = FindPlatesSql;
        command.Parameters.AddWithValue("$road", road);
        command.Parameters.AddWithValue("$cross", cross);

        using var reader = command.ExecuteReader();
        var plates = new List<Plate>();
        while (reader.Read())
        {
            plates.Add(new Plate(
                reader.GetInt32(0),
                reader.GetBoolean(1),
                reader.GetBoolean(2),
                (Locality)reader.GetInt32(3),
                reader.GetBoolean(4),
                reader.IsDBNull(5) ? null : reader.GetString(5)));
        }

        return plates;
    }

    /// <summary>
    /// Returns the blocks of a road, each with the locality of most of its plates.
    /// </summary>
    public IReadOnlyList<Block> FindBlocks(string road)
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = FindBlocksSql;
        command.Parameters.AddWithValue("$road", road);

        using var reader = command.ExecuteReader();
        var blocks = new List<Block>();
        while (reader.Read())
        {
            blocks.Add(new Block(
                reader.GetString(0), reader.GetBoolean(1), reader.GetBoolean(2), (Locality)reader.GetInt32(3)));
        }

        return blocks;
    }
}
