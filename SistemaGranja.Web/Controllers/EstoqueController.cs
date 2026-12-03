using SistemaGranja.Web.Identidade;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SistemaGranja.Domain;
using SistemaGranja.Services;
using System;
using System.Linq;
using System.Threading.Tasks;

[Authorize]
public class EstoqueController : Controller
{
    private readonly IEstoqueService _estoqueService;
    private readonly ITipoAlimentoService _tipoAlimentoService;
    private readonly IFuncionarioService _funcionarioService;
    private readonly ILoteService _loteService;

    public EstoqueController(IEstoqueService estoqueService, ITipoAlimentoService tipoAlimentoService, IFuncionarioService funcionarioService, ILoteService loteService)
    {
        _loteService = loteService;
        _estoqueService = estoqueService;
        _tipoAlimentoService = tipoAlimentoService;
        _funcionarioService = funcionarioService;
    }

    // GET: Estoque — saldo atual de cada alimento
    public async Task<IActionResult> Index()
    {
        ViewData["GastoUltimos30Dias"] = await _estoqueService.ObterGastoComComprasAsync(DateTime.Today.AddDays(-30), DateTime.Today);
        return View(await _estoqueService.ObterSaldosAsync());
    }

    // GET: Estoque/Movimentacoes?tipoAlimentoId=&tipo=&de=&ate=
    public async Task<IActionResult> Movimentacoes(int? tipoAlimentoId, TipoMovimentacaoEstoque? tipo, DateTime? de, DateTime? ate)
    {
        ViewData["Tipo"] = tipo;
        ViewData["De"] = de?.ToString("yyyy-MM-dd");
        ViewData["Ate"] = ate?.ToString("yyyy-MM-dd");
        ViewData["FiltroAlimentos"] = new SelectList(await _tipoAlimentoService.ObterTodosAsync(), "Id", "Nome", tipoAlimentoId);
        ViewData["FiltroAtivo"] = tipoAlimentoId.HasValue || tipo.HasValue || de.HasValue || ate.HasValue;

        return View(await _estoqueService.ObterMovimentacoesAsync(tipoAlimentoId, tipo, de, ate));
    }

    // GET: Estoque/Create?tipoAlimentoId=1&tipo=EntradaCompra
    public async Task<IActionResult> Create(int? tipoAlimentoId, TipoMovimentacaoEstoque? tipo, int? loteId)
    {
        var movimentacao = new MovimentacaoEstoqueAlimento
        {
            TipoAlimentoId = tipoAlimentoId ?? 0,
            TipoMovimentacao = tipo ?? (loteId.HasValue ? TipoMovimentacaoEstoque.SaidaConsumo : TipoMovimentacaoEstoque.EntradaCompra),
            LoteId = loteId
        };

        await CarregarListasAsync(movimentacao);
        return View(movimentacao);
    }

