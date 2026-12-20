using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using TaskTracker.Api.Models;

namespace TaskTracker.Api.Security;

// Creates the signed access tokens and describes how incoming ones are checked.
public sealed class TokenIssuer
{
    private const string Name = "tasktracker";
    private const int MinKeyBytes = 32;
    public static readonly TimeSpan Lifetime = TimeSpan.FromHours(1);

    private readonly SymmetricSecurityKey _key;

    public TokenIssuer(IConfiguration configuration, ILogger<TokenIssuer> logger)
    {
        var configured = configuration["Auth:SigningKey"];
        if (string.IsNullOrEmpty(configured))
        {
            // Nothing secret is shipped with the application: without a configured key
            // a random one is used, which only lives as long as this process.
            logger.LogWarning(
                "Auth:SigningKey is not set. A temporary key is used, so everyone is signed out when the app restarts.");
            _key = new SymmetricSecurityKey(RandomNumberGenerator.GetBytes(MinKeyBytes));
            return;
        }

        var bytes = Encoding.UTF8.GetBytes(configured);
        if (bytes.Length < MinKeyBytes)
        {
            throw new InvalidOperationException($"Auth:SigningKey must have at least {MinKeyBytes} bytes.");
        }

        _key = new SymmetricSecurityKey(bytes);
    }

    public TokenValidationParameters ValidationParameters => new()
    {
        ValidIssuer = Name,
        ValidAudience = Name,
        IssuerSigningKey = _key,
        ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
        ClockSkew = TimeSpan.FromSeconds(30),
        NameClaimType = JwtRegisteredClaimNames.Name
    };

    public string Issue(User user) => new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
    {
        Issuer = Name,
        Audience = Name,
        Subject = new ClaimsIdentity(
        [
            new Claim(JwtRegisteredClaimNames.Sub, user.Id),
            new Claim(JwtRegisteredClaimNames.Name, user.DisplayName)
        ]),
        Expires = DateTime.UtcNow + Lifetime,
        SigningCredentials = new SigningCredentials(_key, SecurityAlgorithms.HmacSha256)
    });
}
