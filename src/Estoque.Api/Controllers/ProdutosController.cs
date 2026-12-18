using Estoque.Api.Contratos;
using Estoque.Api.Dados;
using Estoque.Api.Dominio;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Estoque.Api.Controllers;

[ApiController]
[Route("api/produtos")]
public class ProdutosController(EstoqueContext banco) : ControllerBase
{
    [HttpGet]
    public async Task<List<ProdutoSaida>> Listar([FromQuery] Paginacao paginacao) =>
        await banco.Produtos
            .OrderBy(p => p.Nome).ThenBy(p => p.Id)
            .Paginar(paginacao)
            .Select(p => new ProdutoSaida(p.Id, p.Nome, p.Sku, p.Saldo, p.EstoqueMinimo, p.FornecedorId))
            .ToListAsync();

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ProdutoSaida>> Buscar(int id)
    {
        var produto = await banco.Produtos.FindAsync(id);
        return produto is null ? NotFound() : Saida(produto);
    }

    [HttpPost]
    public async Task<ActionResult<ProdutoSaida>> Criar(ProdutoEntrada entrada)
    {
        if (!await FornecedorExiste(entrada.FornecedorId)) return ValidationProblem(ModelState);

        var produto = new Produto { Nome = entrada.Nome, Sku = entrada.Sku };
        Preencher(produto, entrada);
        banco.Add(produto);
        await banco.SaveChangesAsync();
        return CreatedAtAction(nameof(Buscar), new { id = produto.Id }, Saida(produto));
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Atualizar(int id, ProdutoEntrada entrada)
    {
        var produto = await banco.Produtos.FindAsync(id);
        if (produto is null) return NotFound();
        if (!await FornecedorExiste(entrada.FornecedorId)) return ValidationProblem(ModelState);

        Preencher(produto, entrada);
        await banco.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Excluir(int id)
    {
        var produto = await banco.Produtos.FindAsync(id);
        if (produto is null) return NotFound();

        banco.Remove(produto);
        await banco.SaveChangesAsync();
        return NoContent();
    }

    private async Task<bool> FornecedorExiste(int id)
    {
        var existe = await banco.Fornecedores.AnyAsync(f => f.Id == id);
        if (!existe) ModelState.AddModelError(nameof(ProdutoEntrada.FornecedorId), "Fornecedor não encontrado.");
        return existe;
    }

    private static void Preencher(Produto produto, ProdutoEntrada entrada)
    {
        produto.Nome = entrada.Nome;
        produto.Sku = entrada.Sku;
        produto.EstoqueMinimo = entrada.EstoqueMinimo;
        produto.FornecedorId = entrada.FornecedorId;
    }

    private static ProdutoSaida Saida(Produto p) =>
        new(p.Id, p.Nome, p.Sku, p.Saldo, p.EstoqueMinimo, p.FornecedorId);
}
