using BarbeariaApp.Api.Auth;
using BarbeariaApp.Application.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BarbeariaApp.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(IContasService contas, TokenService tokens) : ControllerBase
{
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

    [HttpPost("login")]
    public async Task<ActionResult<SessaoDto>> Login(LoginDto dados)
    {
        var usuario = await contas.ValidarLoginAsync(dados);
        return usuario is null
            ? Problem(statusCode: 401, title: "E-mail ou senha inválidos.")
            : tokens.Criar(usuario);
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
