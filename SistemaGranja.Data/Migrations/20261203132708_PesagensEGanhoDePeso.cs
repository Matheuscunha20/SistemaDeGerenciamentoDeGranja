using System;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaGranja.Data.Migrations
{
    /// <inheritdoc />
    // Histórico de pesagens (ganho de peso) e peso de venda do lote
    public partial class PesagensEGanhoDePeso : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<double>(
                name: "PesoAlvoKg",
                table: "Lotes",
                type: "double",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Pesagens",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    FazendaId = table.Column<int>(type: "int", nullable: false),
                    AnimalId = table.Column<int>(type: "int", nullable: false),
                    Data = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    PesoKg = table.Column<double>(type: "double", nullable: false),
                    Observacoes = table.Column<string>(type: "varchar(300)", maxLength: 300, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    CriadoEm = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Pesagens", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Pesagens_Animais_AnimalId",
                        column: x => x.AnimalId,
                        principalTable: "Animais",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Pesagens_Fazendas_FazendaId",
                        column: x => x.FazendaId,
                        principalTable: "Fazendas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_Pesagens_AnimalId_Data",
                table: "Pesagens",
                columns: new[] { "AnimalId", "Data" });

            migrationBuilder.CreateIndex(
                name: "IX_Pesagens_FazendaId",
                table: "Pesagens",
                column: "FazendaId");

            // O peso que cada animal já tinha vira a primeira pesagem do histórico
            migrationBuilder.Sql(
                "INSERT INTO Pesagens (FazendaId, AnimalId, Data, PesoKg, Observacoes, CriadoEm) " +
                "SELECT FazendaId, Id, CURDATE(), PesoAtual, 'Peso cadastrado antes do histórico', NOW() " +
                "FROM Animais WHERE PesoAtual > 0;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Pesagens");

            migrationBuilder.DropColumn(
                name: "PesoAlvoKg",
                table: "Lotes");
        }
    }
}
