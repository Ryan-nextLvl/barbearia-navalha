using System.Security.Claims;
using BarbeariaApp.Application.Auth;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace BarbeariaApp.Api.Auth;

public class TokenService(JwtOpcoes opcoes)
{
    public SessaoDto Criar(UsuarioDto usuario)
    {
        var expira = DateTime.UtcNow.Add(opcoes.Validade);
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, usuario.Id.ToString()),
            new(JwtRegisteredClaimNames.Name, usuario.Nome),
            new(JwtRegisteredClaimNames.Email, usuario.Email),
            new("carimbo", usuario.Carimbo)
        };
        claims.AddRange(usuario.Papeis.Select(p => new Claim("role", p)));

        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = opcoes.Emissor,
            Audience = opcoes.Publico,
            Subject = new ClaimsIdentity(claims),
            Expires = expira,
            SigningCredentials = new SigningCredentials(opcoes.Chave, SecurityAlgorithms.HmacSha256)
        });

        return new SessaoDto(token, expira, usuario);
    }
}
