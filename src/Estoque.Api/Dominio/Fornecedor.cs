namespace Estoque.Api.Dominio;

public class Fornecedor
{
    public int Id { get; set; }
    public required string Nome { get; set; }
    public required string Cnpj { get; set; }
    public List<Produto> Produtos { get; } = [];
}
