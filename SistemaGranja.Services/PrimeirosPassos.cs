using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using SistemaGranja.Data;

namespace SistemaGranja.Services
{
    public record PassoInicial(string Titulo, string Descricao, bool Feito, string Controller, string Action);

    // Lista de primeiros passos de uma fazenda nova (some do painel quando tudo estiver feito)
    public interface IPrimeirosPassosService
    {
        Task<List<PassoInicial>> ObterAsync(bool ehDono);
    }

    public class PrimeirosPassosService : IPrimeirosPassosService
    {
        private readonly AppDbContext _db;

        public PrimeirosPassosService(AppDbContext db)
        {
            _db = db;
        }

        public async Task<List<PassoInicial>> ObterAsync(bool ehDono)
        {
            var passos = new List<PassoInicial>
            {
                new("Cadastre um galpão ou piquete", "Onde os animais ficam.", await _db.Galpoes.AnyAsync(), "Galpoes", "Create"),
                new("Crie um lote", "Agrupe os animais para manejo, pesagem e custos.", await _db.Lotes.AnyAsync(), "Lotes", "Create"),
                new("Cadastre seus animais", "Brinco, raça, sexo, nascimento e peso.", await _db.Animais.AnyAsync(), "Animais", "Create"),
                new("Registre uma pesagem", "Para acompanhar o ganho de peso.", await _db.Pesagens.AnyAsync(p => p.Observacoes != "Peso no cadastro"), "Pesagens", "Create"),
                new("Registre uma vacina", "A agenda passa a avisar os reforços.", await _db.RegistrosVacinacao.AnyAsync(), "Vacinacoes", "Create"),
            };
            if (ehDono)
                passos.Add(new("Convide sua equipe", "Gerente e funcionários com acesso próprio.", await _db.Convites.AnyAsync() || await _db.Users.CountAsync(u => u.FazendaId == _db.FazendaAtualId) > 1, "Equipe", "Index"));
            return passos;
        }
    }
}
