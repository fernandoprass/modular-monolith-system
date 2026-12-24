using Shared.Infrastructure.Security;

namespace Core.API.Configure;

// The module generator copies this adapter until it registers shared startup directly.
internal static class JwtAuthentication
{
   public static void Configure(WebApplicationBuilder builder) =>
      builder.Services.AddSharedAuthentication(builder.Configuration, useRawClaims: true);
}
