using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Shared.Application.Contracts;
using Shared.Application.Security;
using Shared.Application.Services;
using Shared.Application.Validators;
using Shared.Domain;
using Shared.Domain.Interfaces;
using Shared.Infrastructure.Authorization;
using Shared.Infrastructure.ExceptionHandling;
using Shared.Infrastructure.Messaging;
using Shared.Infrastructure.QueryRepositories;
using Shared.Infrastructure.Repositories;
using Shared.Infrastructure.UoW;
using StackExchange.Redis;

namespace Shared.Infrastructure;

public static class SharedDependencyInjection
{
   public static IServiceCollection AddSharedInfrastructure(
       this IServiceCollection services,
       IConfiguration configuration,
       string connectionString)
   {
      ConfigureDbContext(services, configuration, connectionString);

      services.AddScoped<ISharedUnitOfWork, SharedUnitOfWork>();
      services.AddScoped<ILookupRepository, LookupRepository>();
      services.AddScoped<ILookupQueryRepository, LookupQueryRepository>();
      services.AddScoped<ILookupService, LookupService>();
      services.AddScoped<ILookupValidator, LookupValidator>();
      services.AddScoped<IEventLogger, EventLogger>();

      services.AddScoped(typeof(IBaseRepository<,>), typeof(BaseRepository<,>));
      services.AddScoped(typeof(IBaseRepository<>), typeof(BaseRepository<>));

      services.AddScoped<IParameterRepository, ParameterRepository>();
      services.AddScoped<IParameterOverrideRepository, ParameterOverrideRepository>();
      services.AddScoped<IParameterQueryRepository, ParameterQueryRepository>();

      services.AddScoped<IParameterService, ParameterService>();
      services.AddScoped<IParameterValidator, ParameterValidator>();
      services.AddScoped<IHtmlSanitizer, HtmlSanitizerService>();

      ConfigureRedis(services, configuration);
      RegisterParameterValueCache(services, configuration);
      services.AddScoped<IExceptionSystemLogPublisher, ExceptionSystemLogPublisher>();
      services.AddSharedAuthorization(configuration);

      return services;
   }

   public static IServiceCollection AddSharedAuthorization(
      this IServiceCollection services,
      IConfiguration configuration)
   {
      if (services.Any(service => service.ImplementationType == typeof(PermissionAuthorizationHandler)))
         return services;

      services.AddHttpContextAccessor();
      services.AddHttpClient(IamPermissionClient.ClientName, client => client.Timeout = TimeSpan.FromSeconds(5))
         .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false });
      services.TryAddScoped<IPermissionEvaluator, IamPermissionClient>();
      ConfigureDistributedCache(services, configuration);

      services.AddSingleton<DistributedRolePermissionCache>();
      services.AddSingleton<IRolePermissionCache>(provider => provider.GetRequiredService<DistributedRolePermissionCache>());
      services.AddSingleton<IRolePermissionCacheInvalidator>(provider => provider.GetRequiredService<DistributedRolePermissionCache>());
      services.AddSingleton<IAuthorizationHandler, PermissionAuthorizationHandler>();

      return services;
   }

   private static void ConfigureDbContext(IServiceCollection services, IConfiguration configuration, string connectionString)
   {
      var resolvedConnectionString = !string.IsNullOrEmpty(connectionString) ? connectionString : configuration.GetConnectionString(SharedConst.Database.ConnectionString);

      if (string.IsNullOrWhiteSpace(resolvedConnectionString))
      {
         throw new InvalidOperationException("Shared database connection string is required.");
      }

      services.AddDbContext<SharedDbContext>(options => options.ConfigureApiDatabase(resolvedConnectionString));
   }

   public static DbContextOptionsBuilder ConfigureApiDatabase(this DbContextOptionsBuilder options, string? connectionString)
   {
      // EF logs raw database exceptions before the API handler can sanitize them.
      // Keep the handler's correlated error and avoid duplicate SQL and driver diagnostics.
      return options.UseNpgsql(connectionString)
         .UseSnakeCaseNamingConvention()
         .ConfigureWarnings(warnings => warnings.Ignore(
            CoreEventId.SaveChangesFailed,
            CoreEventId.QueryIterationFailed,
            RelationalEventId.CommandError));
   }

   private static void ConfigureRedis(IServiceCollection services, IConfiguration configuration)
   {
      var redisConnectionString = configuration.GetConnectionString(SharedConst.Redis.ConnectionString);

      if (string.IsNullOrWhiteSpace(redisConnectionString))
      {
         return;
      }

      services.AddSingleton<IConnectionMultiplexer>(_ =>
      {
         var options = ConfigurationOptions.Parse(redisConnectionString);
         return ConnectionMultiplexer.Connect(options);
      });

      services.AddScoped<IEventPublisher, RedisEventPublisher>();
   }

   private static void RegisterParameterValueCache(IServiceCollection services, IConfiguration configuration)
   {
      var redisConnectionString = configuration.GetConnectionString(SharedConst.Redis.ConnectionString);

      if (string.IsNullOrWhiteSpace(redisConnectionString))
      {
         services.AddScoped<IParameterCacheRespository, ParameterNullCacheRepository>();
         return;
      }

      services.AddScoped<IParameterCacheRespository, ParameterRedisCacheRepository>();
   }

   private static void ConfigureDistributedCache(IServiceCollection services, IConfiguration configuration)
   {
      var redisConnectionString = configuration.GetConnectionString(SharedConst.Redis.ConnectionString);

      if (string.IsNullOrWhiteSpace(redisConnectionString))
      {
         throw new InvalidOperationException("Redis connection string is required for distributed cache.");
      }

      services.AddStackExchangeRedisCache(options =>
      {
         options.Configuration = redisConnectionString;
      });
   }
}
