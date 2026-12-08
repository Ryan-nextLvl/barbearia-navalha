namespace BarbeariaApp.Application.Agenda;

/// <summary>Posição 0 significa que o cliente está na cadeira. Não leva nomes de outras pessoas.</summary>
public record MinhaFichaDto(int Posicao, int MinutosDeEspera, string Servico, DateTime Horario);

public record FilaDto(int NaFila, int MinutosDeEspera, bool CadeiraOcupada, MinhaFichaDto? Minha);

public record AtendimentoDto(int Id, string Cliente, string Servico, decimal Preco, DateTime Horario, string Status);

public record PainelDto(
    AtendimentoDto? NaCadeira, IReadOnlyList<AtendimentoDto> Fila, IReadOnlyList<AtendimentoDto> Agenda,
    decimal Faturado, decimal AReceber, int Atendidos, int CanceladosEFaltas);

public interface IFilaService
{
    Task<FilaDto> FilaAsync(Guid? clienteId);
    Task<PainelDto> PainelAsync();

    /// <summary>
    /// Conclui quem está na cadeira e chama o próximo. <paramref name="naCadeira"/> é quem a tela mostrava;
    /// se mudou nesse meio tempo (clique repetido), nada é feito.
    /// </summary>
    Task<Resultado> ChamarProximoAsync(int? naCadeira);

    Task<Resultado> MarcarFaltaAsync(int agendamentoId);
}
