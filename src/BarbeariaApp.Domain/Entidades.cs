namespace BarbeariaApp.Domain;

public class Servico
{
    public int Id { get; set; }
    public string Nome { get; set; } = "";
    public string Categoria { get; set; } = "";
    public decimal Preco { get; set; }
    public int DuracaoMinutos { get; set; }
    public string Foto { get; set; } = "";
    public bool Ativo { get; set; } = true;
}

public class HorarioTrabalho
{
    public int Id { get; set; }
    public DayOfWeek DiaSemana { get; set; }
    public TimeOnly Inicio { get; set; }
    public TimeOnly Fim { get; set; }
}

public enum StatusAgendamento { Agendado, NaFila, EmAtendimento, Concluido, Cancelado, Falta }

public class Agendamento
{
    public int Id { get; set; }
    public Guid ClienteId { get; set; }
    public int ServicoId { get; set; }

    // Nome, preço e duração são copiados: mudar a vitrine não altera o histórico.
    public string ServicoNome { get; set; } = "";
    public decimal Preco { get; set; }

    /// <summary>Hora local da barbearia.</summary>
    public DateTime Inicio { get; set; }
    public DateTime Fim { get; set; }

    public StatusAgendamento Status { get; set; }
    public DateTime CriadoEm { get; set; }
    public DateTime? CanceladoEm { get; set; }
}
