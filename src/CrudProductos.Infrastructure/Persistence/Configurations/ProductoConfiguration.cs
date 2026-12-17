using CrudProductos.Domain.Productos;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CrudProductos.Infrastructure.Persistence.Configurations;

internal sealed class ProductoConfiguration : IEntityTypeConfiguration<Producto>
{
    public void Configure(EntityTypeBuilder<Producto> builder)
    {
        builder.ToTable("Productos", t =>
        {
            // La base de datos tambien protege las invariantes: ultima linea de defensa.
            t.HasCheckConstraint("CK_Productos_Precio", "\"Precio\" > 0");
            t.HasCheckConstraint("CK_Productos_Stock", "\"Stock\" >= 0");
            t.HasCheckConstraint("CK_Productos_Estado", "\"Estado\" IN ('Activo', 'Inactivo')");
            t.HasCheckConstraint("CK_Productos_UnidadMedida",
                "\"UnidadMedida\" IN ('Unidad', 'Kilogramo', 'Gramo', 'Litro', 'Mililitro', 'Metro', 'Caja', 'Paquete')");
        });

        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).ValueGeneratedNever();

        builder.Property(p => p.Nombre).HasMaxLength(ProductoReglas.NombreLongitudMaxima).IsRequired();
        builder.Property(p => p.Descripcion).HasMaxLength(ProductoReglas.DescripcionLongitudMaxima);
        builder.Property(p => p.Marca).HasMaxLength(ProductoReglas.MarcaLongitudMaxima).IsRequired();
        builder.Property(p => p.Precio).HasPrecision(ProductoReglas.PrecioPrecision, ProductoReglas.PrecioEscala);
        builder.Property(p => p.Stock);

        // Enums como texto: la tabla se entiende sin conocer el codigo.
        builder.Property(p => p.UnidadMedida).HasConversion<string>().HasMaxLength(ProductoReglas.EnumLongitudMaxima);
        builder.Property(p => p.Estado).HasConversion<string>().HasMaxLength(ProductoReglas.EnumLongitudMaxima);

        builder.Property(p => p.FechaCreacion).HasColumnType("timestamp with time zone");
        builder.Property(p => p.FechaActualizacion).HasColumnType("timestamp with time zone");

        builder.Ignore(p => p.EstaActivo);

        builder.HasIndex(p => p.Estado).HasDatabaseName("IX_Productos_Estado");

        // El indice unico (Marca, lower(Nombre)) es una expresion; se crea en la migracion inicial
        // con SQL porque EF Core no modela indices por expresion.
    }
}
