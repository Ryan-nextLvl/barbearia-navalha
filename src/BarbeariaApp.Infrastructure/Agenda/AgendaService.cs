using BarbeariaApp.Application.Agenda;
using BarbeariaApp.Domain;
using BarbeariaApp.Infrastructure.Dados;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace BarbeariaApp.Infrastructure.Agenda;

public class AgendaService(AppDbContext db, TimeProvider relogio) : IAgendaService
{
    private const int MaximoEmAberto = 3;
    private const int DiasNaFrente = 30;
    private static readonly TimeSpan AntecedenciaCancelamento = TimeSpan.FromMinutes(30);

    private DateTime Agora => relogio.AgoraNaBarbearia();

    public async Task<IReadOnlyList<ServicoDto>> ServicosAsync() =>
        await db.Servicos.Where(s => s.Ativo).OrderBy(s => s.Id)
            .Select(s => new ServicoDto(s.Id, s.Nome, s.Categoria, s.Preco, s.DuracaoMinutos, s.Foto))
            .ToListAsync();

    public async Task<IReadOnlyList<DateTime>?> HorariosLivresAsync(int servicoId, DateOnly dia)
    {
        var servico = await db.Servicos.FirstOrDefaultAsync(s => s.Id == servicoId && s.Ativo);
        return servico is null ? null : await LivresAsync(servico, dia);
    }

    public async Task<(Resultado, AgendamentoDto?)> AgendarAsync(Guid clienteId, NovoAgendamentoDto pedido)
    {
        var servico = await db.Servicos.FirstOrDefaultAsync(s => s.Id == pedido.ServicoId && s.Ativo);
        if (servico is null)
            return (Resultado.NaoEncontrado, null);

        var agora = Agora;
        var emAberto = await db.Agendamentos.CountAsync(a =>
            a.ClienteId == clienteId && a.Status == StatusAgendamento.Agendado && a.Inicio > agora);
        if (emAberto >= MaximoEmAberto)
            return (Resultado.LimiteAtingido, null);

        var inicio = DateTime.SpecifyKind(pedido.Inicio, DateTimeKind.Unspecified);
        if (!(await LivresAsync(servico, DateOnly.FromDateTime(inicio))).Contains(inicio))
            return (Resultado.HorarioIndisponivel, null);

        var novo = new Agendamento
        {
            ClienteId = clienteId,
            ServicoId = servico.Id,
            ServicoNome = servico.Nome,
            Preco = servico.Preco,
            Inicio = inicio,
            Fim = inicio.AddMinutes(servico.DuracaoMinutos),
            Status = StatusAgendamento.Agendado,
            CriadoEm = agora
        };
        db.Agendamentos.Add(novo);
        try
        {
            await db.SaveChangesAsync();
        }
        // Duas pessoas no mesmo instante: o PostgreSQL recusa a sobreposição.
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.ExclusionViolation })
        {
            return (Resultado.HorarioIndisponivel, null);
        }

        return (Resultado.Ok, Montar(novo, agora));
    }

    public async Task<IReadOnlyList<AgendamentoDto>> DoClienteAsync(Guid clienteId)
    {
        var lista = await db.Agendamentos.Where(a => a.ClienteId == clienteId)
            .OrderByDescending(a => a.Inicio).Take(50).ToListAsync();
        var agora = Agora;
        return lista.Select(a => Montar(a, agora)).ToList();
    }

    public async Task<Resultado> CancelarAsync(Guid clienteId, int agendamentoId)
    {
        var a = await db.Agendamentos.FirstOrDefaultAsync(x => x.Id == agendamentoId && x.ClienteId == clienteId);
        if (a is null)
            return Resultado.NaoEncontrado;
        if (!RegrasAgenda.PodeCancelar(a, Agora, AntecedenciaCancelamento))
            return Resultado.ForaDoPrazo;

        a.Status = StatusAgendamento.Cancelado;
        a.CanceladoEm = Agora;
        await db.SaveChangesAsync();
        return Resultado.Ok;
    }

    private async Task<IReadOnlyList<DateTime>> LivresAsync(Servico servico, DateOnly dia)
    {
        var agora = Agora;
        var hoje = DateOnly.FromDateTime(agora);
        if (dia < hoje || dia > hoje.AddDays(DiasNaFrente))
            return [];

        var expediente = await db.Horarios.FirstOrDefaultAsync(h => h.DiaSemana == dia.DayOfWeek);
        var de = dia.ToDateTime(TimeOnly.MinValue);
        var ate = de.AddDays(1);
        var ocupados = await db.Agendamentos
            .Where(a => a.Inicio >= de && a.Inicio < ate
                && a.Status != StatusAgendamento.Cancelado && a.Status != StatusAgendamento.Falta)
            .Select(a => new { a.Inicio, a.Fim })
            .ToListAsync();

        return RegrasAgenda.HorariosLivres(dia, TimeSpan.FromMinutes(servico.DuracaoMinutos), expediente,
            ocupados.Select(o => (o.Inicio, o.Fim)).ToList(), agora).ToList();
    }

    private static AgendamentoDto Montar(Agendamento a, DateTime agora) =>
        new(a.Id, a.ServicoNome, a.Preco, a.Inicio, a.Status.ToString(),
            RegrasAgenda.PodeCancelar(a, agora, AntecedenciaCancelamento));
}
