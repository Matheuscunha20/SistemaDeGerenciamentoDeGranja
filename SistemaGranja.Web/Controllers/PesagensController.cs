using SistemaGranja.Web.Identidade;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using SistemaGranja.Domain;
using SistemaGranja.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

// Pesagens dos animais: uma por vez ou do lote inteiro
[Authorize]
public class PesagensController : Controller
{
    private readonly IPesagemService _pesagens;
    private readonly IAnimalService _animais;
    private readonly ILoteService _lotes;

    public PesagensController(IPesagemService pesagens, IAnimalService animais, ILoteService lotes)
    {
        _pesagens = pesagens;
        _animais = animais;
        _lotes = lotes;
    }

    // GET: Pesagens/Create?animalId=5
    public async Task<IActionResult> Create(int? animalId)
    {
        var pesagem = new Pesagem { AnimalId = animalId ?? 0 };
        await CarregarAnimaisAsync(pesagem.AnimalId);
        ViewData["VoltarParaAnimal"] = animalId;
        return View(pesagem);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("AnimalId,Data,PesoKg,Observacoes")] Pesagem pesagem, int? voltarParaAnimal, string? continuar)
    {
        ModelState.Remove(nameof(Pesagem.Animal));
        if (pesagem.Data.Date > DateTime.Today)
            ModelState.AddModelError(nameof(Pesagem.Data), "A data da pesagem não pode ser no futuro.");

        var animal = pesagem.AnimalId > 0 ? await _animais.ObterPorIdComRelacionamentosAsync(pesagem.AnimalId) : null;
        if (animal == null || !animal.Ativo)
            ModelState.AddModelError(nameof(Pesagem.AnimalId), "Selecione um animal do rebanho.");

        if (!ModelState.IsValid)
        {
            await CarregarAnimaisAsync(pesagem.AnimalId);
            ViewData["VoltarParaAnimal"] = voltarParaAnimal;
            return View(pesagem);
        }

        await _pesagens.RegistrarAsync(pesagem);
        TempData["Sucesso"] = $"Pesagem de {animal!.TagIdentificacao} registrada: {pesagem.PesoKg:N1} kg.";

        // "Salvar e pesar outro": volta para o formulário com a mesma data
        if (!string.IsNullOrEmpty(continuar))
            return RedirectToAction(nameof(Create));
        return RedirectToAction("Details", "Animais", new { id = pesagem.AnimalId });
    }

    // GET: Pesagens/Lote/3 — pesar todos os animais do lote numa tela só
    public async Task<IActionResult> Lote(int? id)
    {
        if (id == null) return NotFound();
        var lote = await _lotes.ObterComAnimaisAsync(id.Value);
        if (lote == null) return NotFound();
        if (!lote.Animais.Any())
        {
            TempData["Erro"] = "Este lote não tem animais para pesar.";
            return RedirectToAction("Details", "Lotes", new { id });
        }

        ViewData["Evolucao"] = await _pesagens.ObterEvolucaoDoLoteAsync(lote.Id, DateTime.Today);
        ViewData["Data"] = DateTime.Today;
        return View(lote);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Lote(int id, DateTime data, string? observacoes, Dictionary<int, double?> pesos)
    {
        var lote = await _lotes.ObterComAnimaisAsync(id);
        if (lote == null) return NotFound();

        if (data.Date > DateTime.Today || data == default)
        {
            TempData["Erro"] = "Informe uma data de pesagem válida (hoje ou antes).";
            return RedirectToAction(nameof(Lote), new { id });
        }

        var informados = (pesos ?? new())
            .Where(p => p.Value is > 0)
            .ToDictionary(p => p.Key, p => p.Value!.Value);

        if (informados.Count == 0)
        {
            TempData["Erro"] = "Digite o peso de pelo menos um animal.";
            return RedirectToAction(nameof(Lote), new { id });
        }

        var registradas = await _pesagens.RegistrarDoLoteAsync(id, data, informados, observacoes);
        TempData["Sucesso"] = registradas == 1
            ? "1 pesagem registrada no lote."
            : $"{registradas} pesagens registradas no lote.";
        return RedirectToAction("Details", "Lotes", new { id });
    }

    // POST: Pesagens/Delete/5
    [Authorize(Policy = Politicas.Gestao)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var animalId = await _pesagens.RemoverAsync(id);
        if (animalId == null) return NotFound();
        TempData["Sucesso"] = "Pesagem excluída.";
        return RedirectToAction("Details", "Animais", new { id = animalId });
    }

    private async Task CarregarAnimaisAsync(int animalSelecionado)
    {
        var animais = await _animais.ObterTodosComRelacionamentosAsync();
        ViewData["Animais"] = new SelectList(
            animais.Select(a => new
            {
                a.Id,
                Texto = a.TagIdentificacao +
                        (string.IsNullOrEmpty(a.Nome) ? "" : $" - {a.Nome}") +
                        (a.PesoAtual > 0 ? $" · último peso {a.PesoAtual:N1} kg" : "")
            }),
            "Id", "Texto", animalSelecionado);
    }
}
