using Microsoft.AspNetCore.DataProtection;
using Blogifier.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;
using System.IO;

namespace Blogifier.Caches;

public static class CacheExtensions
{
  public static IServiceCollection AddCache(this IServiceCollection services, IWebHostEnvironment environment, IConfiguration configuration)
  {
    var redisConnectionString = configuration.GetSection("Blogifier:Redis").Value;
    if (string.IsNullOrEmpty(redisConnectionString))
    {
      services.AddDistributedMemoryCache();
      var provider = configuration.GetSection("Blogifier").GetValue<string>("DbProvider");
      if ("Postgres".Equals(provider, System.StringComparison.OrdinalIgnoreCase))
      {
        // Containers have no durable filesystem: keep login keys in the same Postgres database.
        var connectionString = AppDbContextExtensions.ResolvePostgresConnectionString(
          configuration.GetSection("Blogifier").GetValue<string>("ConnString"), configuration);
        services.AddDataProtection().PersistKeysToPostgres(connectionString);
      }
      else
      {
        var dataProtectionPath = Path.Combine(environment.ContentRootPath, "App_Data", "DataProtection-Keys");
        var dataProtectionDirectory = new DirectoryInfo(dataProtectionPath);
        services.AddDataProtection().PersistKeysToFileSystem(dataProtectionDirectory);
      }
    }
    else
    {
      services.AddStackExchangeRedisCache(options =>
      {
        options.Configuration = redisConnectionString;
        options.InstanceName = "blogifier:";
      });
      var redisConnectionMultiplexer = ConnectionMultiplexer.Connect(redisConnectionString);
      services.AddDataProtection().PersistKeysToStackExchangeRedis(redisConnectionMultiplexer, "DataProtection-Keys");
    }
    return services;
  }
}
