using Microsoft.AspNetCore.SignalR;

namespace BarbeariaApp.Api.Hubs;

/// <summary>Só avisa que a fila mudou; cada tela busca os próprios dados na API, com o próprio login.</summary>
public class FilaHub : Hub
{
    public const string Rota = "/hubs/fila";
    public const string Evento = "FilaAtualizada";
}
