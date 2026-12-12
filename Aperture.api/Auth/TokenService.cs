using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Aperture.Domain.Entities;
using Aperture.Infrastructure.Identity;
using Microsoft.IdentityModel.Tokens;

namespace Aperture.Api.Auth
{
    public sealed class JwtOptions
    {
        public string Issuer { get; set; } = "Aperture.Api";
        public string Audience { get; set; } = "Aperture.client";
        public string Key { get; set; } = "";          // 32+ characters
        public int ExpiresHours { get; set; } = 8;

        public SymmetricSecurityKey SigningKey() => new(Encoding.UTF8.GetBytes(Key));
    }

    /// <summary>Builds the signed JWT returned by POST /auth/login.</summary>
    public sealed class TokenService
    {
        private readonly JwtOptions _options;

        public TokenService(JwtOptions options) => _options = options;

        public (string Token, DateTime ExpiresAt) Create(AuthenticatedUser auth)
        {
            var expires = DateTime.UtcNow.AddHours(_options.ExpiresHours);
            var claims = new List<Claim>
            {
                new(JwtRegisteredClaimNames.Sub, auth.UserId),
                new(AppClaims.UserId, auth.UserId),
                new(AppClaims.UserName, auth.ShortName),
                new(AppClaims.FullName, auth.FullName),
                new(ClaimTypes.Role, auth.Role),
                new(AppClaims.BranchId, auth.BranchId.ToString())
            };

            if (auth.CompanyId != null)
            {
                claims.Add(new(AppClaims.CompanyId, auth.CompanyId.Value.ToString()));
                claims.Add(new(AppClaims.CompanyCode, auth.CompanyCode ?? ""));
                claims.Add(new(AppClaims.CompanyName, auth.CompanyName ?? ""));
                claims.Add(new(AppClaims.Plan, auth.PlanCode ?? ""));
            }

            var token = new JwtSecurityToken(
                issuer: _options.Issuer,
                audience: _options.Audience,
                claims: claims,
                expires: expires,
                signingCredentials: new SigningCredentials(_options.SigningKey(), SecurityAlgorithms.HmacSha256));

            return (new JwtSecurityTokenHandler().WriteToken(token), expires);
        }

        public (string Token, DateTime ExpiresAt) Create(ApplicationUser user, string role, Company? company) =>
            Create(new AuthenticatedUser(user.Id, user.ShortName, user.FullName, role, user.BranchId, user.MustChangePassword,
                company?.CompanyId, company?.CompanyCode, company?.CompanyName, company?.PlanCode,
                company?.SubscriptionStart, company?.SubscriptionEnd));
    }
}
