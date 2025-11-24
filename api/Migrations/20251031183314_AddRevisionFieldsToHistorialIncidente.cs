using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SigestecApi.Migrations
{
    /// <inheritdoc />
    public partial class AddRevisionFieldsToHistorialIncidente : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "HistorialMantenimientos");

            migrationBuilder.DropTable(
                name: "InventarioItems");

            migrationBuilder.AddColumn<string>(
                name: "ComentarioRevision",
                table: "HistorialIncidentes",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaRevision",
                table: "HistorialIncidentes",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "Revisado",
                table: "HistorialIncidentes",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "RevisadoPor",
                table: "HistorialIncidentes",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ComentarioRevision",
                table: "HistorialIncidentes");

            migrationBuilder.DropColumn(
                name: "FechaRevision",
                table: "HistorialIncidentes");

            migrationBuilder.DropColumn(
                name: "Revisado",
                table: "HistorialIncidentes");

            migrationBuilder.DropColumn(
                name: "RevisadoPor",
                table: "HistorialIncidentes");

            migrationBuilder.CreateTable(
                name: "InventarioItems",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Descripcion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    FechaRegistro = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    NumeroSerie = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InventarioItems", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "HistorialMantenimientos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    InventarioItemId = table.Column<int>(type: "int", nullable: false),
                    TicketId = table.Column<int>(type: "int", nullable: true),
                    Accion = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Fecha = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HistorialMantenimientos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HistorialMantenimientos_InventarioItems_InventarioItemId",
                        column: x => x.InventarioItemId,
                        principalTable: "InventarioItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_HistorialMantenimientos_Tickets_TicketId",
                        column: x => x.TicketId,
                        principalTable: "Tickets",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_HistorialMantenimientos_InventarioItemId",
                table: "HistorialMantenimientos",
                column: "InventarioItemId");

            migrationBuilder.CreateIndex(
                name: "IX_HistorialMantenimientos_TicketId",
                table: "HistorialMantenimientos",
                column: "TicketId");
        }
    }
}
