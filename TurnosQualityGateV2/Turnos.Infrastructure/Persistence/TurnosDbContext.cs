using Microsoft.EntityFrameworkCore;
using Turnos.Domain.Entities;

namespace Turnos.Infrastructure.Persistence;

public class TurnosDbContext : DbContext
{
    public TurnosDbContext(DbContextOptions<TurnosDbContext> options) : base(options)
    {
    }

    public DbSet<Turno> Turnos => Set<Turno>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var t = modelBuilder.Entity<Turno>();

        // 1. Clave primaria
        t.HasKey(x => x.Id);

        // 2. Configuraciones obligatorias
        t.Property(x => x.ClienteCedula)
            .IsRequired()
            .HasMaxLength(10); 

        // 3. Guardar el Enum como Texto (para que sea legible en BD: "Pendiente" vs "0")
        t.Property(x => x.Estado)
            .HasConversion<string>();

        // 4. Índice único (Evitar duplicados de Cédula + Fecha + Hora)
        t.HasIndex(x => new { x.ClienteCedula, x.Fecha, x.Hora })
            .IsUnique();

        base.OnModelCreating(modelBuilder);
    }
}