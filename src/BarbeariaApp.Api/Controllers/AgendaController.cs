using BarbeariaApp.Api.Hubs;
using BarbeariaApp.Application.Agenda;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.SignalR;

namespace BarbeariaApp.Api.Controllers;

[ApiController]
[Route("api")]
public class AgendaController(IAgendaService agenda, IHubContext<FilaHub> hub) : ControllerBase
{
    private Guid ClienteId => Guid.Parse(User.FindFirst("sub")!.Value);

    [HttpGet("servicos")]
    public Task<IReadOnlyList<ServicoDto>> Servicos() => agenda.ServicosAsync();

    [HttpGet("horarios-livres")]
    public async Task<ActionResult<IReadOnlyList<DateTime>>> HorariosLivres(int servicoId, DateOnly data)
    {
        var livres = await agenda.HorariosLivresAsync(servicoId, data);
        return livres is null ? NotFound() : Ok(livres);
    }

    [Authorize]
    [EnableRateLimiting(Limites.Escrita)]
    [HttpPost("agendamentos")]
    public async Task<ActionResult<AgendamentoDto>> Agendar(NovoAgendamentoDto pedido)
    {
        var (resultado, criado) = await agenda.AgendarAsync(ClienteId, pedido);
        if (resultado != Resultado.Ok)
            return Erro(resultado);

        await hub.Clients.All.SendAsync(FilaHub.Evento);
        return StatusCode(201, criado);
    }

    [Authorize]
    [HttpGet("agendamentos/meus")]
    public Task<IReadOnlyList<AgendamentoDto>> Meus() => agenda.DoClienteAsync(ClienteId);

    [Authorize]
    [HttpDelete("agendamentos/{id:int}")]
    public async Task<ActionResult> Cancelar(int id)
    {
        var resultado = await agenda.CancelarAsync(ClienteId, id);
        if (resultado != Resultado.Ok)
            return Erro(resultado);

        await hub.Clients.All.SendAsync(FilaHub.Evento);
        return NoContent();
    }

    private ObjectResult Erro(Resultado r) => r switch
    {
        Resultado.NaoEncontrado => Problem(statusCode: 404, title: "Não encontrado."),
        Resultado.HorarioIndisponivel => Problem(statusCode: 409, title: "Esse horário não está mais livre. Escolha outro."),
        Resultado.LimiteAtingido => Problem(statusCode: 409, title: "Você já tem 3 horários marcados. Cancele um para marcar outro."),
        _ => Problem(statusCode: 409, title: "O cancelamento só é possível até 30 minutos antes.")
    };
}
