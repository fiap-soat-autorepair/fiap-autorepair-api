using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace Fiap.Workshop.FunctionalTests.Fixtures;

public static class TestTokens
{
    public static string Staff(ApiFactory factory, string role, Guid? userId = null) => Create(factory,
    [
        new Claim(ClaimTypes.NameIdentifier, (userId ?? Guid.NewGuid()).ToString()),
        new Claim(ClaimTypes.Email, "staff@example.com"),
        new Claim(ClaimTypes.Role, role)
    ]);

    public static string Customer(ApiFactory factory, Guid? customerId = null)
    {
        var id = (customerId ?? Guid.NewGuid()).ToString();

        return Create(factory,
        [
            new Claim("sub", id),
            new Claim("role", "Customer"),
            new Claim("customer_id", id)
        ]);
    }

    private static string Create(ApiFactory factory, IEnumerable<Claim> claims)
    {
        var configuration = factory.Services.GetRequiredService<IConfiguration>();
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(configuration["Jwt:SecretKey"]!));

        var token = new JwtSecurityToken(
            issuer: configuration["Jwt:Issuer"],
            audience: configuration["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(5),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
