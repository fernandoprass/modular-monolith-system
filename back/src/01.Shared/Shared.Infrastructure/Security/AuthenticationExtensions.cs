using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Shared.Domain;
using Shared.Domain.Security;
using System.Security.Claims;
using System.Text;

namespace Shared.Infrastructure.Security;

public static class AuthenticationExtensions
{
   public static IServiceCollection AddSharedAuthentication(
      this IServiceCollection services, IConfiguration configuration, bool useRawClaims = false)
   {
      var secret = JwtConfiguration.GetRequiredSecret(configuration["Jwt:Secret"]);
      var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));

      services.TryAddSingleton(TimeProvider.System);
      services.AddAuthorization();
      services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
      {
         options.MapInboundClaims = !useRawClaims;
         options.TokenValidationParameters = new TokenValidationParameters
         {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = SharedConst.Security.Claim.Issuer,
            ValidAudience = SharedConst.Security.Claim.Audience,
            IssuerSigningKey = signingKey,
            NameClaimType = useRawClaims ? JwtRegisteredClaimNames.Sub : ClaimsIdentity.DefaultNameClaimType,
            RoleClaimType = useRawClaims ? SharedConst.Security.Claim.Role : ClaimsIdentity.DefaultRoleClaimType
         };
      });

      services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
         .Configure<TimeProvider>((options, clock) =>
         {
            // IdentityModel uses the system clock internally. Keep its default validator on that path.
            if (clock == TimeProvider.System) return;

            options.TokenValidationParameters.LifetimeValidator = (notBefore, expires, _, parameters) =>
            {
               var now = clock.GetUtcNow().UtcDateTime;
               return expires.HasValue && now - expires.Value <= parameters.ClockSkew &&
                  (!notBefore.HasValue || (notBefore.Value <= expires.Value && notBefore.Value - now <= parameters.ClockSkew));
            };
         });

      return services;
   }
}
