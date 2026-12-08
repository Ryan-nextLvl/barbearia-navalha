using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using BarbeariaApp.Application.Agenda;
using BarbeariaApp.Application.Auth;
using BarbeariaApp.Domain;

namespace BarbeariaApp.Tests;

public class RegrasAgendaTests
{
    private static readonly DateOnly Terca = new(2026, 12, 8);
    private static readonly HorarioTrabalho Expediente = new() { Inicio = new(9, 0), Fim = new(11, 0) };
    private static DateTime As(int hora, int minuto = 0) => Terca.ToDateTime(new TimeOnly(hora, minuto));

    [Fact]
    public void O_atendimento_precisa_terminar_dentro_do_expediente()
    {
        var livres = RegrasAgenda.HorariosLivres(Terca, TimeSpan.FromMinutes(60), Expediente, [], DateTime.MinValue);

        Assert.Equal([As(9), As(9, 30), As(10)], livres);
    }

    [Fact]
    public void Nao_oferece_horario_que_se_sobrepoe_a_outro()
    {
        var livres = RegrasAgenda.HorariosLivres(Terca, TimeSpan.FromMinutes(30), Expediente,
            [(As(9, 30), As(10, 10))], DateTime.MinValue);

        Assert.Equal([As(9), As(10, 30)], livres);
    }

    [Fact]
    public void Dia_sem_expediente_nao_tem_horario()
    {
        Assert.Empty(RegrasAgenda.HorariosLivres(Terca, TimeSpan.FromMinutes(30), null, [], DateTime.MinValue));
    }
}

public sealed class AgendaApiTests : IDisposable
{
    private readonly ApiDeTeste _api = new();
    private static readonly DateTime Amanha10 = new(2026, 12, 8, 10, 0, 0);

    public void Dispose() => _api.Dispose();

    private async Task<HttpClient> Cliente(string email)
    {
        var http = _api.CreateClient();
        var r = await http.PostAsJsonAsync("/api/auth/registrar",
            new { nome = "Teste", email, telefone = "86999990000", senha = "s1-" + Guid.NewGuid().ToString("N") });
        var sessao = (await r.Content.ReadFromJsonAsync<SessaoDto>())!;
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", sessao.Token);
        return http;
    }

    private static Task<HttpResponseMessage> Agendar(HttpClient http, DateTime inicio, int servicoId = 1) =>
        http.PostAsJsonAsync("/api/agendamentos", new { servicoId, inicio });

    [Fact]
    public async Task Dois_clientes_nao_ficam_no_mesmo_horario()
    {
        var ana = await Cliente("ana@teste.local");
        var bia = await Cliente("bia@teste.local");

        Assert.Equal(HttpStatusCode.Created, (await Agendar(ana, Amanha10)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Agendar(bia, Amanha10)).StatusCode);
    }

    [Fact]
    public async Task Recusa_dia_fechado_fora_do_expediente_e_horario_passado()
    {
        var ana = await Cliente("ana@teste.local");

        foreach (var inicio in new[] { new DateTime(2026, 12, 13, 10, 0, 0), new DateTime(2026, 12, 8, 22, 0, 0), new DateTime(2026, 12, 1, 10, 0, 0) })
            Assert.Equal(HttpStatusCode.Conflict, (await Agendar(ana, inicio)).StatusCode);
    }

    [Fact]
    public async Task Cancelar_libera_o_horario_e_so_o_dono_cancela()
    {
        var ana = await Cliente("ana@teste.local");
        var bia = await Cliente("bia@teste.local");
        var criado = (await (await Agendar(ana, Amanha10)).Content.ReadFromJsonAsync<AgendamentoDto>())!;

        Assert.Equal(HttpStatusCode.NotFound, (await bia.DeleteAsync($"/api/agendamentos/{criado.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await ana.DeleteAsync($"/api/agendamentos/{criado.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await Agendar(bia, Amanha10)).StatusCode);
    }

    [Fact]
    public async Task Nao_cancela_em_cima_da_hora()
    {
        var ana = await Cliente("ana@teste.local");
        var criado = (await (await Agendar(ana, Amanha10)).Content.ReadFromJsonAsync<AgendamentoDto>())!;
        _api.Relogio.Agora = new DateTimeOffset(2026, 12, 8, 12, 45, 0, TimeSpan.Zero); // 09:45 na barbearia

        Assert.Equal(HttpStatusCode.Conflict, (await ana.DeleteAsync($"/api/agendamentos/{criado.Id}")).StatusCode);
    }

    [Fact]
    public async Task Sem_login_ve_os_horarios_mas_nao_agenda()
    {
        var http = _api.CreateClient();

        var livres = await http.GetFromJsonAsync<List<DateTime>>("/api/horarios-livres?servicoId=1&data=2026-12-08");

        Assert.Contains(Amanha10, livres!);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Agendar(http, Amanha10)).StatusCode);
    }
}
