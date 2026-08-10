using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Recetas.Infraestructura.Migrations
{
    /// <inheritdoc />
    public partial class RenombrarClaveASnakeCase : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Id",
                table: "usuarios",
                newName: "id");

            migrationBuilder.RenameColumn(
                name: "Id",
                table: "solicitudes_de_registro",
                newName: "id");

            migrationBuilder.RenameColumn(
                name: "Id",
                table: "solicitudes_de_contrasena",
                newName: "id");

            migrationBuilder.RenameColumn(
                name: "Id",
                table: "recetas",
                newName: "id");

            migrationBuilder.RenameColumn(
                name: "Id",
                table: "ingredientes",
                newName: "id");

            migrationBuilder.RenameColumn(
                name: "Id",
                table: "fotos",
                newName: "id");

            migrationBuilder.RenameColumn(
                name: "Id",
                table: "etiquetas",
                newName: "id");

            migrationBuilder.RenameColumn(
                name: "Id",
                table: "denuncias",
                newName: "id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "id",
                table: "usuarios",
                newName: "Id");

            migrationBuilder.RenameColumn(
                name: "id",
                table: "solicitudes_de_registro",
                newName: "Id");

            migrationBuilder.RenameColumn(
                name: "id",
                table: "solicitudes_de_contrasena",
                newName: "Id");

            migrationBuilder.RenameColumn(
                name: "id",
                table: "recetas",
                newName: "Id");

            migrationBuilder.RenameColumn(
                name: "id",
                table: "ingredientes",
                newName: "Id");

            migrationBuilder.RenameColumn(
                name: "id",
                table: "fotos",
                newName: "Id");

            migrationBuilder.RenameColumn(
                name: "id",
                table: "etiquetas",
                newName: "Id");

            migrationBuilder.RenameColumn(
                name: "id",
                table: "denuncias",
                newName: "Id");
        }
    }
}
