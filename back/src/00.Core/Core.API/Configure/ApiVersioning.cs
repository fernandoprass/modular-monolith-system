using Shared.Infrastructure.Configurations;

namespace Core.API.Configure;

// The module generator copies this adapter until it registers shared startup directly.
internal static class ApiVersioning
{
   public static void Configure(WebApplicationBuilder builder) =>
      builder.Services.AddSharedApiVersioning();
}
