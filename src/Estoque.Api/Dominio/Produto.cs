namespace Estoque.Api.Dominio;

public class Produto
{
    public int Id { get; set; }
    public required string Nome { get; set; }
    public required string Sku { get; set; }
    public int Saldo { get; set; }
    public int EstoqueMinimo { get; set; }
    public int FornecedorId { get; set; }
    public Fornecedor? Fornecedor { get; set; }
    public List<Movimentacao> Movimentacoes { get; } = [];
}
