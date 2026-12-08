using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using BarbeariaApp.Application.Auth;
using Microsoft.JSInterop;

namespace BarbeariaApp.Web.Servicos;

/// <summary>Guarda o login no navegador e coloca o token nas chamadas à API.</summary>
public class Sessao(HttpClient http, IJSRuntime js)
{
    private const string Chave = "navalha.token";
    private Task? _carregando;

    public UsuarioAtual? Usuario { get; private set; }
    public bool Admin => Usuario?.Papeis.Contains("Admin") == true;
    public event Action? Mudou;

    /// <summary>Lê o login guardado uma vez só; quem chamar enquanto isso espera o mesmo resultado.</summary>
    public Task CarregarAsync() => _carregando ??= LerLoginGuardadoAsync();

    private async Task LerLoginGuardadoAsync()
    {
        var token = await js.InvokeAsync<string?>("localStorage.getItem", Chave);
        if (token is null) return;

        UsarToken(token);
        var resposta = await http.GetAsync("api/auth/eu");
        if (resposta.IsSuccessStatusCode)
            Usuario = await resposta.Content.ReadFromJsonAsync<UsuarioAtual>();
        else if (resposta.StatusCode == HttpStatusCode.Unauthorized)
            await EsquecerAsync();
        Mudou?.Invoke();
    }

    /// <summary>Devolve a mensagem de erro, ou null quando entrou.</summary>
    public Task<string?> EntrarAsync(LoginDto dados) => EnviarAsync("api/auth/login", dados);

    public Task<string?> CadastrarAsync(RegistroDto dados) => EnviarAsync("api/auth/registrar", dados);

    public Task<string?> EntrarComGoogleAsync(string credencial) =>
        EnviarAsync("api/auth/google", new GoogleDto { Credencial = credencial });

    /// <summary>Sai em todos os aparelhos: o servidor invalida os tokens desta conta.</summary>
    public async Task SairAsync()
    {
        if (http.DefaultRequestHeaders.Authorization is not null)
        {
            try { await http.PostAsync("api/auth/sair", null); }
            catch (HttpRequestException) { }
        }
        await EsquecerAsync();
    }

    private async Task EsquecerAsync()
    {
        http.DefaultRequestHeaders.Authorization = null;
        Usuario = null;
        await js.InvokeVoidAsync("localStorage.removeItem", Chave);
        Mudou?.Invoke();
    }

    private async Task<string?> EnviarAsync<T>(string url, T dados)
    {
        try
        {
            var resposta = await http.PostAsJsonAsync(url, dados);
            if (!resposta.IsSuccessStatusCode)
            {
                var problema = await resposta.Content.ReadFromJsonAsync<Problema>();
                return problema?.Detail ?? problema?.Title ?? "Não foi possível concluir. Tente de novo.";
            }

            var sessao = (await resposta.Content.ReadFromJsonAsync<SessaoDto>())!;
            UsarToken(sessao.Token);
            await js.InvokeVoidAsync("localStorage.setItem", Chave, sessao.Token);
            var u = sessao.Usuario;
            Usuario = new(u.Nome, u.Email, u.Papeis);
            Mudou?.Invoke();
            return null;
        }
        catch (Exception e) when (e is HttpRequestException or System.Text.Json.JsonException)
        {
            return "O servidor não respondeu. Verifique a conexão e tente de novo.";
        }
    }

    private void UsarToken(string token) =>
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

    private record Problema(string? Title, string? Detail);
}

public record UsuarioAtual(string Nome, string Email, IReadOnlyList<string> Papeis);
