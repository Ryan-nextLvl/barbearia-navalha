namespace BarbeariaApp.Application.Agenda;

public record ServicoDto(int Id, string Nome, string Categoria, decimal Preco, int DuracaoMinutos, string Foto);

public class NovoAgendamentoDto
{
    public int ServicoId { get; set; }
    public DateTime Inicio { get; set; }
}

public record AgendamentoDto(int Id, string Servico, decimal Preco, DateTime Inicio, string Status, bool PodeCancelar);

public enum Resultado { Ok, NaoEncontrado, HorarioIndisponivel, LimiteAtingido, ForaDoPrazo, TelaDesatualizada }

public interface IAgendaService
{
    Task<IReadOnlyList<ServicoDto>> ServicosAsync();
    Task<IReadOnlyList<DateTime>?> HorariosLivresAsync(int servicoId, DateOnly dia);
    Task<(Resultado Resultado, AgendamentoDto? Agendamento)> AgendarAsync(Guid clienteId, NovoAgendamentoDto pedido);
    Task<IReadOnlyList<AgendamentoDto>> DoClienteAsync(Guid clienteId);
    Task<Resultado> CancelarAsync(Guid clienteId, int agendamentoId);
}
