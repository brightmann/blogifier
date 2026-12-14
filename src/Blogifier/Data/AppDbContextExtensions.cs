using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Blogifier.Data;

public static class AppDbContextExtensions
{

  public static IServiceCollection AddDbContext(this IServiceCollection services, IWebHostEnvironment environment, IConfiguration configuration)
  {
    var section = configuration.GetSection("Blogifier");
    var provider = section.GetValue<string>("DbProvider");
    var connectionString = section.GetValue<string>("ConnString");

    if ("Sqlite".Equals(provider, StringComparison.OrdinalIgnoreCase))
    {
      if (string.IsNullOrWhiteSpace(connectionString)) connectionString = "Data Source=App_Data/blogifier.db";
      var sonnectionStringBuilder = new SqliteConnectionStringBuilder(connectionString);
      var dataSourcePath = Path.Combine(environment.ContentRootPath, sonnectionStringBuilder.DataSource);
      var dataSourceDirectory = Path.GetDirectoryName(dataSourcePath);
      if (!string.IsNullOrEmpty(dataSourceDirectory) && !Directory.Exists(dataSourceDirectory)) Directory.CreateDirectory(dataSourceDirectory);
      services.AddDbContext<AppDbContext, SqliteDbContext>(o => o.UseSqlite(sonnectionStringBuilder.ToString()));
    }
    else if ("SqlServer".Equals(provider, StringComparison.OrdinalIgnoreCase))
    {
      services.AddDbContext<AppDbContext, SqlServerDbContext>(o => o.UseSqlServer(connectionString));
    }
    else if ("MySql".Equals(provider, StringComparison.OrdinalIgnoreCase))
    {
      var version = ServerVersion.AutoDetect(connectionString);
      services.AddDbContext<AppDbContext, MySqlDbContext>(o => o.UseMySql(connectionString, version));
    }
    else if ("Postgres".Equals(provider, StringComparison.OrdinalIgnoreCase))
    {
      connectionString = ResolvePostgresConnectionString(connectionString, configuration);
      services.AddDbContext<AppDbContext, PostgresDbContext>(o => o.UseNpgsql(connectionString));
    }
    else
    {
      throw new Exception($"Unsupported provider: {provider}");
    }

    if (environment.IsDevelopment())
    {
      services.AddDatabaseDeveloperPageExceptionFilter();
    }
    return services;
  }


  // Falls back to the URL environment variables set by the Vercel Neon/Postgres
  // integrations when Blogifier:ConnString is not configured directly.
  public static string ResolvePostgresConnectionString(string? connectionString, IConfiguration configuration)
  {
    if (string.IsNullOrWhiteSpace(connectionString))
    {
      connectionString = configuration["DATABASE_URL_UNPOOLED"]
        ?? configuration["POSTGRES_URL_NON_POOLING"]
        ?? configuration["DATABASE_URL"]
        ?? configuration["POSTGRES_URL"];
    }
    if (string.IsNullOrWhiteSpace(connectionString))
      throw new InvalidOperationException("PostgreSQL connection string is missing: set Blogifier:ConnString or DATABASE_URL.");
    if (Uri.TryCreate(connectionString, UriKind.Absolute, out var databaseUri) &&
        (databaseUri.Scheme == "postgresql" || databaseUri.Scheme == "postgres"))
    {
      var login = databaseUri.UserInfo.Split(':', 2);
      if (login.Length != 2) throw new InvalidOperationException("PostgreSQL URL requires a username and password.");
      var pg = new Npgsql.NpgsqlConnectionStringBuilder
      {
        Host = databaseUri.Host,
        Port = databaseUri.Port > 0 ? databaseUri.Port : 5432,
        Database = Uri.UnescapeDataString(databaseUri.AbsolutePath.TrimStart('/')),
        Username = Uri.UnescapeDataString(login[0]),
        Password = Uri.UnescapeDataString(login[1]),
        SslMode = Npgsql.SslMode.VerifyFull
      };
      connectionString = pg.ConnectionString;
    }
    return connectionString;
  }

  public static async Task<WebApplication> RunDbContextMigrateAsync(this WebApplication app)
  {
    using (var scope = app.Services.CreateScope())
    {
      var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
      if (dbContext.Database.GetPendingMigrations().Any())
      {
        await dbContext.Database.MigrateAsync();
      }
    }
    return app;
  }
}
