namespace BarbeariaApp.Application.Auth;

public interface IContasService
{
    Task<ResultadoRegistro> RegistrarClienteAsync(RegistroDto dados);

    /// <summary>Devolve null quando o e-mail ou a senha não conferem, ou a conta está bloqueada.</summary>
    Task<UsuarioDto?> ValidarLoginAsync(LoginDto dados);

    /// <summary>
    /// Entra com uma conta externa já verificada, criando o cliente se preciso.
    /// O e-mail em Admin:EmailGoogle entra como administrador; os demais
    /// administradores só entram com senha (devolve null).
    /// </summary>
    Task<UsuarioDto?> EntrarComExternoAsync(string provedor, string idNoProvedor, string email, string nome);
}
