using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.SignalR.Client;

namespace BarbeariaApp.Web.Servicos;

public static class AoVivo
{
    /// <summary>Chama <paramref name="atualizar"/> sempre que a fila mudar, inclusive depois de reconectar.</summary>
    public static async Task<HubConnection> OuvirFilaAsync(NavigationManager nav, Func<Task> atualizar)
    {
        var conexao = new HubConnectionBuilder()
            .WithUrl(nav.ToAbsoluteUri("hubs/fila"))
            .WithAutomaticReconnect()
            .Build();
        conexao.On("FilaAtualizada", atualizar);
        conexao.Reconnected += _ => atualizar();
        await conexao.StartAsync();
        return conexao;
    }
}
