using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaGranja.Data.Migrations
{
    /// <inheritdoc />
    // Planos (Grátis, Produtor, Fazenda), validade do plano e teste grátis
    public partial class PlanosELimites : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Plano",
                table: "Fazendas",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "PlanoValidoAte",
                table: "Fazendas",
                type: "datetime(6)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "TesteGratisAte",
                table: "Fazendas",
                type: "datetime(6)",
                nullable: true);

            // Fazendas que já existem ganham 30 dias de teste com tudo liberado
            migrationBuilder.Sql("UPDATE Fazendas SET TesteGratisAte = DATE_ADD(CURDATE(), INTERVAL 30 DAY) WHERE Demonstracao = 0;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Plano",
                table: "Fazendas");

            migrationBuilder.DropColumn(
                name: "PlanoValidoAte",
                table: "Fazendas");

            migrationBuilder.DropColumn(
                name: "TesteGratisAte",
                table: "Fazendas");
        }
    }
}
