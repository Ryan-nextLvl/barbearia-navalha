using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace BarbeariaApp.Application.Auth;

public class RegistroDto
{
    [Required(ErrorMessage = "Informe seu nome.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "O nome precisa de pelo menos 2 letras.")]
    public string Nome { get; set; } = "";

    [Required(ErrorMessage = "Informe seu e-mail.")]
    [EmailAddress(ErrorMessage = "Esse e-mail não parece válido.")]
    [StringLength(256, ErrorMessage = "E-mail longo demais.")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Informe seu telefone.")]
    [Phone(ErrorMessage = "Use só números, espaços, parênteses e traço.")]
    [StringLength(20, ErrorMessage = "Telefone longo demais.")]
    public string Telefone { get; set; } = "";

    [Required(ErrorMessage = "Crie uma senha.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "A senha precisa de pelo menos 8 caracteres.")]
    [RegularExpression(@"^(?=.*[a-z])(?=.*\d).*$", ErrorMessage = "A senha precisa de uma letra minúscula e um número.")]
    public string Senha { get; set; } = "";
}

public class LoginDto
{
    [Required(ErrorMessage = "Informe seu e-mail.")]
    [EmailAddress(ErrorMessage = "Esse e-mail não parece válido.")]
    [StringLength(256, ErrorMessage = "E-mail longo demais.")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Informe sua senha.")]
    [StringLength(100, ErrorMessage = "Senha longa demais.")]
    public string Senha { get; set; } = "";
}

public class GoogleDto
{
    [Required, StringLength(4096)]
    public string Credencial { get; set; } = "";
}

public record OpcoesDeLogin(string? GoogleClientId);

public record UsuarioDto(Guid Id, string Nome, string Email, IReadOnlyList<string> Papeis)
{
    /// <summary>Resumo do carimbo de segurança da conta; muda quando a conta sai de todas as sessões.</summary>
    [JsonIgnore]
    public string Carimbo { get; init; } = "";
}

public record SessaoDto(string Token, DateTime ExpiraEm, UsuarioDto Usuario);

public record ResultadoRegistro(UsuarioDto? Usuario, bool EmailEmUso, IReadOnlyList<string> Erros);
