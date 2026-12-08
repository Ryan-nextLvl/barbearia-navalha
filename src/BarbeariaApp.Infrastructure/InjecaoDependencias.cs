using BarbeariaApp.Application.Agenda;
using BarbeariaApp.Application.Auth;
using BarbeariaApp.Infrastructure.Agenda;
using BarbeariaApp.Infrastructure.Auth;
using BarbeariaApp.Infrastructure.Dados;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BarbeariaApp.Infrastructure;

public static class InjecaoDependencias
{
    public static IServiceCollection AddInfraestrutura(this IServiceCollection servicos, string conexao)
    {
        servicos.AddDbContext<AppDbContext>(o => o.UseNpgsql(conexao));

        servicos.AddIdentityCore<Usuario>(o =>
            {
                o.User.RequireUniqueEmail = true;
                o.Password.RequiredLength = 8;
                o.Password.RequireNonAlphanumeric = false;
                o.Password.RequireUppercase = false;
                o.Lockout.MaxFailedAccessAttempts = 5;
                o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(10);
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<AppDbContext>();

        servicos.AddScoped<IContasService, ContasService>();
        servicos.AddSingleton(TimeProvider.System);
        servicos.AddScoped<IAgendaService, AgendaService>();
        servicos.AddScoped<IFilaService, FilaService>();
        return servicos;
    }
}
