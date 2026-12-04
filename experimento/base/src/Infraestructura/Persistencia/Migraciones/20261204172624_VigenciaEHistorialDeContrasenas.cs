using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Seguridad.Infraestructura.Persistencia.Migraciones
{
    /// <inheritdoc />
    public partial class VigenciaEHistorialDeContrasenas : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ContrasenaCambiadaEn",
                table: "Usuarios",
                type: "datetimeoffset",
                nullable: false,
                defaultValueSql: "SYSDATETIMEOFFSET()");

            migrationBuilder.CreateTable(
                name: "ContrasenasAnteriores",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Hash = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    ReemplazadaEn = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UsuarioId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ContrasenasAnteriores", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ContrasenasAnteriores_Usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ContrasenasAnteriores_UsuarioId",
                table: "ContrasenasAnteriores",
                column: "UsuarioId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ContrasenasAnteriores");

            migrationBuilder.DropColumn(
                name: "ContrasenaCambiadaEn",
                table: "Usuarios");
        }
    }
}
