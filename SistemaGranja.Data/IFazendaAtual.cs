namespace SistemaGranja.Data
{
    // Informa qual é a fazenda de quem está usando o sistema agora.
    // Na aplicação web, vem do login (claim "FazendaId").
    public interface IFazendaAtual
    {
        int? FazendaId { get; }

        // Quem está usando (e-mail). Sem usuário (cadastro de conta, tarefas automáticas, testes),
        // as alterações não vão para o histórico.
        string? Usuario => null;
    }
}
