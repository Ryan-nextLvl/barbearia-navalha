namespace BarbeariaApp.Infrastructure.Agenda;

internal static class RelogioDaBarbearia
{
    private static readonly TimeZoneInfo Fuso = TimeZoneInfo.FindSystemTimeZoneById("America/Fortaleza");

    public static DateTime AgoraNaBarbearia(this TimeProvider relogio) =>
        TimeZoneInfo.ConvertTimeFromUtc(relogio.GetUtcNow().UtcDateTime, Fuso);
}
