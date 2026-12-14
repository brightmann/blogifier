using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.Repositories;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using System.Collections.Generic;
using System.Xml.Linq;

namespace Blogifier.Data;

// Persists ASP.NET Core Data Protection keys in Postgres so login cookies
// keep working across container instances and cold starts on hosts with an
// ephemeral filesystem (e.g. Vercel container functions).
public static class DataProtectionPostgresExtensions
{
  public static IDataProtectionBuilder PersistKeysToPostgres(this IDataProtectionBuilder builder, string connectionString)
  {
    builder.Services.Configure<KeyManagementOptions>(options => options.XmlRepository = new PostgresXmlRepository(connectionString));
    return builder;
  }

  private sealed class PostgresXmlRepository(string connectionString) : IXmlRepository
  {
    private const string TableName = "blogifier_data_protection_keys";
    private readonly string _connectionString = connectionString;
    private readonly object _sync = new();
    private volatile bool _tableReady;

    public IReadOnlyCollection<XElement> GetAllElements()
    {
      EnsureTable();
      var elements = new List<XElement>();
      using var connection = new NpgsqlConnection(_connectionString);
      connection.Open();
      using var command = new NpgsqlCommand($"SELECT xml FROM {TableName} ORDER BY id", connection);
      using var reader = command.ExecuteReader();
      while (reader.Read())
      {
        elements.Add(XElement.Parse(reader.GetString(0)));
      }
      return elements;
    }

    public void StoreElement(XElement element, string friendlyName)
    {
      EnsureTable();
      using var connection = new NpgsqlConnection(_connectionString);
      connection.Open();
      using var command = new NpgsqlCommand(
        $"INSERT INTO {TableName} (friendly_name, xml) VALUES (@friendly_name, @xml)", connection);
      command.Parameters.AddWithValue("friendly_name", friendlyName ?? string.Empty);
      command.Parameters.AddWithValue("xml", element.ToString(SaveOptions.DisableFormatting));
      command.ExecuteNonQuery();
    }

    private void EnsureTable()
    {
      if (_tableReady) return;
      lock (_sync)
      {
        if (_tableReady) return;
        using var connection = new NpgsqlConnection(_connectionString);
        connection.Open();
        using var command = new NpgsqlCommand(
          $"CREATE TABLE IF NOT EXISTS {TableName} (id SERIAL PRIMARY KEY, friendly_name TEXT NOT NULL, xml TEXT NOT NULL)",
          connection);
        command.ExecuteNonQuery();
        _tableReady = true;
      }
    }
  }
}
