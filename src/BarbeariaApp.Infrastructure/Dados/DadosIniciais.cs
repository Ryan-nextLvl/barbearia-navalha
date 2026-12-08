using BarbeariaApp.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BarbeariaApp.Infrastructure.Dados;

public static class DadosIniciais
{
    public static async Task PrepararAsync(IServiceProvider servicos, IConfiguration config)
    {
        using var escopo = servicos.CreateScope();
        var db = escopo.ServiceProvider.GetRequiredService<AppDbContext>();

        // As migrations são do PostgreSQL; os testes usam SQLite e criam o esquema direto.
        if (db.Database.IsNpgsql())
            await db.Database.MigrateAsync();
        else
            await db.Database.EnsureCreatedAsync();

        var papeis = escopo.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        foreach (var papel in new[] { Papeis.Cliente, Papeis.Admin })
            if (!await papeis.RoleExistsAsync(papel))
                Conferir(await papeis.CreateAsync(new IdentityRole<Guid>(papel)));

        await CadastrarVitrineAsync(db);

        var email = config["Admin:Email"];
        var senha = config["Admin:Senha"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(senha))
            return;

        var usuarios = escopo.ServiceProvider.GetRequiredService<UserManager<Usuario>>();
        if (await usuarios.FindByEmailAsync(email) is not null)
            return;

        var admin = new Usuario { UserName = email, Email = email, Nome = "Administrador" };
        Conferir(await usuarios.CreateAsync(admin, senha));
        Conferir(await usuarios.AddToRoleAsync(admin, Papeis.Admin));
    }

    private static async Task CadastrarVitrineAsync(AppDbContext db)
    {
        if (!await db.Servicos.AnyAsync())
            db.Servicos.AddRange(
                new Servico { Nome = "Corte social", Categoria = "Cortes", Preco = 35, DuracaoMinutos = 30, Foto = "social.jpg" },
                new Servico { Nome = "Degradê", Categoria = "Cortes", Preco = 45, DuracaoMinutos = 40, Foto = "degrade.jpg" },
                new Servico { Nome = "Barba com toalha quente", Categoria = "Barba", Preco = 30, DuracaoMinutos = 25, Foto = "barba.jpg" },
                new Servico { Nome = "Corte e barba", Categoria = "Combos", Preco = 70, DuracaoMinutos = 60, Foto = "combo.jpg" });

        if (!await db.Horarios.AnyAsync())
        {
            foreach (var dia in new[] { DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday })
                db.Horarios.Add(new HorarioTrabalho { DiaSemana = dia, Inicio = new(9, 0), Fim = new(19, 0) });
            db.Horarios.Add(new HorarioTrabalho { DiaSemana = DayOfWeek.Saturday, Inicio = new(8, 0), Fim = new(17, 0) });
        }

        await db.SaveChangesAsync();
    }

    private static void Conferir(IdentityResult r)
    {
        if (!r.Succeeded)
            throw new InvalidOperationException(string.Join("; ", r.Errors.Select(e => e.Description)));
    }
}
