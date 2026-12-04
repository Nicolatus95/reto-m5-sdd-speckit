using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infraestructura.Persistencia.Migraciones
{
    /// <inheritdoc />
    public partial class RF9_VigenciaHistorialContrasenas : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "ContrasenaCambiadaUtc",
                table: "Usuarios",
                type: "datetime2",
                nullable: true);

            migrationBuilder.Sql("EXEC(N'UPDATE Usuarios SET ContrasenaCambiadaUtc = SYSUTCDATETIME()')");

            migrationBuilder.AlterColumn<DateTime>(
                name: "ContrasenaCambiadaUtc",
                table: "Usuarios",
                type: "datetime2",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldNullable: true);

            migrationBuilder.CreateTable(
                name: "ContrasenasHistoricas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UsuarioId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    HashContrasena = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    EstablecidaUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ContrasenasHistoricas", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ContrasenasHistoricas_Usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ContrasenasHistoricas_UsuarioId_EstablecidaUtc",
                table: "ContrasenasHistoricas",
                columns: new[] { "UsuarioId", "EstablecidaUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ContrasenasHistoricas");

            migrationBuilder.DropColumn(
                name: "ContrasenaCambiadaUtc",
                table: "Usuarios");
        }
    }
}
