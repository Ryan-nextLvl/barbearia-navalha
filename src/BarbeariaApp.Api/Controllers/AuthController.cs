using BarbeariaApp.Api.Auth;
using BarbeariaApp.Application.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace BarbeariaApp.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(IContasService contas, TokenService tokens, IValidadorGoogle google, GoogleOpcoes opcoesGoogle) : ControllerBase
{
    [EnableRateLimiting(Limites.Entrada)]
    [HttpPost("registrar")]
    public async Task<ActionResult<SessaoDto>> Registrar(RegistroDto dados)
    {
        var resultado = await contas.RegistrarClienteAsync(dados);
        if (resultado.EmailEmUso)
            return Problem(statusCode: 409, title: "Este e-mail já tem cadastro.");
        if (resultado.Usuario is null)
            return Problem(statusCode: 400, title: "Não foi possível cadastrar.",
                detail: string.Join(" ", resultado.Erros));

        return StatusCode(201, tokens.Criar(resultado.Usuario));
    }

    [EnableRateLimiting(Limites.Entrada)]
    [HttpPost("login")]
    public async Task<ActionResult<SessaoDto>> Login(LoginDto dados)
    {
        var usuario = await contas.ValidarLoginAsync(dados);
        return usuario is null
            ? Problem(statusCode: 401, title: "E-mail ou senha inválidos.")
            : tokens.Criar(usuario);
    }

    [HttpGet("opcoes")]
    public OpcoesDeLogin Opcoes() => new(opcoesGoogle.ClientId);

    [EnableRateLimiting(Limites.Entrada)]
    [HttpPost("google")]
    public async Task<ActionResult<SessaoDto>> Google(GoogleDto dados)
    {
        var conta = await google.ValidarAsync(dados.Credencial);
        var usuario = conta is null
            ? null
            : await contas.EntrarComExternoAsync("Google", conta.Id, conta.Email, conta.Nome);

        return usuario is null
            ? Problem(statusCode: 401, title: "Não foi possível entrar com essa conta do Google.")
            : tokens.Criar(usuario);
    }

    /// <summary>Sai em todos os aparelhos: os tokens já emitidos para esta conta deixam de valer.</summary>
    [Authorize]
    [HttpPost("sair")]
    public async Task<IActionResult> Sair()
    {
        await contas.SairDeTodasAsync(Guid.Parse(User.FindFirst("sub")!.Value));
        return NoContent();
    }

    [Authorize]
    [HttpGet("eu")]
    public IActionResult Eu() => Ok(new
    {
        Id = User.FindFirst("sub")!.Value,
        Nome = User.Identity!.Name,
        Email = User.FindFirst("email")!.Value,
        Papeis = User.FindAll("role").Select(c => c.Value)
    });
}
