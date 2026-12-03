using SistemaGranja.Web.Identidade;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using SistemaGranja.Domain;
using SistemaGranja.Services;

// Reprodução: coberturas/inseminações, diagnóstico de prenhez e partos
[Authorize]
public class ReproducaoController : Controller
{
    private readonly IReproducaoService _reproducao;
    private readonly IAnimalService _animais;

    public ReproducaoController(IReproducaoService reproducao, IAnimalService animais)
    {
        _reproducao = reproducao;
        _animais = animais;
    }

    // GET: Reproducao?aba=andamento|historico
    public async Task<IActionResult> Index(string aba = "andamento")
    {
        var emAndamento = aba != "historico";
        ViewData["Aba"] = emAndamento ? "andamento" : "historico";
        ViewData["Indicadores"] = await _reproducao.ObterIndicadoresAsync(DateTime.Today.AddMonths(-12), DateTime.Today);
        return View(await _reproducao.ObterAsync(emAndamento));
    }

    public async Task<IActionResult> Create(int? femeaId)
    {
        var cobertura = new Cobertura { FemeaId = femeaId ?? 0 };
        await CarregarListasAsync(cobertura);
        return View(cobertura);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("FemeaId,MachoId,Tipo,Data,ReprodutorExterno,Diagnostico,DataDiagnostico,Observacoes")] Cobertura cobertura)
    {
        LimparNavegacao();
        foreach (var erro in await _reproducao.ValidarAsync(cobertura)) ModelState.AddModelError(string.Empty, erro);
        if (!ModelState.IsValid)
        {
            await CarregarListasAsync(cobertura);
            return View(cobertura);
        }

        await _reproducao.SalvarAsync(cobertura);
        TempData["Sucesso"] = cobertura.PartoPrevisto.HasValue
            ? $"Cobertura registrada. Parto previsto para {cobertura.PartoPrevisto:dd/MM/yyyy}."
            : "Cobertura registrada. Para prever o parto, informe os dias de gestação da espécie em Cadastros > Espécies.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();
        var cobertura = await _reproducao.ObterPorIdAsync(id.Value);
        if (cobertura == null) return NotFound();
        await CarregarListasAsync(cobertura);
        return View(cobertura);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,FemeaId,MachoId,Tipo,Data,ReprodutorExterno,Diagnostico,DataDiagnostico,Observacoes")] Cobertura cobertura)
    {
        if (id != cobertura.Id) return NotFound();
        if (await _reproducao.ObterPorIdAsync(id) == null) return NotFound();
        LimparNavegacao();
        foreach (var erro in await _reproducao.ValidarAsync(cobertura)) ModelState.AddModelError(string.Empty, erro);
        if (!ModelState.IsValid)
        {
            await CarregarListasAsync(cobertura);
            return View(cobertura);
        }

        await _reproducao.SalvarAsync(cobertura);
        TempData["Sucesso"] = "Cobertura atualizada.";
        return RedirectToAction(nameof(Index));
    }

    // POST: Reproducao/Diagnostico/5 — botões "Prenhe" / "Vazia" da lista
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Diagnostico(int id, ResultadoPrenhez resultado)
    {
        if (await _reproducao.ObterPorIdAsync(id) == null) return NotFound();
        await _reproducao.RegistrarDiagnosticoAsync(id, resultado, DateTime.Today);
        TempData["Sucesso"] = $"Diagnóstico registrado: {resultado.NomeExibicao()}.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Parto(int? id)
    {
        if (id == null) return NotFound();
        var cobertura = await _reproducao.ObterPorIdAsync(id.Value);
        if (cobertura == null) return NotFound();
        if (cobertura.DataParto.HasValue) return RedirectToAction(nameof(Index), new { aba = "historico" });
        return View(cobertura);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Parto(int id, DateTime data, int vivos, int mortos, string? observacoes, List<FilhoteNovo>? filhotes,
        [FromServices] IPlanoService planos)
    {
        var cobertura = await _reproducao.ObterPorIdAsync(id);
        if (cobertura == null) return NotFound();

        // Filhotes entram no rebanho: respeitam o limite do plano
        var novos = (filhotes ?? new()).Count(f => !string.IsNullOrWhiteSpace(f.Tag));
        var situacao = await planos.ObterSituacaoAsync();
        if (novos > 0 && !situacao.PodeAdicionarAnimais(novos))
        {
            ModelState.AddModelError(string.Empty, $"Seu plano {situacao.Atual.Nome} tem vaga para mais {situacao.VagasDeAnimais} animal(is). Registre o parto sem cadastrar os filhotes ou veja os planos em Meu plano.");
            ViewData["Filhotes"] = filhotes;
            ViewData["Vivos"] = vivos;
            ViewData["Mortos"] = mortos;
            return View(cobertura);
        }

        var resultado = await _reproducao.RegistrarPartoAsync(id, data, vivos, mortos, filhotes ?? new(), observacoes);
        if (!resultado.Sucesso)
        {
            foreach (var erro in resultado.Erros) ModelState.AddModelError(string.Empty, erro);
            ViewData["Filhotes"] = filhotes;
            ViewData["Vivos"] = vivos;
            ViewData["Mortos"] = mortos;
            return View(cobertura);
        }

        TempData["Sucesso"] = $"Parto de {cobertura.Femea?.TagIdentificacao} registrado: {vivos} nascido(s) vivo(s)" +
            (resultado.FilhotesCadastrados > 0 ? $", {resultado.FilhotesCadastrados} filhote(s) cadastrado(s) no rebanho." : ".");
        return RedirectToAction(nameof(Index), new { aba = "historico" });
    }

    [Authorize(Policy = Politicas.Gestao)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        if (!await _reproducao.RemoverAsync(id)) return NotFound();
        TempData["Sucesso"] = "Registro de reprodução excluído.";
        return RedirectToAction(nameof(Index));
    }

    private void LimparNavegacao()
    {
        ModelState.Remove(nameof(Cobertura.Femea));
        ModelState.Remove(nameof(Cobertura.Macho));
    }

    private async Task CarregarListasAsync(Cobertura cobertura)
    {
        var animais = await _animais.ObterParaGenealogiaAsync();
        string Texto(Animal a) => a.TagIdentificacao + (string.IsNullOrEmpty(a.Nome) ? "" : $" - {a.Nome}") + (a.Ativo ? "" : " (fora do rebanho)");

        ViewData["Femeas"] = new SelectList(
            animais.Where(a => ReproducaoService.EhFemea(a.Sexo) && (a.Ativo || a.Id == cobertura.FemeaId))
                   .Select(a => new { a.Id, Texto = Texto(a) }), "Id", "Texto", cobertura.FemeaId);
        ViewData["Machos"] = new SelectList(
            animais.Where(a => !ReproducaoService.EhFemea(a.Sexo) && (a.Ativo || a.Id == cobertura.MachoId))
                   .Select(a => new { a.Id, Texto = Texto(a) }), "Id", "Texto", cobertura.MachoId);
    }
}
