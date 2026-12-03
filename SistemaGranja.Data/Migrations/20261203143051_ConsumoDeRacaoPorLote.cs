using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaGranja.Data.Migrations
{
    /// <inheritdoc />
    public partial class ConsumoDeRacaoPorLote : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "LoteId",
                table: "MovimentacoesEstoqueAlimento",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_MovimentacoesEstoqueAlimento_LoteId",
                table: "MovimentacoesEstoqueAlimento",
                column: "LoteId");

            migrationBuilder.AddForeignKey(
                name: "FK_MovimentacoesEstoqueAlimento_Lotes_LoteId",
                table: "MovimentacoesEstoqueAlimento",
                column: "LoteId",
                principalTable: "Lotes",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_MovimentacoesEstoqueAlimento_Lotes_LoteId",
                table: "MovimentacoesEstoqueAlimento");

            migrationBuilder.DropIndex(
                name: "IX_MovimentacoesEstoqueAlimento_LoteId",
                table: "MovimentacoesEstoqueAlimento");

            migrationBuilder.DropColumn(
                name: "LoteId",
                table: "MovimentacoesEstoqueAlimento");
        }
    }
}
