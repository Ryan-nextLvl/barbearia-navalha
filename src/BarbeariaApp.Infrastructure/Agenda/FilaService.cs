using BarbeariaApp.Application.Agenda;
using BarbeariaApp.Domain;
using BarbeariaApp.Infrastructure.Dados;
using Microsoft.EntityFrameworkCore;

namespace BarbeariaApp.Infrastructure.Agenda;

public class FilaService(AppDbContext db, TimeProvider relogio) : IFilaService
{
    public async Task<FilaDto> FilaAsync(Guid? clienteId)
    {
        var hoje = await DeHojeAsync();
        var cadeira = hoje.FirstOrDefault(a => a.Status == StatusAgendamento.EmAtendimento);
        var fila = Esperando(hoje);
        var naFrente = cadeira is null ? 0 : Minutos(cadeira);

        MinhaFichaDto? minha = null;
        if (cadeira is not null && cadeira.ClienteId == clienteId)
            minha = new(0, 0, cadeira.ServicoNome, cadeira.Inicio);

        var acumulado = naFrente;
        for (var i = 0; i < fila.Count; i++)
        {
            if (minha is null && fila[i].ClienteId == clienteId)
                minha = new(i + 1, acumulado, fila[i].ServicoNome, fila[i].Inicio);
            acumulado += Minutos(fila[i]);
        }

        return new(fila.Count, acumulado, cadeira is not null, minha);
    }

    public async Task<PainelDto> PainelAsync()
    {
        var hoje = await DeHojeAsync();
        var ids = hoje.Select(a => a.ClienteId).Distinct().ToList();
        var nomes = await db.Users.Where(u => ids.Contains(u.Id)).ToDictionaryAsync(u => u.Id, u => u.Nome);

        AtendimentoDto Montar(Agendamento a) =>
            new(a.Id, nomes.GetValueOrDefault(a.ClienteId, "Cliente"), a.ServicoNome, a.Preco, a.Inicio, a.Status.ToString());

        var cadeira = hoje.FirstOrDefault(a => a.Status == StatusAgendamento.EmAtendimento);
        var fila = Esperando(hoje);

        return new(
            cadeira is null ? null : Montar(cadeira),
            fila.Select(Montar).ToList(),
            hoje.Select(Montar).ToList(),
            hoje.Where(a => a.Status == StatusAgendamento.Concluido).Sum(a => a.Preco),
            fila.Sum(a => a.Preco) + (cadeira?.Preco ?? 0),
            hoje.Count(a => a.Status == StatusAgendamento.Concluido),
            hoje.Count(a => a.Status is StatusAgendamento.Cancelado or StatusAgendamento.Falta));
    }

    public async Task<Resultado> ChamarProximoAsync(int? naCadeira)
    {
        var hoje = await DeHojeAsync();
        var cadeira = hoje.FirstOrDefault(a => a.Status == StatusAgendamento.EmAtendimento);
        if (cadeira?.Id != naCadeira)
            return Resultado.TelaDesatualizada;

        var proximo = Esperando(hoje).FirstOrDefault();
        if (cadeira is null && proximo is null)
            return Resultado.NaoEncontrado;

        if (cadeira is not null)
            cadeira.Status = StatusAgendamento.Concluido;
        if (proximo is not null)
            proximo.Status = StatusAgendamento.EmAtendimento;
        await db.SaveChangesAsync();
        return Resultado.Ok;
    }

    public async Task<Resultado> MarcarFaltaAsync(int agendamentoId)
    {
        var alvo = Esperando(await DeHojeAsync()).FirstOrDefault(a => a.Id == agendamentoId);
        if (alvo is null)
            return Resultado.NaoEncontrado;

        alvo.Status = StatusAgendamento.Falta;
        await db.SaveChangesAsync();
        return Resultado.Ok;
    }

    private async Task<List<Agendamento>> DeHojeAsync()
    {
        var de = relogio.AgoraNaBarbearia().Date;
        var ate = de.AddDays(1);
        return await db.Agendamentos.Where(a => a.Inicio >= de && a.Inicio < ate)
            .OrderBy(a => a.Inicio).ThenBy(a => a.Id).ToListAsync();
    }

    private static List<Agendamento> Esperando(IEnumerable<Agendamento> hoje) =>
        hoje.Where(a => a.Status is StatusAgendamento.Agendado or StatusAgendamento.NaFila).ToList();

    private static int Minutos(Agendamento a) => (int)(a.Fim - a.Inicio).TotalMinutes;
}
