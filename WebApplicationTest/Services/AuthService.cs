using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using WebApplicationTest.Models;

namespace WebApplicationTest.Services
{
    public class AuthService : IAuthService
    {
        private readonly IConfiguration _configuration;

        public AuthService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        private string WhatIsThisRole(int idRole)
        {
            string roleName = string.Empty;
            switch (idRole)
            {
                case 1:
                    roleName = "student";
                    break;
                case 2:
                    roleName = "teacher";
                    break;
                case 3:
                    roleName = "admin";
                    break;
                default:
                    roleName = "pending";
                    break;
            }
            return roleName;
        }

        public string GenerateJwtToken(User user)
        {
            //загрузим настройки из appsrttings
            var jwtSettings = _configuration.GetSection("JwtSettings").Get<JwtSettings>();

            //клеймы доп. инфо. поступающая вместе с ключом. Она вся не обезательна
            var claims = new[]
            {
                new Claim(ClaimTypes.Name, user.userlogin),
                new Claim(ClaimTypes.NameIdentifier, user.userid.ToString()),
                new Claim(ClaimTypes.Role, WhatIsThisRole(user.roleid)),
                new Claim(ClaimTypes.GivenName, user.firstname),
                new Claim(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            };
            //генерируем ключ
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.Secret));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            //создаём токен
            var token = new JwtSecurityToken
            (
                issuer: jwtSettings.Issuer,
                audience: jwtSettings.Audience,
                claims: claims,
                expires: DateTime.Now.AddMinutes(jwtSettings.ExpirationMinutes),
                signingCredentials: creds

            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }

}
