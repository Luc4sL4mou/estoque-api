using System.ComponentModel.DataAnnotations;

namespace Estoque.Api.Contratos;

public class Paginacao
{
    [Range(1, 100_000)]
    public int Pagina { get; set; } = 1;

    // O teto impede que um pedido traga a tabela inteira.
    [Range(1, 100)]
    public int Tamanho { get; set; } = 20;
}

public static class PaginacaoExtensoes
{
    // Use somente em consultas ordenadas; sem ORDER BY as páginas podem repetir itens.
    public static IQueryable<T> Paginar<T>(this IQueryable<T> consulta, Paginacao p) =>
        consulta.Skip((p.Pagina - 1) * p.Tamanho).Take(p.Tamanho);
}
