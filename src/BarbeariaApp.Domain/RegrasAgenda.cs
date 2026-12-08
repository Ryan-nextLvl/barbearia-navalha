namespace BarbeariaApp.Domain;

public static class RegrasAgenda
{
    public static readonly TimeSpan Intervalo = TimeSpan.FromMinutes(30);

    /// <summary>
    /// Inícios possíveis no dia: o atendimento inteiro cabe no expediente (regra 2),
    /// não se sobrepõe a outro (regra 1) e ainda não passou.
    /// </summary>
    public static IEnumerable<DateTime> HorariosLivres(
        DateOnly dia, TimeSpan duracao, HorarioTrabalho? expediente,
        IReadOnlyCollection<(DateTime Inicio, DateTime Fim)> ocupados, DateTime agora)
    {
        if (expediente is null || duracao <= TimeSpan.Zero)
            yield break;

        var fimDoDia = dia.ToDateTime(expediente.Fim);
        for (var inicio = dia.ToDateTime(expediente.Inicio); inicio + duracao <= fimDoDia; inicio += Intervalo)
        {
            var fim = inicio + duracao;
            if (inicio > agora && !ocupados.Any(o => inicio < o.Fim && o.Inicio < fim))
                yield return inicio;
        }
    }

    public static bool PodeCancelar(Agendamento a, DateTime agora, TimeSpan antecedencia) =>
        a.Status is StatusAgendamento.Agendado or StatusAgendamento.NaFila && a.Inicio - agora >= antecedencia;
}
