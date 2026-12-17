using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CrudProductos.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CrearTablaProductos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Productos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Nombre = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Descripcion = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    Marca = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Precio = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Stock = table.Column<int>(type: "integer", nullable: false),
                    UnidadMedida = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Estado = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    FechaActualizacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Productos", x => x.Id);
                    table.CheckConstraint("CK_Productos_Estado", "\"Estado\" IN ('Activo', 'Inactivo')");
                    table.CheckConstraint("CK_Productos_Precio", "\"Precio\" > 0");
                    table.CheckConstraint("CK_Productos_Stock", "\"Stock\" >= 0");
                    table.CheckConstraint("CK_Productos_UnidadMedida", "\"UnidadMedida\" IN ('Unidad', 'Kilogramo', 'Gramo', 'Litro', 'Mililitro', 'Metro', 'Caja', 'Paquete')");
                });

            migrationBuilder.CreateIndex(
                name: "IX_Productos_Estado",
                table: "Productos",
                column: "Estado");

            // Unicidad de nombre por marca sin distinguir mayusculas/minusculas.
            migrationBuilder.Sql(
                "CREATE UNIQUE INDEX \"UX_Productos_Marca_Nombre\" ON \"Productos\" (\"Marca\", lower(\"Nombre\"));");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "Productos");
        }
    }
}