    // POST: Estoque/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("TipoAlimentoId,DataMovimentacao,TipoMovimentacao,Quantidade,PrecoUnitario,FornecedorOuDestino,NotaFiscal,FuncionarioId,Observacoes,LoteId")] MovimentacaoEstoqueAlimento movimentacao,
        bool lancarNoFinanceiro = false, bool despesaPaga = false)
    {
        // Funcionário não vê o financeiro: a compra dele vai como conta a pagar, para o dono/gerente conferir
        if (!User.PodeGerenciar())
        {
            lancarNoFinanceiro = true;
            despesaPaga = false;
        }
        ViewData["LancarNoFinanceiro"] = lancarNoFinanceiro;
        ViewData["DespesaPaga"] = despesaPaga;
        LimparValidacaoDeNavegacao();
        await ValidarAsync(movimentacao);

        if (!ModelState.IsValid)
        {
            await CarregarListasAsync(movimentacao);
            return View(movimentacao);
        }

        await _estoqueService.AdicionarAsync(movimentacao, lancarNoFinanceiro, despesaPaga);
        var saldo = await _estoqueService.ObterSaldoAsync(movimentacao.TipoAlimentoId);
        var despesa = await _estoqueService.ObterDespesaDaCompraAsync(movimentacao.Id);
        TempData["Sucesso"] = $"{movimentacao.TipoMovimentacao.NomeExibicao()} registrada. Saldo atual: {saldo:N2} {movimentacao.UnidadeMedida}."
            + (despesa != null ? $" Despesa de {despesa.Valor:C} lançada no financeiro{(despesa.Pago ? "" : " como conta a pagar")}." : "");
        return RedirectToAction(nameof(Index));
    }

    // GET: Estoque/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();
        var movimentacao = await _estoqueService.ObterPorIdAsync(id.Value);
        if (movimentacao == null) return NotFound();

        ViewData["DespesaLigada"] = await _estoqueService.ObterDespesaDaCompraAsync(movimentacao.Id);
        await CarregarListasAsync(movimentacao);
        return View(movimentacao);
    }

    // POST: Estoque/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id,
        [Bind("Id,TipoAlimentoId,DataMovimentacao,TipoMovimentacao,Quantidade,PrecoUnitario,FornecedorOuDestino,NotaFiscal,FuncionarioId,Observacoes,LoteId")] MovimentacaoEstoqueAlimento movimentacao)
    {
        if (id != movimentacao.Id) return NotFound();

        LimparValidacaoDeNavegacao();
        await ValidarAsync(movimentacao);

        if (!ModelState.IsValid)
        {
            await CarregarListasAsync(movimentacao);
            return View(movimentacao);
        }

        // Se trocou o alimento, o alimento antigo não pode ficar negativo
        var original = await _estoqueService.ObterPorIdAsync(id);
        if (original == null) return NotFound();
        if (original.TipoAlimentoId != movimentacao.TipoAlimentoId && original.TipoMovimentacao.EhEntrada())
        {
            var saldoAntigoSemEsta = await _estoqueService.ObterSaldoAsync(original.TipoAlimentoId, id);
            if (saldoAntigoSemEsta < 0)
            {
                ModelState.AddModelError(nameof(MovimentacaoEstoqueAlimento.TipoAlimentoId),
                    $"Não dá para trocar o alimento: o estoque de {original.TipoAlimento?.Nome} ficaria negativo.");
                await CarregarListasAsync(movimentacao);
                return View(movimentacao);
            }
        }

        try
        {
            await _estoqueService.AtualizarAsync(movimentacao);
        }
        catch (DbUpdateConcurrencyException)
        {
            if (await _estoqueService.ObterPorIdAsync(movimentacao.Id) == null) return NotFound();
            throw;
        }

        TempData["Sucesso"] = "Movimentação atualizada.";
        return RedirectToAction(nameof(Movimentacoes));
    }

    // GET: Estoque/Delete/5
    [Authorize(Policy = Politicas.Gestao)]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();
        var movimentacao = await _estoqueService.ObterPorIdAsync(id.Value);
        if (movimentacao == null) return NotFound();

        // Excluir uma entrada não pode deixar o saldo negativo
        var saldoSemEsta = await _estoqueService.ObterSaldoAsync(movimentacao.TipoAlimentoId, movimentacao.Id);
        ViewData["SaldoDepois"] = saldoSemEsta;
        return View(movimentacao);
    }

    // POST: Estoque/Delete/5
    [Authorize(Policy = Politicas.Gestao)]
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var movimentacao = await _estoqueService.ObterPorIdAsync(id);
        if (movimentacao == null) return RedirectToAction(nameof(Movimentacoes));

        var saldoSemEsta = await _estoqueService.ObterSaldoAsync(movimentacao.TipoAlimentoId, id);
        if (saldoSemEsta < 0)
        {
            TempData["Erro"] = "Esta entrada não pode ser excluída: o estoque ficaria negativo, porque parte dela já foi consumida.";
            return RedirectToAction(nameof(Delete), new { id });
        }

        await _estoqueService.RemoverAsync(id);
        TempData["Sucesso"] = "Movimentação excluída.";
        return RedirectToAction(nameof(Movimentacoes));
    }

    private async Task ValidarAsync(MovimentacaoEstoqueAlimento movimentacao)
    {
        // Lote só vale para saída por consumo
        if (movimentacao.TipoMovimentacao != TipoMovimentacaoEstoque.SaidaConsumo)
            movimentacao.LoteId = null;

        if (movimentacao.DataMovimentacao.Date > DateTime.Today)
            ModelState.AddModelError(nameof(MovimentacaoEstoqueAlimento.DataMovimentacao), "A data não pode ser no futuro.");

        if (movimentacao.TipoAlimentoId <= 0 || movimentacao.Quantidade <= 0)
            return;

        // O saldo final do alimento não pode ficar negativo
        var saldoSemEsta = await _estoqueService.ObterSaldoAsync(
            movimentacao.TipoAlimentoId, movimentacao.Id == 0 ? null : movimentacao.Id);
        var saldoDepois = saldoSemEsta + movimentacao.QuantidadeComSinal;

        if (saldoDepois < 0)
        {
            ModelState.AddModelError(nameof(MovimentacaoEstoqueAlimento.Quantidade),
                $"Estoque insuficiente. Saldo disponível: {Math.Max(saldoSemEsta, 0):N2}.");
        }
    }

    private void LimparValidacaoDeNavegacao()
    {
        ModelState.Remove(nameof(MovimentacaoEstoqueAlimento.TipoAlimento));
        ModelState.Remove(nameof(MovimentacaoEstoqueAlimento.Funcionario));
        ModelState.Remove(nameof(MovimentacaoEstoqueAlimento.Lote));
    }

    private async Task CarregarListasAsync(MovimentacaoEstoqueAlimento movimentacao)
    {
        // Alimentos com o saldo atual no texto, ex.: "Ração de engorda (1.250,00 Kg)"
        var saldos = await _estoqueService.ObterSaldosAsync();
        ViewData["Alimentos"] = saldos.ToList();

        var funcionarios = (await _funcionarioService.ObterTodosAsync(true)).ToList();
        if (movimentacao.FuncionarioId.HasValue && funcionarios.All(f => f.Id != movimentacao.FuncionarioId))
        {
            var quemRegistrou = await _funcionarioService.ObterPorIdAsync(movimentacao.FuncionarioId.Value);
            if (quemRegistrou != null) funcionarios.Insert(0, quemRegistrou);
        }
        ViewData["Funcionarios"] = new SelectList(funcionarios, "Id", "NomeCompleto", movimentacao.FuncionarioId);

        // Lotes ativos, mais o lote já escolhido (caso tenha sido encerrado)
        var lotes = (await _loteService.ObterTodosAsync()).Where(l => l.Ativo || l.Id == movimentacao.LoteId).ToList();
        ViewData["Lotes"] = new SelectList(lotes, "Id", "CodigoLote", movimentacao.LoteId);
    }
}
