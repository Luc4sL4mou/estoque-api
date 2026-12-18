using Estoque.Api.Contratos;
using Estoque.Api.Dados;
using Estoque.Api.Servicos;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Estoque.Api.Controllers;

[ApiController]
[Route("api/produtos/{produtoId:int}/movimentacoes")]
public class MovimentacoesController(EstoqueContext banco, ServicoDeEstoque estoque) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<MovimentacaoSaida>>> Listar(int produtoId, [FromQuery] Paginacao paginacao)
    {
        if (!await banco.Produtos.AnyAsync(p => p.Id == produtoId)) return NotFound();

        return await banco.Movimentacoes
            .Where(m => m.ProdutoId == produtoId)
            .OrderByDescending(m => m.Id)
            .Paginar(paginacao)
            .Select(m => new MovimentacaoSaida(m.Id, m.ProdutoId, m.Tipo, m.Quantidade, m.CriadaEmUtc))
            .ToListAsync();
    }

    [HttpPost]
    public async Task<ActionResult<MovimentacaoSaida>> Registrar(int produtoId, MovimentacaoEntrada entrada)
    {
        var (m, falha) = await estoque.Movimentar(produtoId, entrada.Tipo, entrada.Quantidade);

        if (falha == FalhaDeMovimentacao.ProdutoNaoEncontrado) return NotFound();
        if (falha == FalhaDeMovimentacao.SaldoInsuficiente)
            return Problem(statusCode: StatusCodes.Status409Conflict, title: "Saldo insuficiente para a saída.");

        return StatusCode(StatusCodes.Status201Created,
            new MovimentacaoSaida(m!.Id, m.ProdutoId, m.Tipo, m.Quantidade, m.CriadaEmUtc));
    }
}
