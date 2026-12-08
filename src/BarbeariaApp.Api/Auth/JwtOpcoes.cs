using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace BarbeariaApp.Api.Auth;

public record JwtOpcoes(string Emissor, string Publico, SymmetricSecurityKey Chave, TimeSpan Validade)
{
    public static JwtOpcoes Ler(IConfiguration config)
    {
        var chave = config["Jwt:Chave"];
        if (string.IsNullOrEmpty(chave) || Encoding.UTF8.GetByteCount(chave) < 32)
            throw new InvalidOperationException(
                "Defina Jwt:Chave com pelo menos 32 caracteres (dotnet user-secrets ou variável Jwt__Chave).");

        return new JwtOpcoes(
            config["Jwt:Emissor"] ?? "BarbeariaApp",
            config["Jwt:Publico"] ?? "BarbeariaApp",
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(chave)),
            TimeSpan.FromHours(config.GetValue("Jwt:ValidadeHoras", 8)));
    }
}
