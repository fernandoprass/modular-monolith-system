using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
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

      return services;
   }
}
