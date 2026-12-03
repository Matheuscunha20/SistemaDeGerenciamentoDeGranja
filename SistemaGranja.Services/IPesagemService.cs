using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using SistemaGranja.Domain;

namespace SistemaGranja.Services
{
    public interface IPesagemService
    {
        // Histórico do animal, da mais antiga para a mais recente
        Task<List<Pesagem>> ObterDoAnimalAsync(int animalId);

        Task<Pesagem?> ObterPorIdAsync(int id);

        // Registra a pesagem; se for a mais recente, vira o "peso atual" do animal
        Task RegistrarAsync(Pesagem pesagem);

        // Pesagem do lote inteiro: um peso por animal (animais sem peso informado ficam de fora)
        Task<int> RegistrarDoLoteAsync(int loteId, DateTime data, IDictionary<int, double> pesosPorAnimal, string? observacoes = null);

        // Remove a pesagem e recalcula o peso atual do animal
        Task<int?> RemoverAsync(int id);

        // Ganho de peso do animal (GMD, total ganho...)
        Task<EvolucaoDoPeso> ObterEvolucaoDoAnimalAsync(int animalId);

        // Ganho de peso do lote: peso médio, GMD médio e previsão de venda
        Task<EvolucaoDoLote> ObterEvolucaoDoLoteAsync(int loteId, DateTime hoje);
    }
}
