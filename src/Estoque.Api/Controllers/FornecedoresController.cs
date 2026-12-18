using Estoque.Api.Contratos;
using Estoque.Api.Dados;
using Estoque.Api.Dominio;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Estoque.Api.Controllers;

[ApiController]
[Route("api/fornecedores")]
public class FornecedoresController(EstoqueContext banco) : ControllerBase
{
    [HttpGet]
    public async Task<List<FornecedorSaida>> Listar([FromQuery] Paginacao paginacao) =>
        await banco.Fornecedores
            .OrderBy(f => f.Nome).ThenBy(f => f.Id)
            .Paginar(paginacao)
            .Select(f => new FornecedorSaida(f.Id, f.Nome, f.Cnpj))
            .ToListAsync();

    [HttpGet("{id:int}")]
    public async Task<ActionResult<FornecedorSaida>> Buscar(int id)
    {
        var fornecedor = await banco.Fornecedores.FindAsync(id);
        return fornecedor is null ? NotFound() : Saida(fornecedor);
    }

    [HttpPost]
    public async Task<ActionResult<FornecedorSaida>> Criar(FornecedorEntrada entrada)
    {
        var fornecedor = new Fornecedor { Nome = entrada.Nome, Cnpj = entrada.Cnpj };
        banco.Add(fornecedor);
        await banco.SaveChangesAsync();
        return CreatedAtAction(nameof(Buscar), new { id = fornecedor.Id }, Saida(fornecedor));
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Atualizar(int id, FornecedorEntrada entrada)
    {
        var fornecedor = await banco.Fornecedores.FindAsync(id);
        if (fornecedor is null) return NotFound();

        fornecedor.Nome = entrada.Nome;
        fornecedor.Cnpj = entrada.Cnpj;
        await banco.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Excluir(int id)
    {
        var fornecedor = await banco.Fornecedores.FindAsync(id);
        if (fornecedor is null) return NotFound();

        banco.Remove(fornecedor);
        await banco.SaveChangesAsync();
        return NoContent();
    }

    private static FornecedorSaida Saida(Fornecedor f) => new(f.Id, f.Nome, f.Cnpj);
}
