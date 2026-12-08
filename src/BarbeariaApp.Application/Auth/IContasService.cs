namespace BarbeariaApp.Application.Auth;

public interface IContasService
{
    Task<ResultadoRegistro> RegistrarClienteAsync(RegistroDto dados);

    /// <summary>Devolve null quando o e-mail ou a senha não conferem, ou a conta está bloqueada.</summary>
    Task<UsuarioDto?> ValidarLoginAsync(LoginDto dados);
}
