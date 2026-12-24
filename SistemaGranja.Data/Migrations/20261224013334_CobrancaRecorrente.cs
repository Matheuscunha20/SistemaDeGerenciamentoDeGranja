using System;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaGranja.Data.Migrations
{
    /// <inheritdoc />
    public partial class CobrancaRecorrente : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CobrancaAssinaturaId",
                table: "Fazendas",
                type: "varchar(60)",
                maxLength: 60,
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "CobrancaClienteId",
                table: "Fazendas",
                type: "varchar(60)",
                maxLength: 60,
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<int>(
                name: "CobrancaPlano",
                table: "Fazendas",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "EventosDeCobranca",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    EventoId = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Tipo = table.Column<string>(type: "varchar(60)", maxLength: 60, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    FazendaId = table.Column<int>(type: "int", nullable: true),
                    PagamentoId = table.Column<string>(type: "varchar(60)", maxLength: 60, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    AssinaturaId = table.Column<string>(type: "varchar(60)", maxLength: 60, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Valor = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    Vencimento = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    FormaDePagamento = table.Column<string>(type: "varchar(30)", maxLength: 30, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    RecebidoEm = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EventosDeCobranca", x => x.Id);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_Fazendas_CobrancaAssinaturaId",
                table: "Fazendas",
                column: "CobrancaAssinaturaId");

            migrationBuilder.CreateIndex(
                name: "IX_EventosDeCobranca_EventoId",
                table: "EventosDeCobranca",
                column: "EventoId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EventosDeCobranca_FazendaId",
                table: "EventosDeCobranca",
                column: "FazendaId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EventosDeCobranca");

            migrationBuilder.DropIndex(
                name: "IX_Fazendas_CobrancaAssinaturaId",
                table: "Fazendas");

            migrationBuilder.DropColumn(
                name: "CobrancaAssinaturaId",
                table: "Fazendas");

            migrationBuilder.DropColumn(
                name: "CobrancaClienteId",
                table: "Fazendas");

            migrationBuilder.DropColumn(
                name: "CobrancaPlano",
                table: "Fazendas");
        }
    }
}
