using System.Linq;

namespace SistemaGranja.Domain
{
    // Validação de CNPJ (dígitos verificadores)
    public static class Cnpj
    {
        public static bool EhValido(string? texto)
        {
            var cnpj = CpfAttribute.SomenteNumeros(texto);
            if (cnpj.Length != 14 || cnpj.Distinct().Count() == 1) return false;

            int Digito(int quantidade)
            {
                int[] pesos = quantidade == 12
                    ? new[] { 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2 }
                    : new[] { 6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2 };
                var soma = 0;
                for (var i = 0; i < quantidade; i++) soma += (cnpj[i] - '0') * pesos[i];
                var resto = soma % 11;
                return resto < 2 ? 0 : 11 - resto;
            }

            return Digito(12) == cnpj[12] - '0' && Digito(13) == cnpj[13] - '0';
        }

        // CPF (11 dígitos) ou CNPJ (14 dígitos) válido
        public static bool CpfOuCnpjValido(string? texto)
        {
            var numeros = CpfAttribute.SomenteNumeros(texto);
            return numeros.Length == 11 ? CpfAttribute.EhValido(numeros) : EhValido(numeros);
        }
    }
}
