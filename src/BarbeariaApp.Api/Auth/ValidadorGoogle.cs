using Google.Apis.Auth;

namespace BarbeariaApp.Api.Auth;

public record GoogleOpcoes(string? ClientId);

public record ContaGoogle(string Id, string Email, string Nome);

public interface IValidadorGoogle
{
    /// <summary>Devolve null se o comprovante do Google não for válido para este site.</summary>
    Task<ContaGoogle?> ValidarAsync(string credencial);
}

public class ValidadorGoogle(GoogleOpcoes opcoes) : IValidadorGoogle
{
    public async Task<ContaGoogle?> ValidarAsync(string credencial)
    {
        if (opcoes.ClientId is null)
            return null;

        try
        {
            // Confere assinatura, validade, emissor e se o token foi feito para o nosso Client ID.
            var dados = await GoogleJsonWebSignature.ValidateAsync(credencial,
                new GoogleJsonWebSignature.ValidationSettings { Audience = [opcoes.ClientId] });

            return dados.EmailVerified
                ? new ContaGoogle(dados.Subject, dados.Email, dados.Name ?? dados.Email)
                : null;
        }
        catch (InvalidJwtException)
        {
            return null;
        }
    }
}
