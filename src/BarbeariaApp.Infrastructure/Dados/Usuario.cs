using Microsoft.AspNetCore.Identity;

namespace BarbeariaApp.Infrastructure.Dados;

public class Usuario : IdentityUser<Guid>
{
    public string Nome { get; set; } = "";
    public DateTime CriadoEm { get; set; } = DateTime.UtcNow;
}
