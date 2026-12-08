using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using BarbeariaApp.Application.Agenda;
using BarbeariaApp.Application.Auth;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR.Client;

namespace BarbeariaApp.Tests;

public sealed class FilaTests : IDisposable
{
    private readonly ApiDeTeste _api = new();

    // Terça-feira, 08/12/2026, 08:00 na barbearia.
    public FilaTests() => _api.Relogio.Agora = new DateTimeOffset(2026, 12, 8, 11, 0, 0, TimeSpan.Zero);

    public void Dispose() => _api.Dispose();

    private async Task<HttpClient> Entrar(string url, object dados)
    {
        var http = _api.CreateClient();
        var sessao = (await (await http.PostAsJsonAsync(url, dados)).Content.ReadFromJsonAsync<SessaoDto>())!;
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", sessao.Token);
        return http;
    }

    private Task<HttpClient> Admin() =>
        Entrar("/api/auth/login", new { email = "admin@teste.local", senha = _api.SenhaAdmin });

    private async Task<HttpClient> ClienteComHorario(string nome, int hora)
    {
        var http = await Entrar("/api/auth/registrar",
            new { nome, email = $"{nome}@teste.local", telefone = "86999990000", senha = "s1-" + Guid.NewGuid().ToString("N") });
        var r = await http.PostAsJsonAsync("/api/agendamentos", new { servicoId = 1, inicio = new DateTime(2026, 12, 8, hora, 0, 0) });
        r.EnsureSuccessStatusCode();
        return http;
    }

    private static Task<FilaDto?> Fila(HttpClient http) => http.GetFromJsonAsync<FilaDto>("/api/fila");
    private static Task<PainelDto?> Painel(HttpClient http) => http.GetFromJsonAsync<PainelDto>("/api/admin/painel");

    [Fact]
    public async Task Chamar_proximo_anda_a_fila_e_soma_o_faturamento()
    {
        var ana = await ClienteComHorario("ana", 9);
        var bia = await ClienteComHorario("bia", 10);
        var admin = await Admin();

        var antes = (await Fila(bia))!.Minha!;
        Assert.Equal((2, 30), (antes.Posicao, antes.MinutosDeEspera));

        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsync("/api/admin/fila/chamar-proximo", null)).StatusCode);
        Assert.Equal(0, (await Fila(ana))!.Minha!.Posicao);
        Assert.Equal(1, (await Fila(bia))!.Minha!.Posicao);

        var naCadeira = (await Painel(admin))!.NaCadeira!.Id;
        await admin.PostAsync($"/api/admin/fila/chamar-proximo?naCadeira={naCadeira}", null);
        var painel = (await Painel(admin))!;

        Assert.Equal("bia", painel.NaCadeira!.Cliente);
        Assert.Equal((35m, 1), (painel.Faturado, painel.Atendidos));
    }

    [Fact]
    public async Task Clique_repetido_nao_pula_ninguem()
    {
        await ClienteComHorario("ana", 9);
        await ClienteComHorario("bia", 10);
        var admin = await Admin();

        await admin.PostAsync("/api/admin/fila/chamar-proximo", null);
        var repetido = await admin.PostAsync("/api/admin/fila/chamar-proximo", null);

        Assert.Equal(HttpStatusCode.Conflict, repetido.StatusCode);
        Assert.Equal("ana", (await Painel(admin))!.NaCadeira!.Cliente);
    }

    [Fact]
    public async Task Falta_tira_da_fila_e_cliente_nao_mexe_no_painel()
    {
        var ana = await ClienteComHorario("ana", 9);
        var admin = await Admin();
        var id = (await Painel(admin))!.Fila[0].Id;

        Assert.Equal(HttpStatusCode.Forbidden, (await ana.GetAsync("/api/admin/painel")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await ana.PostAsync("/api/admin/fila/chamar-proximo", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsync($"/api/admin/agendamentos/{id}/falta", null)).StatusCode);
        Assert.Null((await Fila(ana))!.Minha);
    }

    [Fact]
    public async Task A_fila_publica_nao_mostra_nomes()
    {
        await ClienteComHorario("ana", 9);

        var texto = await _api.CreateClient().GetStringAsync("/api/fila");

        Assert.DoesNotContain("ana", texto);
        Assert.Contains("\"naFila\":1", texto);
    }

    [Fact]
    public async Task Quem_esta_conectado_e_avisado_quando_a_fila_muda()
    {
        await ClienteComHorario("ana", 9);
        var admin = await Admin();
        var aviso = new TaskCompletionSource();
        await using var conexao = new HubConnectionBuilder()
            .WithUrl(new Uri(_api.Server.BaseAddress, "hubs/fila"), o =>
            {
                o.Transports = HttpTransportType.LongPolling;
                o.HttpMessageHandlerFactory = _ => _api.Server.CreateHandler();
            })
            .Build();
        conexao.On("FilaAtualizada", () => aviso.TrySetResult());
        await conexao.StartAsync();

        await admin.PostAsync("/api/admin/fila/chamar-proximo", null);

        await aviso.Task.WaitAsync(TimeSpan.FromSeconds(10));
    }
}
