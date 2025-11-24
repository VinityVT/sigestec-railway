using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SigestecApi.Migrations
{
    /// <inheritdoc />
    public partial class CreateInventarioTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MovimientosInventario");

            migrationBuilder.DropIndex(
                name: "IX_Inventarios_Codigo",
                table: "Inventarios");

            migrationBuilder.DropColumn(
                name: "Activo",
                table: "Inventarios");

            migrationBuilder.DropColumn(
                name: "Codigo",
                table: "Inventarios");

            migrationBuilder.DropColumn(
                name: "PrecioUnitario",
                table: "Inventarios");

            migrationBuilder.DropColumn(
                name: "Proveedor",
                table: "Inventarios");

            migrationBuilder.DropColumn(
                name: "StockMinimo",
                table: "Inventarios");

            migrationBuilder.DropColumn(
                name: "Ubicacion",
                table: "Inventarios");

            migrationBuilder.DropColumn(
                name: "UnidadMedida",
                table: "Inventarios");

            migrationBuilder.RenameColumn(
                name: "Tipo",
                table: "Inventarios",
                newName: "Categoria");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Categoria",
                table: "Inventarios",
                newName: "Tipo");

            migrationBuilder.AddColumn<bool>(
                name: "Activo",
                table: "Inventarios",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<string>(
                name: "Codigo",
                table: "Inventarios",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<decimal>(
                name: "PrecioUnitario",
                table: "Inventarios",
                type: "decimal(18,2)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Proveedor",
                table: "Inventarios",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "StockMinimo",
                table: "Inventarios",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<string>(
                name: "Ubicacion",
                table: "Inventarios",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "UnidadMedida",
                table: "Inventarios",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "MovimientosInventario",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    InventarioId = table.Column<int>(type: "int", nullable: false),
                    Cantidad = table.Column<int>(type: "int", nullable: false),
                    FechaMovimiento = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETDATE()"),
                    Motivo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    TipoMovimiento = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    UsuarioId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    UsuarioNombre = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MovimientosInventario", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MovimientosInventario_Inventarios_InventarioId",
                        column: x => x.InventarioId,
                        principalTable: "Inventarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Inventarios_Codigo",
                table: "Inventarios",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MovimientosInventario_InventarioId",
                table: "MovimientosInventario",
                column: "InventarioId");
        }
    }
}
