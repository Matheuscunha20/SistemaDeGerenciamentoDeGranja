using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using SistemaGranja.Domain;
using SistemaGranja.Services;

namespace SistemaGranja.Web.Identidade
{
    // Tela que depende do plano: sem o recurso, mostra o convite para mudar de plano
    public class RequerRecursoAttribute : TypeFilterAttribute
    {
        public RequerRecursoAttribute(Recurso recurso) : base(typeof(FiltroDeRecurso))
        {
            Arguments = new object[] { recurso };
        }

        private class FiltroDeRecurso : IAsyncActionFilter
        {
            private readonly Recurso _recurso;
            private readonly IPlanoService _planos;
            private readonly IModelMetadataProvider _metadados;

            public FiltroDeRecurso(Recurso recurso, IPlanoService planos, IModelMetadataProvider metadados)
            {
                _recurso = recurso;
                _planos = planos;
                _metadados = metadados;
            }

            public async Task OnActionExecutionAsync(ActionExecutingContext contexto, ActionExecutionDelegate proximo)
            {
                var situacao = await _planos.ObterSituacaoAsync();
                if (situacao.Tem(_recurso))
                {
                    await proximo();
                    return;
                }

                contexto.Result = new ViewResult
                {
                    ViewName = "~/Views/Plano/Bloqueado.cshtml",
                    ViewData = new ViewDataDictionary(_metadados, contexto.ModelState) { Model = _recurso }
                };
            }
        }
    }
}
