using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using BarbeariaApp.Api.Auth;
using BarbeariaApp.Application.Auth;
using BarbeariaApp.Infrastructure.Dados;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace BarbeariaApp.Tests;

public sealed class ApiDeTeste : WebApplicationFactory<Program>
{
    // Valores gerados a cada execução: nada de senha fixa no repositório.
    public readonly string SenhaAdmin = "t1-" + Guid.NewGuid().ToString("N");
    public readonly string ChaveJwt = Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N");
    private readonly SqliteConnection _conexao = new("DataSource=:memory:");

    // Segunda-feira, 07/12/2026, meio-dia em Teresina.
    public readonly RelogioParado Relogio = new(new DateTimeOffset(2026, 12, 7, 15, 0, 0, TimeSpan.Zero));

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        _conexao.Open();
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Padrao", "Host=nao-usado");
        builder.UseSetting("Jwt:Chave", ChaveJwt);
        builder.UseSetting("Admin:Email", "admin@teste.local");
        builder.UseSetting("Admin:Senha", SenhaAdmin);
        builder.UseSetting("Admin:EmailGoogle", "dono@teste.local");
        builder.UseSetting("Limites:EntradaPorMinuto", "10000");
        builder.UseSetting("Limites:EscritaPorMinuto", "10000");
        builder.ConfigureTestServices(s =>
        {
            s.RemoveAll(typeof(DbContextOptions<AppDbContext>));
            s.RemoveAll(typeof(IDbContextOptionsConfiguration<AppDbContext>));
            s.AddDbContext<AppDbContext>(o => o.UseSqlite(_conexao));
            s.AddSingleton<TimeProvider>(Relogio);
            s.AddSingleton<IValidadorGoogle, GoogleFalso>();
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        _conexao.Dispose();
    }
}

/// <summary>No teste, a credencial "ok:email" vale como uma conta do Google verificada.</summary>
public sealed class GoogleFalso : IValidadorGoogle
{
    public Task<ContaGoogle?> ValidarAsync(string credencial) => Task.FromResult(
        credencial.StartsWith("ok:") ? new ContaGoogle("g-" + credencial[3..], credencial[3..], "Pessoa Google") : null);
}

public sealed class RelogioParado(DateTimeOffset agora) : TimeProvider
{
    public DateTimeOffset Agora { get; set; } = agora;
    public override DateTimeOffset GetUtcNow() => Agora;
}

public sealed class AuthTests : IDisposable
{
    private readonly ApiDeTeste _api = new();
    private readonly HttpClient _http;
    private readonly string _senha = "c1-" + Guid.NewGuid().ToString("N");

    public AuthTests() => _http = _api.CreateClient();

    public void Dispose() => _api.Dispose();

    private object Cadastro(string email = "ana@teste.local") =>
        new { nome = "Ana", email, telefone = "86999990000", senha = _senha };

    private async Task<SessaoDto> Entrar(string email, string senha)
    {
        var r = await _http.PostAsJsonAsync("/api/auth/login", new { email, senha });
        r.EnsureSuccessStatusCode();
        return (await r.Content.ReadFromJsonAsync<SessaoDto>())!;
    }

    private async Task<HttpStatusCode> Get(string url, string? token = null)
    {
        var pedido = new HttpRequestMessage(HttpMethod.Get, url);
        if (token is not null)
            pedido.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return (await _http.SendAsync(pedido)).StatusCode;
    }

    [Fact]
    public async Task Cadastro_e_login_devolvem_token_de_cliente()
    {
        var criado = await _http.PostAsJsonAsync("/api/auth/registrar", Cadastro());
        Assert.Equal(HttpStatusCode.Created, criado.StatusCode);

        var sessao = await Entrar("ana@teste.local", _senha);

        Assert.Equal(["Cliente"], sessao.Usuario.Papeis);
        Assert.Equal(HttpStatusCode.OK, await Get("/api/auth/eu", sessao.Token));
    }

    [Fact]
    public async Task Sem_token_ou_com_token_adulterado_nao_entra()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, await Get("/api/auth/eu"));
        await _http.PostAsJsonAsync("/api/auth/registrar", Cadastro());
        var sessao = await Entrar("ana@teste.local", _senha);

