using AplicacionWebVersionada.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace AplicacionWebVersionada.Data;

/// <summary>
/// Contexto de Entity Framework Core con las tablas de Identity, documentos y versiones.
/// </summary>
/// <param name="options">Opciones de configuración del contexto.</param>
public class AppDbContext(DbContextOptions<AppDbContext> options) : IdentityDbContext<IdentityUser>(options)
{
    /// <summary>Documentos.</summary>
    public DbSet<Documento> Documentos => Set<Documento>();

    /// <summary>Versiones de los documentos.</summary>
    public DbSet<VersionDocumento> Versiones => Set<VersionDocumento>();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Documento>(documento =>
        {
            documento.Property(d => d.Titulo).HasMaxLength(Documento.LongitudMaximaTitulo).IsRequired();
            documento.Property(d => d.Contenido).HasMaxLength(Documento.LongitudMaximaContenido).IsRequired();
            documento.HasIndex(d => d.PropietarioId);

            documento.HasOne(d => d.Propietario)
                .WithMany()
                .HasForeignKey(d => d.PropietarioId)
                .OnDelete(DeleteBehavior.Cascade);

            documento.HasMany(d => d.Versiones)
                .WithOne(v => v.Documento)
                .HasForeignKey(v => v.DocumentoId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<VersionDocumento>(version =>
        {
            version.ToTable("VersionesDocumento");
            version.Property(v => v.Titulo).HasMaxLength(Documento.LongitudMaximaTitulo).IsRequired();
            version.Property(v => v.Contenido).HasMaxLength(Documento.LongitudMaximaContenido).IsRequired();
            version.Property(v => v.ComentarioCambio).HasMaxLength(VersionDocumento.LongitudMaximaComentario);
            version.HasIndex(v => new { v.DocumentoId, v.Numero }).IsUnique();

            // Si se borra un usuario, sus versiones en documentos ajenos se conservan:
            // el borrado se bloquea en lugar de reescribir el historial.
            version.HasOne(v => v.Autor)
                .WithMany()
                .HasForeignKey(v => v.AutorId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
