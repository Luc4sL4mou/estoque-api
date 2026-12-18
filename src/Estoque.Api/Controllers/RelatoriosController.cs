using Estoque.Api.Contratos;
using Estoque.Api.Dados;
using Estoque.Api.Dominio;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Estoque.Api.Controllers;

public record EstoqueBaixo(int Id, string Nome, string Sku, int Saldo, int EstoqueMinimo, string Fornecedor);

public record ResumoDeProduto(int Id, string Nome, string Fornecedor, int Entradas, int Saidas, int Saldo);

public record ResumoGeral(int Produtos, long Unidades, int ParaRepor, int Fornecedores);

[ApiController]
[Route("api/relatorios")]
public class RelatoriosController(EstoqueContext banco) : ControllerBase
{
    // Totais da base inteira, que as listas paginadas não conseguem informar.
    [HttpGet("resumo")]
    public async Task<ResumoGeral> Resumo() => new(
        await banco.Produtos.CountAsync(),
        await banco.Produtos.SumAsync(p => (long)p.Saldo),
        await banco.Produtos.CountAsync(p => p.Saldo < p.EstoqueMinimo),
        await banco.Fornecedores.CountAsync());

    // Os que mais faltam vêm primeiro.
    [HttpGet("estoque-baixo")]
    public async Task<List<EstoqueBaixo>> Baixo([FromQuery] Paginacao paginacao) =>
        await banco.Produtos
            .Where(p => p.Saldo < p.EstoqueMinimo)
            .OrderByDescending(p => p.EstoqueMinimo - p.Saldo).ThenBy(p => p.Id)
            .Select(p => new EstoqueBaixo(p.Id, p.Nome, p.Sku, p.Saldo, p.EstoqueMinimo, p.Fornecedor!.Nome))
            .Paginar(paginacao)
            .ToListAsync();

    [HttpGet("movimentacoes")]
    public async Task<List<ResumoDeProduto>> Movimentacoes([FromQuery] Paginacao paginacao) =>
        await banco.Produtos
            .OrderBy(p => p.Nome).ThenBy(p => p.Id)
            .Paginar(paginacao)
            .Select(p => new ResumoDeProduto(
                p.Id,
                p.Nome,
                p.Fornecedor!.Nome,
                p.Movimentacoes.Where(m => m.Tipo == TipoMovimentacao.Entrada).Sum(m => m.Quantidade),
                p.Movimentacoes.Where(m => m.Tipo == TipoMovimentacao.Saida).Sum(m => m.Quantidade),
                p.Saldo))
            .ToListAsync();
}
