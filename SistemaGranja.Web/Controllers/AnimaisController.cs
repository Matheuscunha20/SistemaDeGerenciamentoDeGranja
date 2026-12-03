using SistemaGranja.Web.Identidade;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SistemaGranja.Domain;
using SistemaGranja.Services;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

[Authorize]
public class AnimaisController : Controller
{
    private readonly IAnimalService _animalService;
    private readonly IGalpaoService _galpaoService;
    private readonly ILoteService _loteService;
    private readonly IEspecieService _especieService;
    private readonly IRacaService _racaService;
    private readonly IVacinacaoService _vacinacaoService;
    private readonly ISaudeService _saudeService;
    private readonly ISaidaDeAnimaisService _saidaService;
    private readonly IPesagemService _pesagemService;
    private readonly IReproducaoService _reproducaoService;

    public static readonly string[] EstadosDeSaude = { "Saudável", "Em observação", "Em tratamento", "Em quarentena" };

    public AnimaisController(
        IAnimalService animalService,
        IGalpaoService galpaoService,
        ILoteService loteService,
        IEspecieService especieService,
        IRacaService racaService,
        IVacinacaoService vacinacaoService,
        ISaudeService saudeService,
        ISaidaDeAnimaisService saidaService, IPesagemService pesagemService, IReproducaoService reproducaoService)
    {
        _reproducaoService = reproducaoService;
        _pesagemService = pesagemService;
        _saidaService = saidaService;
        _animalService = animalService;
        _galpaoService = galpaoService;
        _loteService = loteService;
        _especieService = especieService;
        _racaService = racaService;
        _vacinacaoService = vacinacaoService;
        _saudeService = saudeService;
    }

    // GET: Animais?busca=&especieId=&galpaoId=&statusSaude=
    public async Task<IActionResult> Index(string? busca, int? especieId, int? galpaoId, string? statusSaude, string? situacao)
    {
        // situacao=saidas: animais que saíram do rebanho (vendidos, mortos...)
        var saidas = situacao == "saidas";
        var animais = await _animalService.ObterFiltradosAsync(busca, especieId, galpaoId, statusSaude, saidas);
        ViewData["Saidas"] = saidas;

        ViewData["Busca"] = busca;
        ViewData["StatusSaude"] = statusSaude;
        ViewData["FiltroEspecies"] = new SelectList(await _especieService.ObterTodasAsync(), "Id", "Nome", especieId);
        ViewData["FiltroGalpoes"] = new SelectList(await _galpaoService.ObterTodosAsync(), "Id", "NomeOuNumero", galpaoId);
        ViewData["FiltroStatus"] = new SelectList(EstadosDeSaude, statusSaude);
        ViewData["FiltroAtivo"] = !string.IsNullOrWhiteSpace(busca) || especieId.HasValue || galpaoId.HasValue || !string.IsNullOrWhiteSpace(statusSaude);

        return View(animais);
    }

    // GET: Animais/RacasPorEspecie?especieId=1
    // Usado pelo formulário para atualizar a lista de raças quando a espécie muda
    [HttpGet]
    public async Task<IActionResult> RacasPorEspecie(int especieId)
    {
        var racas = await _racaService.ObterTodasAsync(especieId);
        return Json(racas.Select(r => new { id = r.Id, nome = r.Nome }));
    }

    // GET: Animais/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();
        var animal = await _animalService.ObterPorIdComRelacionamentosAsync(id.Value);
        if (animal == null) return NotFound();

