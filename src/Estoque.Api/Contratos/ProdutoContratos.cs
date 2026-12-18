using System.ComponentModel.DataAnnotations;

namespace Estoque.Api.Contratos;

// Sem Saldo de propósito: ele só muda por movimentação, nunca por edição do cadastro.
public record ProdutoEntrada(
    [Required, StringLength(100)] string Nome,
    [Required, StringLength(30)] string Sku,
    [Range(0, int.MaxValue)] int EstoqueMinimo,
    [Range(1, int.MaxValue)] int FornecedorId);

public record ProdutoSaida(int Id, string Nome, string Sku, int Saldo, int EstoqueMinimo, int FornecedorId);
