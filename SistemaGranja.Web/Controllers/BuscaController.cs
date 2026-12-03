using SistemaGranja.Web.Identidade;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SistemaGranja.Data;
using SistemaGranja.Domain;

// Busca geral: animais, lotes, galpões, alimentos e (para dono/gerente) lançamentos e funcionários
[Authorize]
public class BuscaController : Controller
{
    private const int Limite = 20;
    private readonly AppDbContext _db;

    public BuscaController(AppDbContext db)
    {
        _db = db;
    }

    public class Resultado
    {
        public string Termo { get; set; } = string.Empty;
        public List<Animal> Animais { get; set; } = new();
        public List<Lote> Lotes { get; set; } = new();
        public List<Galpao> Galpoes { get; set; } = new();
        public List<TipoAlimento> Alimentos { get; set; } = new();
        public List<LancamentoFinanceiro> Lancamentos { get; set; } = new();
        public List<Funcionario> Funcionarios { get; set; } = new();
        public int Total => Animais.Count + Lotes.Count + Galpoes.Count + Alimentos.Count + Lancamentos.Count + Funcionarios.Count;
    }

    public async Task<IActionResult> Index(string? q)
    {
        var termo = (q ?? string.Empty).Trim();
        var resultado = new Resultado { Termo = termo };
        if (termo.Length < 2) return View(resultado);

        // Brinco exato e só um animal no rebanho: vai direto para ele
        resultado.Animais = await _db.Animais.AsNoTracking()
            .Include(a => a.Raca).ThenInclude(r => r!.Especie)
            .Include(a => a.Lote)
            .Where(a => a.TagIdentificacao.Contains(termo) || a.Nome.Contains(termo))
            .OrderByDescending(a => a.Ativo).ThenBy(a => a.TagIdentificacao)
            .Take(Limite).ToListAsync();
        var exato = resultado.Animais.Where(a => a.Ativo && string.Equals(a.TagIdentificacao, termo, StringComparison.OrdinalIgnoreCase)).ToList();
        if (exato.Count == 1 && resultado.Animais.Count == 1)
            return RedirectToAction("Details", "Animais", new { id = exato[0].Id });

        resultado.Lotes = await _db.Lotes.AsNoTracking()
            .Where(l => l.CodigoLote.Contains(termo) || l.Descricao.Contains(termo))
            .OrderByDescending(l => l.Ativo).ThenBy(l => l.CodigoLote).Take(Limite).ToListAsync();
        resultado.Galpoes = await _db.Galpoes.AsNoTracking()
            .Where(g => g.NomeOuNumero.Contains(termo))
            .OrderBy(g => g.NomeOuNumero).Take(Limite).ToListAsync();
        resultado.Alimentos = await _db.TiposAlimento.AsNoTracking()
            .Where(t => t.Nome.Contains(termo))
            .OrderBy(t => t.Nome).Take(Limite).ToListAsync();

        if (User.PodeGerenciar())
        {
            resultado.Lancamentos = await _db.LancamentosFinanceiros.AsNoTracking()
                .Include(l => l.Categoria)
                .Where(l => l.Descricao.Contains(termo) || l.Observacoes.Contains(termo))
                .OrderByDescending(l => l.Data).Take(Limite).ToListAsync();
            resultado.Funcionarios = await _db.Funcionarios.AsNoTracking()
                .Where(f => f.NomeCompleto.Contains(termo))
                .OrderBy(f => f.NomeCompleto).Take(Limite).ToListAsync();
        }

        return View(resultado);
    }
}
