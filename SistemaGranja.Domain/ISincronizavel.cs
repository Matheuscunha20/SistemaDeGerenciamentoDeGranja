using System;

namespace SistemaGranja.Domain
{
    // Registro que vai para o app offline (Fase 6).
    // O app cria registros sem internet: por isso cada um tem um identificador único (Uid) gerado
    // em qualquer lugar, além do Id numérico do servidor. AtualizadoEm diz o que mudou desde a
    // última sincronização. Os dois são preenchidos sozinhos ao salvar.
    public interface ISincronizavel : IPertenceAFazenda
    {
        Guid Uid { get; set; }
        DateTime AtualizadoEm { get; set; }
    }
}
