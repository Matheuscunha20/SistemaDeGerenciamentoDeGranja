using System;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaGranja.Data.Migrations
{
    /// <inheritdoc />
    // Reprodução (coberturas, diagnóstico, parto) e genealogia (mãe e pai)
    public partial class ReproducaoEGenealogia : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "DiasGestacao",
                table: "Especies",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MaeId",
                table: "Animais",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PaiId",
                table: "Animais",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Coberturas",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    FazendaId = table.Column<int>(type: "int", nullable: false),
                    FemeaId = table.Column<int>(type: "int", nullable: false),
                    MachoId = table.Column<int>(type: "int", nullable: true),
                    Tipo = table.Column<int>(type: "int", nullable: false),
                    Data = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    ReprodutorExterno = table.Column<string>(type: "varchar(120)", maxLength: 120, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Diagnostico = table.Column<int>(type: "int", nullable: false),
                    DataDiagnostico = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    PartoPrevisto = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    DataParto = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    NascidosVivos = table.Column<int>(type: "int", nullable: true),
                    NascidosMortos = table.Column<int>(type: "int", nullable: true),
                    Observacoes = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    CriadoEm = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Coberturas", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Coberturas_Animais_FemeaId",
                        column: x => x.FemeaId,
                        principalTable: "Animais",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Coberturas_Animais_MachoId",
                        column: x => x.MachoId,
                        principalTable: "Animais",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_Coberturas_Fazendas_FazendaId",
                        column: x => x.FazendaId,
                        principalTable: "Fazendas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_Animais_MaeId",
                table: "Animais",
                column: "MaeId");

            migrationBuilder.CreateIndex(
                name: "IX_Animais_PaiId",
                table: "Animais",
                column: "PaiId");

            migrationBuilder.CreateIndex(
                name: "IX_Coberturas_FazendaId",
                table: "Coberturas",
                column: "FazendaId");

            migrationBuilder.CreateIndex(
                name: "IX_Coberturas_FemeaId",
                table: "Coberturas",
                column: "FemeaId");

            migrationBuilder.CreateIndex(
                name: "IX_Coberturas_MachoId",
                table: "Coberturas",
                column: "MachoId");

            migrationBuilder.AddForeignKey(
                name: "FK_Animais_Animais_MaeId",
                table: "Animais",
                column: "MaeId",
                principalTable: "Animais",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_Animais_Animais_PaiId",
                table: "Animais",
                column: "PaiId",
                principalTable: "Animais",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            // Gestação padrão das espécies que já existem (para prever o parto)
            migrationBuilder.Sql("UPDATE Especies SET DiasGestacao = 283 WHERE Nome = 'Bovino' AND DiasGestacao IS NULL;");
            migrationBuilder.Sql("UPDATE Especies SET DiasGestacao = 310 WHERE Nome = 'Bubalino' AND DiasGestacao IS NULL;");
            migrationBuilder.Sql("UPDATE Especies SET DiasGestacao = 114 WHERE Nome = 'Suíno' AND DiasGestacao IS NULL;");
            migrationBuilder.Sql("UPDATE Especies SET DiasGestacao = 150 WHERE Nome IN ('Ovino', 'Caprino') AND DiasGestacao IS NULL;");
            migrationBuilder.Sql("UPDATE Especies SET DiasGestacao = 340 WHERE Nome = 'Equino' AND DiasGestacao IS NULL;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Animais_Animais_MaeId",
                table: "Animais");

            migrationBuilder.DropForeignKey(
                name: "FK_Animais_Animais_PaiId",
                table: "Animais");

            migrationBuilder.DropTable(
                name: "Coberturas");

            migrationBuilder.DropIndex(
                name: "IX_Animais_MaeId",
                table: "Animais");

            migrationBuilder.DropIndex(
                name: "IX_Animais_PaiId",
                table: "Animais");

            migrationBuilder.DropColumn(
                name: "DiasGestacao",
                table: "Especies");

            migrationBuilder.DropColumn(
                name: "MaeId",
                table: "Animais");

            migrationBuilder.DropColumn(
                name: "PaiId",
                table: "Animais");
        }
    }
}
