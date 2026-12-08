using BarbeariaApp.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BarbeariaApp.Api.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize(Roles = Papeis.Admin)]
public class AdminController : ControllerBase
{
    /// <summary>Confirma o acesso de administrador. O painel do dia entra aqui na fase 7.</summary>
    [HttpGet("acesso")]
    public IActionResult Acesso() => Ok(new { Administrador = User.Identity!.Name });
}
