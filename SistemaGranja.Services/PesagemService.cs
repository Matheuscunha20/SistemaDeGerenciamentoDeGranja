using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using SistemaGranja.Data;
using SistemaGranja.Domain;

namespace SistemaGranja.Services
{
    public class PesagemService : IPesagemService
    {
        private readonly AppDbContext _context;

        public PesagemService(AppDbContext context)
        {
            _context = context;
        }

        public Task<List<Pesagem>> ObterDoAnimalAsync(int animalId) =>
            _context.Pesagens.AsNoTracking()
                .Where(p => p.AnimalId == animalId)
                .OrderBy(p => p.Data).ThenBy(p => p.CriadoEm).ThenBy(p => p.Id)
                .ToListAsync();

        public Task<Pesagem?> ObterPorIdAsync(int id) =>
            _context.Pesagens.Include(p => p.Animal).FirstOrDefaultAsync(p => p.Id == id);

        public async Task RegistrarAsync(Pesagem pesagem)
        {
            ArgumentNullException.ThrowIfNull(pesagem);
            var animal = await _context.Animais.FirstOrDefaultAsync(a => a.Id == pesagem.AnimalId)
                ?? throw new InvalidOperationException("Animal não encontrado.");

            pesagem.Data = pesagem.Data.Date;
            pesagem.Observacoes = pesagem.Observacoes?.Trim() ?? string.Empty;
            pesagem.CriadoEm = DateTime.Now;
            _context.Pesagens.Add(pesagem);
            await AtualizarPesoAtualAsync(animal, pesagem);
            await _context.SaveChangesAsync();
        }

        public async Task<int> RegistrarDoLoteAsync(int loteId, DateTime data, IDictionary<int, double> pesosPorAnimal, string? observacoes = null)
        {
            var validos = pesosPorAnimal.Where(p => p.Value > 0 && p.Value <= 5000).ToDictionary(p => p.Key, p => p.Value);
            if (validos.Count == 0) return 0;

            // Só animais do rebanho que estão neste lote
            var animais = await _context.Animais
                .Where(a => a.LoteId == loteId && a.Ativo && validos.Keys.Contains(a.Id))
                .ToListAsync();

            foreach (var animal in animais)
            {
                var pesagem = new Pesagem
                {
                    AnimalId = animal.Id,
                    Data = data.Date,
                    PesoKg = validos[animal.Id],
                    Observacoes = observacoes?.Trim() ?? string.Empty,
                    CriadoEm = DateTime.Now
                };
                _context.Pesagens.Add(pesagem);
                await AtualizarPesoAtualAsync(animal, pesagem);
            }

            await _context.SaveChangesAsync();
            return animais.Count;
        }

        public async Task<int?> RemoverAsync(int id)
        {
            var pesagem = await _context.Pesagens.FirstOrDefaultAsync(p => p.Id == id);
            if (pesagem == null) return null;

            _context.Pesagens.Remove(pesagem);
            await _context.SaveChangesAsync();

            // O peso atual volta a ser o da pesagem mais recente que sobrou
            var animal = await _context.Animais.FirstOrDefaultAsync(a => a.Id == pesagem.AnimalId);
            var ultima = await _context.Pesagens
                .Where(p => p.AnimalId == pesagem.AnimalId)
                .OrderByDescending(p => p.Data).ThenByDescending(p => p.CriadoEm).ThenByDescending(p => p.Id)
                .FirstOrDefaultAsync();
            if (animal != null && ultima != null && Math.Abs(animal.PesoAtual - ultima.PesoKg) > 0.0001)
            {
                animal.PesoAtual = ultima.PesoKg;
                await _context.SaveChangesAsync();
            }
            return pesagem.AnimalId;
        }

        public async Task<EvolucaoDoPeso> ObterEvolucaoDoAnimalAsync(int animalId) =>
            CalculoDePeso.Evolucao(await ObterDoAnimalAsync(animalId));

        public async Task<EvolucaoDoLote> ObterEvolucaoDoLoteAsync(int loteId, DateTime hoje)
        {
            var lote = await _context.Lotes.AsNoTracking().FirstOrDefaultAsync(l => l.Id == loteId);
            var animais = await _context.Animais.AsNoTracking()
                .Where(a => a.LoteId == loteId && a.Ativo)
                .Select(a => new { a.Id, a.PesoAtual })
                .ToListAsync();
            var ids = animais.Select(a => a.Id).ToList();

            var pesagens = await _context.Pesagens.AsNoTracking()
                .Where(p => ids.Contains(p.AnimalId))
                .ToListAsync();

            var porAnimal = pesagens.GroupBy(p => p.AnimalId)
                .ToDictionary(g => g.Key, g => CalculoDePeso.Evolucao(g));

            var gmds = new Dictionary<int, double?>();
            var ultimas = new Dictionary<int, DateTime?>();
            foreach (var a in animais)
            {
                porAnimal.TryGetValue(a.Id, out var evolucao);
                gmds[a.Id] = evolucao?.Gmd;
                ultimas[a.Id] = evolucao?.Ultima?.Data;
            }

            var comGmd = gmds.Values.Where(g => g.HasValue).Select(g => g!.Value).ToList();
            double? gmdMedio = comGmd.Count > 0 ? comGmd.Average() : null;

            var pesados = animais.Where(a => a.PesoAtual > 0).ToList();
            var pesoMedio = pesados.Count > 0 ? pesados.Average(a => a.PesoAtual) : 0;

            int? dias = null;
            DateTime? previsao = null;
            var atingido = false;
            if (lote?.PesoAlvoKg is double alvo && pesados.Count > 0)
            {
                dias = CalculoDePeso.DiasParaOPeso(pesoMedio, alvo, gmdMedio);
                atingido = dias == 0;
                if (dias.HasValue) previsao = hoje.Date.AddDays(dias.Value);
            }

            // Peso médio em cada data de pesagem (pelo menos 1 animal pesado no dia)
            var pesoMedioPorData = pesagens
                .GroupBy(p => p.Data.Date)
                .OrderBy(g => g.Key)
                .Select(g => new PontoDePeso(g.Key,
                    g.GroupBy(p => p.AnimalId).Select(x => x.OrderBy(p => p.CriadoEm).ThenBy(p => p.Id).Last().PesoKg).Average()))
                .ToList();

            return new EvolucaoDoLote
            {
                Animais = animais.Count,
                AnimaisPesados = pesados.Count,
                PesoMedioKg = pesoMedio,
                PesoTotalKg = pesados.Sum(a => a.PesoAtual),
                GmdMedio = gmdMedio,
                PesoAlvoKg = lote?.PesoAlvoKg,
                DiasParaOPesoDeVenda = dias,
                PrevisaoDeVenda = previsao,
                PesoDeVendaAtingido = atingido,
                PesoMedioPorData = pesoMedioPorData,
                GmdPorAnimal = gmds,
                UltimaPesagemPorAnimal = ultimas
            };
        }

        // A pesagem mais recente (ou do mesmo dia) define o peso atual do animal
        private async Task AtualizarPesoAtualAsync(Animal animal, Pesagem nova)
        {
            var ultimaData = await _context.Pesagens
                .Where(p => p.AnimalId == animal.Id)
                .Select(p => (DateTime?)p.Data)
                .MaxAsync();
            if (ultimaData == null || nova.Data.Date >= ultimaData.Value.Date)
                animal.PesoAtual = nova.PesoKg;
        }
    }
}
