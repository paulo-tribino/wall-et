using System.IdentityModel.Tokens.Jwt;
using System.Text;
using Infrastructure.Configurations;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Infrastructure.Authentication
{
    public class JwtBearerOptionsSetup : IConfigureNamedOptions<JwtBearerOptions>
    {
        private const string InvalidUserIdMessage = "The token does not contain a valid user ID.";

        private readonly JwtConfigurations _jwtConfigurations;

        public JwtBearerOptionsSetup(IOptions<JwtConfigurations> jwtConfigurations)
        {
            _jwtConfigurations = jwtConfigurations.Value;
        }

        public void Configure(JwtBearerOptions options)
        {
            Configure(JwtBearerDefaults.AuthenticationScheme, options);
        }

        public void Configure(string? name, JwtBearerOptions options)
        {
            options.MapInboundClaims = false;

            options.TokenValidationParameters = new()
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer = _jwtConfigurations.Issuer,
                ValidAudience = _jwtConfigurations.Audience,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtConfigurations.SecretKey))
            };

            options.Events = new JwtBearerEvents
            {
                OnTokenValidated = ValidateUserIdAsync
            };
        }

        private static Task ValidateUserIdAsync(TokenValidatedContext context)
        {
            var subject = context.Principal?.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;

            if (!Guid.TryParse(subject, out var userId) || userId == Guid.Empty)
            {
                context.Fail(InvalidUserIdMessage);
            }

            return Task.CompletedTask;
        }
    }
}
