using MiniHttpServer.Framework.Configuration;
using MiniHttpServer.ORM;
using Npgsql;

namespace MiniHttpServer.Services.Data;

internal static class BangDatabase
{
    public static string ConnectionString => ConfigurationManager.Instance.Settings.ConnectionString;
    private static readonly NpgsqlDataSource Pool = NpgsqlDataSource.Create(ConnectionString);
    public static ValueTask<NpgsqlConnection> OpenAsync(CancellationToken token = default) => Pool.OpenConnectionAsync(token);

    public static NpgsqlCommand Command(NpgsqlConnection connection, string sql, params (string Name, object? Value)[] parameters)
    {
        var command = new NpgsqlCommand(sql, connection);
        foreach (var (name, value) in parameters)
            command.Parameters.AddWithValue(name, value ?? DBNull.Value);
        return command;
    }

    public static async Task<IReadOnlyList<T>> Query<T>(string sql, params (string Name, object? Value)[] parameters) where T : class, new()
    {
        await using var connection = await BangDatabase.OpenAsync();
        await using var command = Command(connection, sql, parameters);
        await using var reader = await command.ExecuteReaderAsync();
        return await OrmContext.ReadRowsAsync<T>(reader, default);
    }
}
