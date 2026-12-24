using Asp.Versioning;
using Microsoft.Extensions.DependencyInjection;

namespace Shared.Infrastructure.Configurations;

public static class ApiVersioningExtensions
{
   private const string VersionHeader = "X-Api-Version";

   public static IServiceCollection AddSharedApiVersioning(
      this IServiceCollection services, bool readVersionHeader = true)
   {
      services.AddApiVersioning(options =>
      {
         options.DefaultApiVersion = new ApiVersion(1);
         options.ReportApiVersions = true;
         options.AssumeDefaultVersionWhenUnspecified = true;
         var urlReader = new UrlSegmentApiVersionReader();
         options.ApiVersionReader = readVersionHeader
            ? ApiVersionReader.Combine(urlReader, new HeaderApiVersionReader(VersionHeader))
            : urlReader;
      });

      return services;
   }
}
