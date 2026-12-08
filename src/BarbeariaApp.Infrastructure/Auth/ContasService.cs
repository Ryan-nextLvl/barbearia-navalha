using BarbeariaApp.Application.Auth;
using BarbeariaApp.Domain;
using BarbeariaApp.Infrastructure.Dados;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;

namespace BarbeariaApp.Infrastructure.Auth;

public class ContasService(UserManager<Usuario> usuarios, IConfiguration config) : IContasService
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

    public async Task<UsuarioDto?> EntrarComExternoAsync(string provedor, string idNoProvedor, string email, string nome)
    {
        // Só o e-mail escolhido na configuração do servidor vira administrador pelo Google.
        var dono = string.Equals(email, config["Admin:EmailGoogle"], StringComparison.OrdinalIgnoreCase);
        var usuario = await usuarios.FindByLoginAsync(provedor, idNoProvedor);
        if (usuario is null)
        {
            usuario = await usuarios.FindByEmailAsync(email);
            if (usuario is null)
            {
                usuario = new Usuario
                {
                    UserName = email,
                    Email = email,
                    EmailConfirmed = true,
                    Nome = nome.Length > 100 ? nome[..100] : nome
                };
                if (!(await usuarios.CreateAsync(usuario)).Succeeded)
                    return null;
                await usuarios.AddToRoleAsync(usuario, Papeis.Cliente);
            }
            else if (!dono && await usuarios.IsInRoleAsync(usuario, Papeis.Admin))
            {
                return null;
            }
            else if (!usuario.EmailConfirmed)
            {
                // O cadastro por senha não prova a posse do e-mail; o Google prova.
                // A senha antiga é apagada para ninguém que a criou antes continuar com acesso.
                await usuarios.RemovePasswordAsync(usuario);
                usuario.EmailConfirmed = true;
                await usuarios.UpdateAsync(usuario);
            }

            if (!(await usuarios.AddLoginAsync(usuario, new UserLoginInfo(provedor, idNoProvedor, provedor))).Succeeded)
                return null;
        }

        var admin = await usuarios.IsInRoleAsync(usuario, Papeis.Admin);
        if (dono && !admin)
            await usuarios.AddToRoleAsync(usuario, Papeis.Admin);
        else if (!dono && admin)
            return null;

        return await MontarAsync(usuario);
    }

    private async Task<UsuarioDto> MontarAsync(Usuario u) =>
        new(u.Id, u.Nome, u.Email!, (await usuarios.GetRolesAsync(u)).ToList());
}
