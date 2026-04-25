using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using ExamenCredito.Web.Models;

namespace ExamenCredito.Web.Data;

public class ApplicationDbContext : IdentityDbContext
{
    public DbSet<Cliente> Clientes { get; set; }
    public DbSet<SolicitudCredito> Solicitudes { get; set; }

    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Configuración de tipos decimales
        builder.Entity<Cliente>()
            .Property(c => c.IngresosMensuales)
            .HasPrecision(18, 2);

        builder.Entity<SolicitudCredito>()
            .Property(s => s.MontoSolicitado)
            .HasPrecision(18, 2);

        // Relación Cliente - SolicitudCredito
        builder.Entity<SolicitudCredito>()
            .HasOne(s => s.Cliente)
            .WithMany(c => c.Solicitudes)
            .HasForeignKey(s => s.ClienteId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}