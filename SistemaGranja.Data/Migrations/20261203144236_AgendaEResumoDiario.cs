using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaGranja.Data.Migrations
{
    /// <inheritdoc />
    // Resumo diário da agenda por e-mail
    public partial class AgendaEResumoDiario : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "ResumoDiarioAtivo",
                table: "Fazendas",
                type: "tinyint(1)",
                nullable: false,
                defaultValue: true); // fazendas que já existem também recebem o resumo

            migrationBuilder.AddColumn<DateTime>(
                name: "UltimoResumoEm",
                table: "Fazendas",
                type: "datetime(6)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ResumoDiarioAtivo",
                table: "Fazendas");

            migrationBuilder.DropColumn(
                name: "UltimoResumoEm",
                table: "Fazendas");
        }
    }
}