        Assert.Equal(HttpStatusCode.Unauthorized, await Get("/api/auth/eu", sessao.Token + "x"));
    }

    [Fact]
    public async Task Cliente_nao_acessa_area_do_admin_e_admin_acessa()
    {
        await _http.PostAsJsonAsync("/api/auth/registrar", Cadastro());
        var cliente = await Entrar("ana@teste.local", _senha);
        var admin = await Entrar("admin@teste.local", _api.SenhaAdmin);

        Assert.Equal(HttpStatusCode.Forbidden, await Get("/api/admin/acesso", cliente.Token));
        Assert.Equal(HttpStatusCode.OK, await Get("/api/admin/acesso", admin.Token));
    }

    [Fact]
    public async Task Pedir_papel_de_admin_no_cadastro_e_ignorado()
    {
        var r = await _http.PostAsJsonAsync("/api/auth/registrar",
            new { nome = "Edu", email = "edu@teste.local", telefone = "86999990001", senha = _senha, papeis = new[] { "Admin" }, role = "Admin" });
        var sessao = (await r.Content.ReadFromJsonAsync<SessaoDto>())!;

        Assert.Equal(["Cliente"], sessao.Usuario.Papeis);
    }

    [Fact]
    public async Task Email_repetido_da_conflito_e_dados_invalidos_dao_erro()
    {
        await _http.PostAsJsonAsync("/api/auth/registrar", Cadastro());
        var repetido = await _http.PostAsJsonAsync("/api/auth/registrar", Cadastro("ANA@teste.local"));
        var invalido = await _http.PostAsJsonAsync("/api/auth/registrar",
            new { nome = "", email = "x", telefone = "", senha = "123" });

        Assert.Equal(HttpStatusCode.Conflict, repetido.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, invalido.StatusCode);
    }

    [Fact]
    public async Task Cinco_senhas_erradas_bloqueiam_a_conta()
    {
        await _http.PostAsJsonAsync("/api/auth/registrar", Cadastro());
        for (var i = 0; i < 5; i++)
        {
            var errada = await _http.PostAsJsonAsync("/api/auth/login", new { email = "ana@teste.local", senha = "errada-123" });
            Assert.Equal(HttpStatusCode.Unauthorized, errada.StatusCode);
        }

        var certa = await _http.PostAsJsonAsync("/api/auth/login", new { email = "ana@teste.local", senha = _senha });

        Assert.Equal(HttpStatusCode.Unauthorized, certa.StatusCode);
    }

    private Task<HttpResponseMessage> Google(string credencial) =>
        _http.PostAsJsonAsync("/api/auth/google", new { credencial });

    [Fact]
    public async Task Google_cria_cliente_e_reaproveita_a_conta()
    {
        var primeira = await (await Google("ok:gil@teste.local")).Content.ReadFromJsonAsync<SessaoDto>();
        var segunda = await (await Google("ok:gil@teste.local")).Content.ReadFromJsonAsync<SessaoDto>();

        Assert.Equal(["Cliente"], primeira!.Usuario.Papeis);
        Assert.Equal(primeira.Usuario.Id, segunda!.Usuario.Id);
    }

    [Fact]
    public async Task Google_invalido_ou_com_email_de_admin_nao_entra()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await Google("falso")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Google("ok:admin@teste.local")).StatusCode);
    }

    [Fact]
    public async Task O_email_do_dono_entra_pelo_google_como_administrador()
    {
        var primeira = await (await Google("ok:dono@teste.local")).Content.ReadFromJsonAsync<SessaoDto>();
        var segunda = await (await Google("ok:dono@teste.local")).Content.ReadFromJsonAsync<SessaoDto>();

        Assert.Contains("Admin", primeira!.Usuario.Papeis);
        Assert.Equal(HttpStatusCode.OK, await Get("/api/admin/acesso", segunda!.Token));
    }

    [Fact]
    public async Task Google_apaga_a_senha_criada_antes_com_o_mesmo_email()
    {
        await _http.PostAsJsonAsync("/api/auth/registrar", Cadastro());

        Assert.Equal(HttpStatusCode.OK, (await Google("ok:ana@teste.local")).StatusCode);
        var comSenha = await _http.PostAsJsonAsync("/api/auth/login", new { email = "ana@teste.local", senha = _senha });

        Assert.Equal(HttpStatusCode.Unauthorized, comSenha.StatusCode);
    }

    [Fact]
    public async Task Quem_criou_conta_com_o_email_do_dono_perde_o_acesso_quando_ele_entra_pelo_google()
    {
        var invasor = (await (await _http.PostAsJsonAsync("/api/auth/registrar", Cadastro("dono@teste.local")))
            .Content.ReadFromJsonAsync<SessaoDto>())!;
        Assert.Equal(HttpStatusCode.OK, await Get("/api/auth/eu", invasor.Token));

        var dono = (await (await Google("ok:dono@teste.local")).Content.ReadFromJsonAsync<SessaoDto>())!;

        Assert.Equal(HttpStatusCode.Unauthorized, await Get("/api/auth/eu", invasor.Token));
        Assert.Equal(HttpStatusCode.Unauthorized, await Get("/api/admin/acesso", invasor.Token));
        Assert.Equal(HttpStatusCode.OK, await Get("/api/admin/acesso", dono.Token));
    }

    [Fact]
    public async Task Sair_invalida_o_token_em_todos_os_aparelhos()
    {
        await _http.PostAsJsonAsync("/api/auth/registrar", Cadastro());
        var celular = await Entrar("ana@teste.local", _senha);
        var computador = await Entrar("ana@teste.local", _senha);

        var sair = new HttpRequestMessage(HttpMethod.Post, "/api/auth/sair");
        sair.Headers.Authorization = new AuthenticationHeaderValue("Bearer", celular.Token);
        Assert.Equal(HttpStatusCode.NoContent, (await _http.SendAsync(sair)).StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, await Get("/api/auth/eu", celular.Token));
        Assert.Equal(HttpStatusCode.Unauthorized, await Get("/api/auth/eu", computador.Token));
    }

    [Fact]
    public async Task Token_sem_carimbo_ou_com_papel_inventado_nao_vale()
    {
        // Um token assinado corretamente, mas sem o carimbo da conta (como os emitidos antes desta versão).
        var chave = new Microsoft.IdentityModel.Tokens.SymmetricSecurityKey(System.Text.Encoding.UTF8.GetBytes(_api.ChaveJwt));
        var falso = new Microsoft.IdentityModel.JsonWebTokens.JsonWebTokenHandler().CreateToken(new Microsoft.IdentityModel.Tokens.SecurityTokenDescriptor
        {
            Issuer = "BarbeariaApp", Audience = "BarbeariaApp", Expires = DateTime.UtcNow.AddHours(1),
            Subject = new System.Security.Claims.ClaimsIdentity([new("sub", Guid.NewGuid().ToString()), new("role", "Admin")]),
            SigningCredentials = new(chave, Microsoft.IdentityModel.Tokens.SecurityAlgorithms.HmacSha256)
        });

        Assert.Equal(HttpStatusCode.Unauthorized, await Get("/api/admin/acesso", falso));
    }

    [Fact]
    public async Task Senha_gigante_e_recusada_antes_de_ser_processada()
    {
        var r = await _http.PostAsJsonAsync("/api/auth/login", new { email = "ana@teste.local", senha = new string('x', 5000) });

        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
    }

    [Fact]
    public async Task Cabecalhos_de_seguranca_estao_presentes()
    {
        var api = await _http.GetAsync("/api/servicos");
        var swagger = await _http.GetAsync("/swagger/v1/swagger.json");

        Assert.Contains("frame-ancestors 'none'", api.Headers.GetValues("Content-Security-Policy").Single());
        Assert.Equal("nosniff", api.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.False(swagger.Headers.Contains("Content-Security-Policy"));
    }

    [Fact]
    public async Task Muitas_tentativas_de_login_seguidas_sao_barradas()
    {
        using var limitada = _api.WithWebHostBuilder(b => b.UseSetting("Limites:EntradaPorMinuto", "3"));
        var http = limitada.CreateClient();
        var codigos = new List<HttpStatusCode>();
        for (var i = 0; i < 4; i++)
            codigos.Add((await http.PostAsJsonAsync("/api/auth/login", new { email = "x@teste.local", senha = "errada-123" })).StatusCode);

        Assert.Equal([HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized, HttpStatusCode.TooManyRequests], codigos);
    }

    [Fact]
    public async Task Swagger_esta_publicado()
    {
        Assert.Equal(HttpStatusCode.OK, await Get("/swagger/v1/swagger.json"));
    }
}
