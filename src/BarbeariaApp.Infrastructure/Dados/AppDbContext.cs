using BarbeariaApp.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace BarbeariaApp.Infrastructure.Dados;

public class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<Usuario, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<Servico> Servicos => Set<Servico>();
    public DbSet<HorarioTrabalho> Horarios => Set<HorarioTrabalho>();
    public DbSet<Agendamento> Agendamentos => Set<Agendamento>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.Entity<Usuario>().Property(u => u.Nome).HasMaxLength(100);

        builder.Entity<Servico>().Property(s => s.Preco).HasPrecision(10, 2);
        builder.Entity<HorarioTrabalho>().HasIndex(h => h.DiaSemana).IsUnique();

        var agendamento = builder.Entity<Agendamento>();
        agendamento.Property(a => a.Preco).HasPrecision(10, 2);
        agendamento.HasOne<Usuario>().WithMany().HasForeignKey(a => a.ClienteId);
        agendamento.HasOne<Servico>().WithMany().HasForeignKey(a => a.ServicoId).OnDelete(DeleteBehavior.Restrict);
        agendamento.HasIndex(a => a.Inicio);

        // Hora local da barbearia, sem fuso.
        if (Database.IsNpgsql())
            foreach (var coluna in new[] { nameof(Agendamento.Inicio), nameof(Agendamento.Fim), nameof(Agendamento.CriadoEm), nameof(Agendamento.CanceladoEm) })
                agendamento.Property(coluna).HasColumnType("timestamp without time zone");
    }
}
