using Microsoft.AspNetCore.Diagnostics;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Estoque.Api.Erros;

// Deixar o banco recusar evita a corrida entre "consultar se existe" e "gravar".
public class ConflitoHandler(IProblemDetailsService problemas) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext contexto, Exception erro, CancellationToken cancelamento)
    {
        // 2601 e 2627: valor único repetido. 547: restrição ou chave estrangeira.
        if (erro is not DbUpdateException { InnerException: SqlException { Number: 547 or 2601 or 2627 } })
            return false;

        contexto.Response.StatusCode = StatusCodes.Status409Conflict;
        return await problemas.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = contexto,
            ProblemDetails =
            {
                Status = StatusCodes.Status409Conflict,
                Title = "O registro repete um valor único ou está em uso por outro."
            }
        });
    }
}
