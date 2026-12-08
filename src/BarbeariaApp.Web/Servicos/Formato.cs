using System.Globalization;

namespace BarbeariaApp.Web.Servicos;

public static class Formato
{
    // Formato próprio: o WebAssembly pode não carregar os dados da cultura pt-BR.
    public static readonly NumberFormatInfo Brasil = new()
    {
        CurrencySymbol = "R$",
        CurrencyPositivePattern = 2,
        CurrencyDecimalSeparator = ",",
        CurrencyGroupSeparator = "."
    };

    private static readonly string[] Semana = ["dom", "seg", "ter", "qua", "qui", "sex", "sáb"];

    public static string Dia(DateOnly d) =>
        d == DateOnly.FromDateTime(DateTime.Today) ? "hoje" : $"{Semana[(int)d.DayOfWeek]}, {d:dd}/{d:MM}";

    public static string Status(string s) => s switch
    {
        "NaFila" => "Na fila",
        "EmAtendimento" => "Em atendimento",
        "Concluido" => "Concluído",
        _ => s
    };

    public record Problema(string? Title);
}
