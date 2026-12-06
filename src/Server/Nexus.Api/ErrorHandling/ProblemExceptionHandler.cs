using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Nexus.Application.Abstractions;
using Nexus.SharedKernel;

namespace Nexus.Api.ErrorHandling;

/// <summary>Converte exceções conhecidas em respostas ProblemDetails consistentes.</summary>
internal sealed partial class ProblemExceptionHandler(IProblemDetailsService problems, ILogger<ProblemExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var (status, code, title, errors) = exception switch
        {
            ValidationException v => (
                StatusCodes.Status400BadRequest,
                "dados_invalidos",
                "Os dados enviados são inválidos.",
                v.Errors.GroupBy(e => e.PropertyName).ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray())),
            ConcurrencyConflictException c => (StatusCodes.Status409Conflict, c.Code, c.Message, null),
            DomainRuleException d => (StatusCodes.Status409Conflict, d.Code, d.Message, null),
            AuthenticationFailedException a => (StatusCodes.Status401Unauthorized, "nao_autenticado", a.Message, null),
            NotFoundException n => (StatusCodes.Status404NotFound, "nao_encontrado", n.Message, null),
            ForbiddenException f => (StatusCodes.Status403Forbidden, "proibido", f.Message, null),
            UnauthorizedAccessException => (StatusCodes.Status403Forbidden, "proibido", "Acesso negado.", null),
            BadHttpRequestException b => (b.StatusCode, "requisicao_invalida", "Requisição inválida.", null),
            _ => (StatusCodes.Status500InternalServerError, "erro_interno", "Ocorreu um erro inesperado.", (Dictionary<string, string[]>?)null),
        };

        if (status >= 500)
        {
            LogUnhandled(logger, exception);
        }

        httpContext.Response.StatusCode = status;
        var details = new ProblemDetails { Status = status, Title = title };
        details.Extensions["code"] = code;
        if (errors is not null)
        {
            details.Extensions["errors"] = errors;
        }

        return await problems.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = details,
            Exception = exception,
        });
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Erro não tratado.")]
    private static partial void LogUnhandled(ILogger logger, Exception exception);
}
