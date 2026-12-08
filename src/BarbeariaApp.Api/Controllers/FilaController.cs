using BarbeariaApp.Api.Hubs;
using BarbeariaApp.Application.Agenda;
using BarbeariaApp.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;

namespace BarbeariaApp.Api.Controllers;

[ApiController]
[Route("api")]
public class FilaController(IFilaService fila, IHubContext<FilaHub> hub) : ControllerBase
{
    [HttpGet("fila")]
    public Task<FilaDto> Fila() =>
        fila.FilaAsync(Guid.TryParse(User.FindFirst("sub")?.Value, out var id) ? id : null);

    [Authorize(Roles = Papeis.Admin)]
    [HttpGet("admin/painel")]
    public Task<PainelDto> Painel() => fila.PainelAsync();

    [Authorize(Roles = Papeis.Admin)]
    [HttpPost("admin/fila/chamar-proximo")]
    public async Task<ActionResult> ChamarProximo(int? naCadeira) =>
        await Responder(await fila.ChamarProximoAsync(naCadeira));

    [Authorize(Roles = Papeis.Admin)]
    [HttpPost("admin/agendamentos/{id:int}/falta")]
    public async Task<ActionResult> Falta(int id) => await Responder(await fila.MarcarFaltaAsync(id));

    private async Task<ActionResult> Responder(Resultado resultado)
    {
        if (resultado == Resultado.TelaDesatualizada)
            return Problem(statusCode: 409, title: "A fila mudou. Confira e tente de novo.");
        if (resultado != Resultado.Ok)
            return Problem(statusCode: 404, title: "Não há ninguém para chamar.");

        await hub.Clients.All.SendAsync(FilaHub.Evento);
        return NoContent();
    }
}
