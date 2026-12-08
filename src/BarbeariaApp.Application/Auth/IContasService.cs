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

    /// <summary>
    /// Papéis atuais da conta, ou null se ela não existe mais ou se o carimbo mudou
    /// (a pessoa saiu de todas as sessões, trocou a senha ou a conta foi assumida pelo dono do e-mail).
    /// </summary>
    Task<IReadOnlyList<string>?> ConferirSessaoAsync(Guid id, string carimbo);

    /// <summary>Encerra todas as sessões abertas da conta.</summary>
    Task SairDeTodasAsync(Guid id);
}
