using System;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaGranja.Data.Migrations
{
    /// <inheritdoc />
    // Base do app offline: Uid único, data da última alteração e avisos de exclusão
    public partial class BaseDaSincronizacao : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "AtualizadoEm",
                table: "TiposVacina",
                type: "datetime(6)",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<Guid>(
                name: "Uid",
                table: "TiposVacina",
                type: "char(36)",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                collation: "ascii_general_ci");

            migrationBuilder.AddColumn<DateTime>(
                name: "AtualizadoEm",
                table: "TiposAlimento",
                type: "datetime(6)",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<Guid>(
                name: "Uid",
                table: "TiposAlimento",
                type: "char(36)",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                collation: "ascii_general_ci");

            migrationBuilder.AddColumn<DateTime>(
                name: "AtualizadoEm",
                table: "RegistrosVacinacao",
                type: "datetime(6)",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<Guid>(
                name: "Uid",
                table: "RegistrosVacinacao",
                type: "char(36)",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                collation: "ascii_general_ci");

            migrationBuilder.AddColumn<DateTime>(
                name: "AtualizadoEm",
                table: "RegistrosSaude",
                type: "datetime(6)",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<Guid>(
                name: "Uid",
                table: "RegistrosSaude",
                type: "char(36)",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                collation: "ascii_general_ci");

            migrationBuilder.AddColumn<DateTime>(
                name: "AtualizadoEm",
                table: "Racas",
                type: "datetime(6)",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<Guid>(
                name: "Uid",
                table: "Racas",
                type: "char(36)",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                collation: "ascii_general_ci");

            migrationBuilder.AddColumn<DateTime>(
                name: "AtualizadoEm",
                table: "Pesagens",
                type: "datetime(6)",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<Guid>(
                name: "Uid",
                table: "Pesagens",
                type: "char(36)",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                collation: "ascii_general_ci");

            migrationBuilder.AddColumn<DateTime>(
                name: "AtualizadoEm",
                table: "MovimentacoesEstoqueAlimento",
                type: "datetime(6)",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<Guid>(
                name: "Uid",
                table: "MovimentacoesEstoqueAlimento",
                type: "char(36)",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                collation: "ascii_general_ci");

            migrationBuilder.AddColumn<DateTime>(
                name: "AtualizadoEm",
                table: "Lotes",
                type: "datetime(6)",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<Guid>(
                name: "Uid",
                table: "Lotes",
                type: "char(36)",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                collation: "ascii_general_ci");

            migrationBuilder.AddColumn<DateTime>(
                name: "AtualizadoEm",
                table: "LancamentosFinanceiros",
                type: "datetime(6)",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<Guid>(
                name: "Uid",
                table: "LancamentosFinanceiros",
                type: "char(36)",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                collation: "ascii_general_ci");

            migrationBuilder.AddColumn<DateTime>(
                name: "AtualizadoEm",
                table: "Galpoes",
                type: "datetime(6)",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<Guid>(
                name: "Uid",
                table: "Galpoes",
                type: "char(36)",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                collation: "ascii_general_ci");

            migrationBuilder.AddColumn<DateTime>(
                name: "AtualizadoEm",
                table: "Funcionarios",
                type: "datetime(6)",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<Guid>(
                name: "Uid",
                table: "Funcionarios",
                type: "char(36)",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                collation: "ascii_general_ci");

            migrationBuilder.AddColumn<DateTime>(
                name: "AtualizadoEm",
                table: "Especies",
                type: "datetime(6)",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<Guid>(
                name: "Uid",
                table: "Especies",
                type: "char(36)",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                collation: "ascii_general_ci");

            migrationBuilder.AddColumn<DateTime>(
                name: "AtualizadoEm",
                table: "Coberturas",
                type: "datetime(6)",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<Guid>(
                name: "Uid",
                table: "Coberturas",
                type: "char(36)",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                collation: "ascii_general_ci");

            migrationBuilder.AddColumn<DateTime>(
                name: "AtualizadoEm",
                table: "CategoriasFinanceiras",
                type: "datetime(6)",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<Guid>(
                name: "Uid",
                table: "CategoriasFinanceiras",
                type: "char(36)",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                collation: "ascii_general_ci");

            migrationBuilder.AddColumn<DateTime>(
                name: "AtualizadoEm",
                table: "Animais",
                type: "datetime(6)",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<Guid>(
                name: "Uid",
                table: "Animais",
                type: "char(36)",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                collation: "ascii_general_ci");


            // Registros que já existem ganham um Uid único e a data de agora (antes do índice único)
            migrationBuilder.Sql("UPDATE Animais SET Uid = UUID(), AtualizadoEm = UTC_TIMESTAMP(6);");
            migrationBuilder.Sql("UPDATE CategoriasFinanceiras SET Uid = UUID(), AtualizadoEm = UTC_TIMESTAMP(6);");
            migrationBuilder.Sql("UPDATE Coberturas SET Uid = UUID(), AtualizadoEm = UTC_TIMESTAMP(6);");
            migrationBuilder.Sql("UPDATE Especies SET Uid = UUID(), AtualizadoEm = UTC_TIMESTAMP(6);");
            migrationBuilder.Sql("UPDATE Funcionarios SET Uid = UUID(), AtualizadoEm = UTC_TIMESTAMP(6);");
            migrationBuilder.Sql("UPDATE Galpoes SET Uid = UUID(), AtualizadoEm = UTC_TIMESTAMP(6);");
            migrationBuilder.Sql("UPDATE LancamentosFinanceiros SET Uid = UUID(), AtualizadoEm = UTC_TIMESTAMP(6);");
            migrationBuilder.Sql("UPDATE Lotes SET Uid = UUID(), AtualizadoEm = UTC_TIMESTAMP(6);");
            migrationBuilder.Sql("UPDATE MovimentacoesEstoqueAlimento SET Uid = UUID(), AtualizadoEm = UTC_TIMESTAMP(6);");
            migrationBuilder.Sql("UPDATE Pesagens SET Uid = UUID(), AtualizadoEm = UTC_TIMESTAMP(6);");
            migrationBuilder.Sql("UPDATE Racas SET Uid = UUID(), AtualizadoEm = UTC_TIMESTAMP(6);");
            migrationBuilder.Sql("UPDATE RegistrosSaude SET Uid = UUID(), AtualizadoEm = UTC_TIMESTAMP(6);");
            migrationBuilder.Sql("UPDATE RegistrosVacinacao SET Uid = UUID(), AtualizadoEm = UTC_TIMESTAMP(6);");
            migrationBuilder.Sql("UPDATE TiposAlimento SET Uid = UUID(), AtualizadoEm = UTC_TIMESTAMP(6);");
            migrationBuilder.Sql("UPDATE TiposVacina SET Uid = UUID(), AtualizadoEm = UTC_TIMESTAMP(6);");

            migrationBuilder.CreateTable(
                name: "RegistrosExcluidos",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    FazendaId = table.Column<int>(type: "int", nullable: false),
                    Entidade = table.Column<string>(type: "varchar(60)", maxLength: 60, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Uid = table.Column<Guid>(type: "char(36)", nullable: false, collation: "ascii_general_ci"),
                    ExcluidoEm = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RegistrosExcluidos", x => x.Id);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_TiposVacina_FazendaId_AtualizadoEm",
                table: "TiposVacina",
                columns: new[] { "FazendaId", "AtualizadoEm" });

            migrationBuilder.CreateIndex(
                name: "IX_TiposVacina_Uid",
                table: "TiposVacina",
                column: "Uid",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TiposAlimento_FazendaId_AtualizadoEm",
                table: "TiposAlimento",
                columns: new[] { "FazendaId", "AtualizadoEm" });

            migrationBuilder.CreateIndex(
                name: "IX_TiposAlimento_Uid",
                table: "TiposAlimento",
                column: "Uid",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RegistrosVacinacao_FazendaId_AtualizadoEm",
                table: "RegistrosVacinacao",
                columns: new[] { "FazendaId", "AtualizadoEm" });

            migrationBuilder.CreateIndex(
                name: "IX_RegistrosVacinacao_Uid",
                table: "RegistrosVacinacao",
                column: "Uid",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RegistrosSaude_FazendaId_AtualizadoEm",
                table: "RegistrosSaude",
                columns: new[] { "FazendaId", "AtualizadoEm" });

            migrationBuilder.CreateIndex(
                name: "IX_RegistrosSaude_Uid",
                table: "RegistrosSaude",
                column: "Uid",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Racas_FazendaId_AtualizadoEm",
                table: "Racas",
                columns: new[] { "FazendaId", "AtualizadoEm" });

            migrationBuilder.CreateIndex(
                name: "IX_Racas_Uid",
                table: "Racas",
                column: "Uid",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Pesagens_FazendaId_AtualizadoEm",
                table: "Pesagens",
                columns: new[] { "FazendaId", "AtualizadoEm" });

            migrationBuilder.CreateIndex(
                name: "IX_Pesagens_Uid",
                table: "Pesagens",
                column: "Uid",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MovimentacoesEstoqueAlimento_FazendaId_AtualizadoEm",
                table: "MovimentacoesEstoqueAlimento",
                columns: new[] { "FazendaId", "AtualizadoEm" });

            migrationBuilder.CreateIndex(
                name: "IX_MovimentacoesEstoqueAlimento_Uid",
                table: "MovimentacoesEstoqueAlimento",
                column: "Uid",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Lotes_FazendaId_AtualizadoEm",
                table: "Lotes",
                columns: new[] { "FazendaId", "AtualizadoEm" });

            migrationBuilder.CreateIndex(
                name: "IX_Lotes_Uid",
                table: "Lotes",
                column: "Uid",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LancamentosFinanceiros_FazendaId_AtualizadoEm",
                table: "LancamentosFinanceiros",
                columns: new[] { "FazendaId", "AtualizadoEm" });

            migrationBuilder.CreateIndex(
                name: "IX_LancamentosFinanceiros_Uid",
                table: "LancamentosFinanceiros",
                column: "Uid",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Galpoes_FazendaId_AtualizadoEm",
                table: "Galpoes",
                columns: new[] { "FazendaId", "AtualizadoEm" });

            migrationBuilder.CreateIndex(
                name: "IX_Galpoes_Uid",
                table: "Galpoes",
                column: "Uid",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Funcionarios_FazendaId_AtualizadoEm",
                table: "Funcionarios",
                columns: new[] { "FazendaId", "AtualizadoEm" });

            migrationBuilder.CreateIndex(
                name: "IX_Funcionarios_Uid",
                table: "Funcionarios",
                column: "Uid",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Especies_FazendaId_AtualizadoEm",
                table: "Especies",
                columns: new[] { "FazendaId", "AtualizadoEm" });

            migrationBuilder.CreateIndex(
                name: "IX_Especies_Uid",
                table: "Especies",
                column: "Uid",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Coberturas_FazendaId_AtualizadoEm",
                table: "Coberturas",
                columns: new[] { "FazendaId", "AtualizadoEm" });

            migrationBuilder.CreateIndex(
                name: "IX_Coberturas_Uid",
                table: "Coberturas",
                column: "Uid",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CategoriasFinanceiras_FazendaId_AtualizadoEm",
                table: "CategoriasFinanceiras",
                columns: new[] { "FazendaId", "AtualizadoEm" });

            migrationBuilder.CreateIndex(
                name: "IX_CategoriasFinanceiras_Uid",
                table: "CategoriasFinanceiras",
                column: "Uid",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Animais_FazendaId_AtualizadoEm",
                table: "Animais",
                columns: new[] { "FazendaId", "AtualizadoEm" });

            migrationBuilder.CreateIndex(
                name: "IX_Animais_Uid",
                table: "Animais",
                column: "Uid",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RegistrosExcluidos_FazendaId_ExcluidoEm",
                table: "RegistrosExcluidos",
                columns: new[] { "FazendaId", "ExcluidoEm" });


            // Os índices antigos (só FazendaId) saem depois que os novos existem: o MySQL exige um índice para a chave estrangeira
            migrationBuilder.DropIndex(
                name: "IX_TiposVacina_FazendaId",
                table: "TiposVacina");

            migrationBuilder.DropIndex(
                name: "IX_TiposAlimento_FazendaId",
                table: "TiposAlimento");

            migrationBuilder.DropIndex(
                name: "IX_RegistrosVacinacao_FazendaId",
                table: "RegistrosVacinacao");

            migrationBuilder.DropIndex(
                name: "IX_RegistrosSaude_FazendaId",
                table: "RegistrosSaude");

            migrationBuilder.DropIndex(
                name: "IX_Racas_FazendaId",
                table: "Racas");

            migrationBuilder.DropIndex(
                name: "IX_Pesagens_FazendaId",
                table: "Pesagens");

            migrationBuilder.DropIndex(
                name: "IX_MovimentacoesEstoqueAlimento_FazendaId",
                table: "MovimentacoesEstoqueAlimento");

            migrationBuilder.DropIndex(
                name: "IX_Lotes_FazendaId",
                table: "Lotes");

            migrationBuilder.DropIndex(
                name: "IX_LancamentosFinanceiros_FazendaId",
                table: "LancamentosFinanceiros");

            migrationBuilder.DropIndex(
                name: "IX_Galpoes_FazendaId",
                table: "Galpoes");

            migrationBuilder.DropIndex(
                name: "IX_Funcionarios_FazendaId",
                table: "Funcionarios");

            migrationBuilder.DropIndex(
                name: "IX_Coberturas_FazendaId",
                table: "Coberturas");

            migrationBuilder.DropIndex(
                name: "IX_Animais_FazendaId",
                table: "Animais");

        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RegistrosExcluidos");

            migrationBuilder.DropIndex(
                name: "IX_TiposVacina_FazendaId_AtualizadoEm",
                table: "TiposVacina");

            migrationBuilder.DropIndex(
                name: "IX_TiposVacina_Uid",
                table: "TiposVacina");

            migrationBuilder.DropIndex(
                name: "IX_TiposAlimento_FazendaId_AtualizadoEm",
                table: "TiposAlimento");

            migrationBuilder.DropIndex(
                name: "IX_TiposAlimento_Uid",
                table: "TiposAlimento");

            migrationBuilder.DropIndex(
                name: "IX_RegistrosVacinacao_FazendaId_AtualizadoEm",
                table: "RegistrosVacinacao");

            migrationBuilder.DropIndex(
                name: "IX_RegistrosVacinacao_Uid",
                table: "RegistrosVacinacao");

            migrationBuilder.DropIndex(
                name: "IX_RegistrosSaude_FazendaId_AtualizadoEm",
                table: "RegistrosSaude");

            migrationBuilder.DropIndex(
                name: "IX_RegistrosSaude_Uid",
                table: "RegistrosSaude");

            migrationBuilder.DropIndex(
                name: "IX_Racas_FazendaId_AtualizadoEm",
                table: "Racas");

            migrationBuilder.DropIndex(
                name: "IX_Racas_Uid",
                table: "Racas");

            migrationBuilder.DropIndex(
                name: "IX_Pesagens_FazendaId_AtualizadoEm",
                table: "Pesagens");

            migrationBuilder.DropIndex(
                name: "IX_Pesagens_Uid",
                table: "Pesagens");

            migrationBuilder.DropIndex(
                name: "IX_MovimentacoesEstoqueAlimento_FazendaId_AtualizadoEm",
                table: "MovimentacoesEstoqueAlimento");

            migrationBuilder.DropIndex(
                name: "IX_MovimentacoesEstoqueAlimento_Uid",
                table: "MovimentacoesEstoqueAlimento");

            migrationBuilder.DropIndex(
                name: "IX_Lotes_FazendaId_AtualizadoEm",
                table: "Lotes");

            migrationBuilder.DropIndex(
                name: "IX_Lotes_Uid",
                table: "Lotes");

            migrationBuilder.DropIndex(
                name: "IX_LancamentosFinanceiros_FazendaId_AtualizadoEm",
                table: "LancamentosFinanceiros");

            migrationBuilder.DropIndex(
                name: "IX_LancamentosFinanceiros_Uid",
                table: "LancamentosFinanceiros");

            migrationBuilder.DropIndex(
                name: "IX_Galpoes_FazendaId_AtualizadoEm",
                table: "Galpoes");

            migrationBuilder.DropIndex(
                name: "IX_Galpoes_Uid",
                table: "Galpoes");

            migrationBuilder.DropIndex(
                name: "IX_Funcionarios_FazendaId_AtualizadoEm",
                table: "Funcionarios");

            migrationBuilder.DropIndex(
                name: "IX_Funcionarios_Uid",
                table: "Funcionarios");

            migrationBuilder.DropIndex(
                name: "IX_Especies_FazendaId_AtualizadoEm",
                table: "Especies");

            migrationBuilder.DropIndex(
                name: "IX_Especies_Uid",
                table: "Especies");

            migrationBuilder.DropIndex(
                name: "IX_Coberturas_FazendaId_AtualizadoEm",
                table: "Coberturas");

            migrationBuilder.DropIndex(
                name: "IX_Coberturas_Uid",
                table: "Coberturas");

            migrationBuilder.DropIndex(
                name: "IX_CategoriasFinanceiras_FazendaId_AtualizadoEm",
                table: "CategoriasFinanceiras");

            migrationBuilder.DropIndex(
                name: "IX_CategoriasFinanceiras_Uid",
                table: "CategoriasFinanceiras");

            migrationBuilder.DropIndex(
                name: "IX_Animais_FazendaId_AtualizadoEm",
                table: "Animais");

            migrationBuilder.DropIndex(
                name: "IX_Animais_Uid",
                table: "Animais");

            migrationBuilder.DropColumn(
                name: "AtualizadoEm",
                table: "TiposVacina");

            migrationBuilder.DropColumn(
                name: "Uid",
                table: "TiposVacina");

            migrationBuilder.DropColumn(
                name: "AtualizadoEm",
                table: "TiposAlimento");

            migrationBuilder.DropColumn(
                name: "Uid",
                table: "TiposAlimento");

            migrationBuilder.DropColumn(
                name: "AtualizadoEm",
                table: "RegistrosVacinacao");

            migrationBuilder.DropColumn(
                name: "Uid",
                table: "RegistrosVacinacao");

            migrationBuilder.DropColumn(
                name: "AtualizadoEm",
                table: "RegistrosSaude");

            migrationBuilder.DropColumn(
                name: "Uid",
                table: "RegistrosSaude");

            migrationBuilder.DropColumn(
                name: "AtualizadoEm",
                table: "Racas");

            migrationBuilder.DropColumn(
                name: "Uid",
                table: "Racas");

            migrationBuilder.DropColumn(
                name: "AtualizadoEm",
                table: "Pesagens");

            migrationBuilder.DropColumn(
                name: "Uid",
                table: "Pesagens");

            migrationBuilder.DropColumn(
                name: "AtualizadoEm",
                table: "MovimentacoesEstoqueAlimento");

            migrationBuilder.DropColumn(
                name: "Uid",
                table: "MovimentacoesEstoqueAlimento");

            migrationBuilder.DropColumn(
                name: "AtualizadoEm",
                table: "Lotes");

            migrationBuilder.DropColumn(
                name: "Uid",
                table: "Lotes");

            migrationBuilder.DropColumn(
                name: "AtualizadoEm",
                table: "LancamentosFinanceiros");

            migrationBuilder.DropColumn(
                name: "Uid",
                table: "LancamentosFinanceiros");

            migrationBuilder.DropColumn(
                name: "AtualizadoEm",
                table: "Galpoes");

            migrationBuilder.DropColumn(
                name: "Uid",
                table: "Galpoes");

            migrationBuilder.DropColumn(
                name: "AtualizadoEm",
                table: "Funcionarios");

            migrationBuilder.DropColumn(
                name: "Uid",
                table: "Funcionarios");

            migrationBuilder.DropColumn(
                name: "AtualizadoEm",
                table: "Especies");

            migrationBuilder.DropColumn(
                name: "Uid",
                table: "Especies");

            migrationBuilder.DropColumn(
                name: "AtualizadoEm",
                table: "Coberturas");

            migrationBuilder.DropColumn(
                name: "Uid",
                table: "Coberturas");

            migrationBuilder.DropColumn(
                name: "AtualizadoEm",
                table: "CategoriasFinanceiras");

            migrationBuilder.DropColumn(
                name: "Uid",
                table: "CategoriasFinanceiras");

            migrationBuilder.DropColumn(
                name: "AtualizadoEm",
                table: "Animais");

            migrationBuilder.DropColumn(
                name: "Uid",
                table: "Animais");

            migrationBuilder.CreateIndex(
                name: "IX_TiposVacina_FazendaId",
                table: "TiposVacina",
                column: "FazendaId");

            migrationBuilder.CreateIndex(
                name: "IX_TiposAlimento_FazendaId",
                table: "TiposAlimento",
                column: "FazendaId");

            migrationBuilder.CreateIndex(
                name: "IX_RegistrosVacinacao_FazendaId",
                table: "RegistrosVacinacao",
                column: "FazendaId");

            migrationBuilder.CreateIndex(
                name: "IX_RegistrosSaude_FazendaId",
                table: "RegistrosSaude",
                column: "FazendaId");

            migrationBuilder.CreateIndex(
                name: "IX_Racas_FazendaId",
                table: "Racas",
                column: "FazendaId");

            migrationBuilder.CreateIndex(
                name: "IX_Pesagens_FazendaId",
                table: "Pesagens",
                column: "FazendaId");

            migrationBuilder.CreateIndex(
                name: "IX_MovimentacoesEstoqueAlimento_FazendaId",
                table: "MovimentacoesEstoqueAlimento",
                column: "FazendaId");

            migrationBuilder.CreateIndex(
                name: "IX_Lotes_FazendaId",
                table: "Lotes",
                column: "FazendaId");

            migrationBuilder.CreateIndex(
                name: "IX_LancamentosFinanceiros_FazendaId",
                table: "LancamentosFinanceiros",
                column: "FazendaId");

            migrationBuilder.CreateIndex(
                name: "IX_Galpoes_FazendaId",
                table: "Galpoes",
                column: "FazendaId");

            migrationBuilder.CreateIndex(
                name: "IX_Funcionarios_FazendaId",
                table: "Funcionarios",
                column: "FazendaId");

            migrationBuilder.CreateIndex(
                name: "IX_Coberturas_FazendaId",
                table: "Coberturas",
                column: "FazendaId");

            migrationBuilder.CreateIndex(
                name: "IX_Animais_FazendaId",
                table: "Animais",
                column: "FazendaId");
        }
    }
}