        ViewData["Vacinacoes"] = (await _vacinacaoService.ObterHistoricoAsync(animalId: animal.Id)).ToList();
        ViewData["OcorrenciasSaude"] = (await _saudeService.ObterHistoricoAsync(animalId: animal.Id)).ToList();
        var pesagens = await _pesagemService.ObterDoAnimalAsync(animal.Id);
        ViewData["Pesagens"] = pesagens;
        ViewData["EvolucaoPeso"] = SistemaGranja.Services.CalculoDePeso.Evolucao(pesagens);
        ViewData["Coberturas"] = await _reproducaoService.ObterDaFemeaAsync(animal.Id);
        ViewData["Filhos"] = await _reproducaoService.ObterFilhosAsync(animal.Id);
        return View(animal);
    }

    public class FormularioSaida
    {
        public int AnimalId { get; set; }
        public MotivoSaidaAnimal Motivo { get; set; } = MotivoSaidaAnimal.Venda;
        public DateTime Data { get; set; } = DateTime.Today;
        public decimal? Valor { get; set; }
        public FormaPagamento FormaPagamento { get; set; } = FormaPagamento.Pix;
        public bool Recebido { get; set; } = true;
        public string? Comprador { get; set; }
        public string? Observacoes { get; set; }
    }

    // GET: Animais/Saida/5 — venda, morte, abate...
    [Authorize(Policy = Politicas.Gestao)]
    public async Task<IActionResult> Saida(int? id)
    {
        if (id == null) return NotFound();
        var animal = await _animalService.ObterPorIdComRelacionamentosAsync(id.Value);
        if (animal == null) return NotFound();
        if (!animal.Ativo) return RedirectToAction(nameof(Details), new { id });

        ViewData["Animal"] = animal;
        return View(new FormularioSaida { AnimalId = animal.Id });
    }

    // POST: Animais/Saida/5
    [Authorize(Policy = Politicas.Gestao)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Saida(int id, FormularioSaida formulario)
    {
        var resultado = await _saidaService.RegistrarSaidaAsync(new DadosSaida
        {
            AnimalIds = new List<int> { id },
            Motivo = formulario.Motivo,
            Data = formulario.Data,
            ValorTotal = formulario.Valor,
            FormaPagamento = formulario.FormaPagamento,
            Recebido = formulario.Recebido,
            Comprador = formulario.Comprador,
            Observacoes = formulario.Observacoes
        });

        if (resultado.Erro != null)
        {
            ModelState.AddModelError(string.Empty, resultado.Erro);
            ViewData["Animal"] = await _animalService.ObterPorIdComRelacionamentosAsync(id);
            return View(formulario);
        }

        TempData["Sucesso"] = resultado.Receita != null
            ? $"Saída registrada. Receita de {resultado.Receita.Valor:C} lançada no financeiro{(resultado.Receita.Pago ? "" : " como conta a receber")}."
            : "Saída do rebanho registrada.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // POST: Animais/VoltarAoRebanho/5 — desfaz uma saída registrada por engano
    [Authorize(Policy = Politicas.Gestao)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> VoltarAoRebanho(int id)
    {
        var erro = await _saidaService.VoltarAoRebanhoAsync(id);
        if (erro == null)
            TempData["Sucesso"] = "O animal voltou ao rebanho. Se houve receita de venda, confira e exclua no financeiro.";
        else
            TempData["Erro"] = erro;
        return RedirectToAction(nameof(Details), new { id });
    }

    // GET: Animais/Create
    public async Task<IActionResult> Create()
    {
        var animal = new Animal();
        await CarregarListasAsync(animal, null);
        return View(animal);
    }

    // POST: Animais/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("TagIdentificacao,Nome,RacaId,DataNascimento,Sexo,PesoAtual,StatusSaude,GalpaoId,LoteId,MaeId,PaiId")] Animal animal,
        int? especieId,
        [FromServices] IPlanoService planos)
    {
        LimparValidacaoDeNavegacao();
        await ValidarAsync(animal);

        // Limite de animais do plano
        var situacao = await planos.ObterSituacaoAsync();
        if (!situacao.PodeAdicionarAnimais())
            ModelState.AddModelError(string.Empty, situacao.MensagemLimiteDeAnimais);

        if (ModelState.IsValid)
        {
            await _animalService.AdicionarAsync(animal);
            TempData["Sucesso"] = $"Animal {animal.TagIdentificacao} cadastrado com sucesso.";
            return RedirectToAction(nameof(Index));
        }

        await CarregarListasAsync(animal, especieId);
        return View(animal);
    }

    // GET: Animais/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();
        var animal = await _animalService.ObterPorIdComRelacionamentosAsync(id.Value);
        if (animal == null) return NotFound();

        await CarregarListasAsync(animal, animal.Raca?.EspecieId);
        return View(animal);
    }

    // POST: Animais/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        [Bind("Id,TagIdentificacao,Nome,RacaId,DataNascimento,Sexo,PesoAtual,StatusSaude,GalpaoId,LoteId,MaeId,PaiId")] Animal animal,
        int? especieId)
    {
        if (id != animal.Id) return NotFound();

        LimparValidacaoDeNavegacao();
        await ValidarAsync(animal);

        if (ModelState.IsValid)
        {
            try
            {
                await _animalService.AtualizarAsync(animal);
            }
            catch (DbUpdateConcurrencyException)
            {
                if (await _animalService.ObterPorIdComRelacionamentosAsync(animal.Id) == null) return NotFound();
                throw;
            }
            TempData["Sucesso"] = $"Animal {animal.TagIdentificacao} atualizado com sucesso.";
            return RedirectToAction(nameof(Index));
        }

        await CarregarListasAsync(animal, especieId);
        return View(animal);
    }

    // GET: Animais/Delete/5
    [Authorize(Policy = Politicas.Gestao)]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();
        var animal = await _animalService.ObterPorIdComRelacionamentosAsync(id.Value);
        if (animal == null) return NotFound();
        return View(animal);
    }

    // POST: Animais/Delete/5
    [Authorize(Policy = Politicas.Gestao)]
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        await _animalService.RemoverAsync(id);
        TempData["Sucesso"] = "Animal excluído com sucesso.";
        return RedirectToAction(nameof(Index));
    }

    // Regras que dependem do banco de dados
    private async Task ValidarAsync(Animal animal)
    {
        if (!string.IsNullOrWhiteSpace(animal.TagIdentificacao)
            && await _animalService.ExisteTagAsync(animal.TagIdentificacao, animal.Id == 0 ? null : animal.Id))
        {
            ModelState.AddModelError(nameof(Animal.TagIdentificacao), "Já existe um animal com este brinco/tag.");
        }

        if (animal.DataNascimento > System.DateTime.Today)
        {
            ModelState.AddModelError(nameof(Animal.DataNascimento), "A data de nascimento não pode ser no futuro.");
        }

        // Não deixa colocar o animal num galpão que já está lotado
        if (animal.GalpaoId.HasValue)
        {
            var galpao = await _galpaoService.ObterPorIdAsync(animal.GalpaoId.Value);
            if (galpao != null)
            {
                var ocupados = await _galpaoService.ContarAnimaisAsync(galpao.Id, animal.Id == 0 ? null : animal.Id);
                if (ocupados >= galpao.CapacidadeMaxima)
                {
                    ModelState.AddModelError(nameof(Animal.GalpaoId),
                        $"O galpão {galpao.NomeOuNumero} está lotado ({ocupados} de {galpao.CapacidadeMaxima}). Escolha outro galpão.");
                }
            }
        }
    }

    // Os objetos relacionados não vêm do formulário, só os Ids
    private void LimparValidacaoDeNavegacao()
    {
        ModelState.Remove(nameof(Animal.Galpao));
        ModelState.Remove(nameof(Animal.Lote));
        ModelState.Remove(nameof(Animal.Raca));
        ModelState.Remove(nameof(Animal.RegistrosSaude));
        ModelState.Remove(nameof(Animal.RegistrosVacinacao));
        ModelState.Remove(nameof(Animal.Pesagens));
        ModelState.Remove(nameof(Animal.Mae));
        ModelState.Remove(nameof(Animal.Pai));
    }

    // Galpões com a ocupação no nome, ex.: "Galpão 1 (12/50)". Lotados ficam desabilitados,
    // exceto o galpão onde o animal já está.
    private async Task<List<SelectListItem>> MontarListaDeGalpoesAsync(Animal animal)
    {
        var ocupacao = await _galpaoService.ObterOcupacaoAsync();
        var itens = new List<SelectListItem>();

        foreach (var galpao in await _galpaoService.ObterTodosAsync())
        {
            var ocupados = ocupacao.GetValueOrDefault(galpao.Id);
            var lotado = ocupados >= galpao.CapacidadeMaxima;
            var ehGalpaoAtual = animal.GalpaoId == galpao.Id;

            itens.Add(new SelectListItem
            {
                Value = galpao.Id.ToString(),
                Text = $"{galpao.NomeOuNumero} ({ocupados}/{galpao.CapacidadeMaxima})" + (lotado ? " - lotado" : ""),
                Selected = ehGalpaoAtual,
                Disabled = lotado && !ehGalpaoAtual
            });
        }

        return itens;
    }

    // Prepara as listas suspensas do formulário
    private async Task CarregarListasAsync(Animal animal, int? especieId)
    {
        // Se a espécie não veio do formulário, descobre pela raça escolhida
        if (especieId == null && animal.RacaId.HasValue)
        {
            var raca = await _racaService.ObterPorIdAsync(animal.RacaId.Value);
            especieId = raca?.EspecieId;
        }

        var racas = especieId.HasValue
            ? await _racaService.ObterTodasAsync(especieId.Value)
            : Enumerable.Empty<Raca>();

        ViewData["EspecieId"] = new SelectList(await _especieService.ObterTodasAsync(), "Id", "Nome", especieId);
        ViewData["RacaId"] = new SelectList(racas, "Id", "Nome", animal.RacaId);
        ViewData["GalpaoId"] = await MontarListaDeGalpoesAsync(animal);
        // Só lotes ativos, mais o lote atual do animal caso ele já tenha sido encerrado
        var lotes = (await _loteService.ObterAtivosAsync())
            .Select(l => new SelectListItem(l.CodigoLote, l.Id.ToString()))
            .ToList();
        if (animal.LoteId.HasValue && lotes.All(l => l.Value != animal.LoteId.ToString()))
        {
            var loteAtual = await _loteService.ObterPorIdAsync(animal.LoteId.Value);
            if (loteAtual != null)
                lotes.Insert(0, new SelectListItem($"{loteAtual.CodigoLote} (encerrado)", loteAtual.Id.ToString()));
        }
        ViewData["LoteId"] = lotes;

        // Genealogia: mãe entre as fêmeas e pai entre os machos (também os que já saíram)
        var genealogia = (await _animalService.ObterParaGenealogiaAsync()).Where(a => a.Id != animal.Id).ToList();
        string Texto(Animal a) => a.TagIdentificacao + (string.IsNullOrEmpty(a.Nome) ? "" : $" - {a.Nome}") + (a.Ativo ? "" : " (fora do rebanho)");
        ViewData["MaeId"] = new SelectList(genealogia.Where(a => ReproducaoService.EhFemea(a.Sexo)).Select(a => new { a.Id, Texto = Texto(a) }), "Id", "Texto", animal.MaeId);
        ViewData["PaiId"] = new SelectList(genealogia.Where(a => !ReproducaoService.EhFemea(a.Sexo)).Select(a => new { a.Id, Texto = Texto(a) }), "Id", "Texto", animal.PaiId);
    }
}
