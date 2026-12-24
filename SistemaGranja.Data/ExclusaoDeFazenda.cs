using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;

namespace SistemaGranja.Data
{
    // Apaga uma fazenda inteira: todos os registros dela, os usuários e a própria fazenda.
    // Usado na limpeza das fazendas de demonstração (e, no futuro, no "excluir minha conta").
    public static class ExclusaoDeFazenda
    {
        public static async Task ApagarTudoAsync(AppDbContext db, int fazendaId)
        {
            db.DefinirFazenda(fazendaId);
            db.HistoricoDesligado = true;

            // Mãe e pai apontam para outros animais: solta esses vínculos primeiro
            var comGenealogia = await db.Animais.Where(a => a.MaeId != null || a.PaiId != null).ToListAsync();
            foreach (var a in comGenealogia) { a.MaeId = null; a.PaiId = null; }
            await db.SaveChangesAsync();

            // Dos registros que dependem de outros para os cadastros básicos
            async Task Apagar<T>(DbSet<T> tabela) where T : class
            {
                tabela.RemoveRange(await tabela.ToListAsync());
                await db.SaveChangesAsync();
            }
            await Apagar(db.RegistrosAlteracao);
            await Apagar(db.Pesagens);
            await Apagar(db.Coberturas);
            await Apagar(db.RegistrosVacinacao);
            await Apagar(db.RegistrosSaude);
            await Apagar(db.LancamentosFinanceiros);
            await Apagar(db.MovimentacoesEstoqueAlimento);
            await Apagar(db.Animais);
            await Apagar(db.Lotes);
            await Apagar(db.Galpoes);
            await Apagar(db.TiposAlimento);
            await Apagar(db.TiposVacina);
            await Apagar(db.Funcionarios);
            await Apagar(db.Racas);
            await Apagar(db.Especies);
            await Apagar(db.CategoriasFinanceiras);
            await Apagar(db.Convites);
            db.RegistrosExcluidos.RemoveRange(await db.RegistrosExcluidos.Where(r => r.FazendaId == fazendaId).ToListAsync());
            await db.SaveChangesAsync();

            // Usuários (login, permissões e tokens saem junto, em cascata) e a fazenda
            db.Users.RemoveRange(await db.Users.Where(u => u.FazendaId == fazendaId).ToListAsync());
            await db.SaveChangesAsync();
            var fazenda = await db.Fazendas.FirstOrDefaultAsync(f => f.Id == fazendaId);
            if (fazenda != null)
            {
                db.Fazendas.Remove(fazenda);
                await db.SaveChangesAsync();
            }
        }
    }
}
