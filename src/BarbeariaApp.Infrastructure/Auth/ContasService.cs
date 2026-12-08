using BarbeariaApp.Application.Auth;
using BarbeariaApp.Domain;
using BarbeariaApp.Infrastructure.Dados;
using Microsoft.AspNetCore.Identity;

namespace BarbeariaApp.Infrastructure.Auth;

public class ContasService(UserManager<Usuario> usuarios) : IContasService
{
    public async Task<ResultadoRegistro> RegistrarClienteAsync(RegistroDto dados)
    {
        var email = dados.Email.Trim();
        if (await usuarios.FindByEmailAsync(email) is not null)
            return new(null, true, []);

        var usuario = new Usuario
        {
            UserName = email,
            Email = email,
            Nome = dados.Nome.Trim(),
            PhoneNumber = dados.Telefone.Trim()
        };

        var criado = await usuarios.CreateAsync(usuario, dados.Senha);
        if (!criado.Succeeded)
            return new(null, false, criado.Errors.Select(e => e.Description).ToList());

        // Cadastro público sempre vira Cliente; Admin só nasce pela configuração do servidor.
        await usuarios.AddToRoleAsync(usuario, Papeis.Cliente);
        return new(await MontarAsync(usuario), false, []);
    }

    public async Task<UsuarioDto?> ValidarLoginAsync(LoginDto dados)
    {
        var usuario = await usuarios.FindByEmailAsync(dados.Email.Trim());
        if (usuario is null || await usuarios.IsLockedOutAsync(usuario))
            return null;

        if (!await usuarios.CheckPasswordAsync(usuario, dados.Senha))
        {
            await usuarios.AccessFailedAsync(usuario);
            return null;
        }

        await usuarios.ResetAccessFailedCountAsync(usuario);
        return await MontarAsync(usuario);
    }

    private async Task<UsuarioDto> MontarAsync(Usuario u) =>
        new(u.Id, u.Nome, u.Email!, (await usuarios.GetRolesAsync(u)).ToList());
}
