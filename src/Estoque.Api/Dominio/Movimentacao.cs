namespace Estoque.Api.Dominio;

[System.Text.Json.Serialization.JsonConverter(typeof(System.Text.Json.Serialization.JsonStringEnumConverter<TipoMovimentacao>))]
public enum TipoMovimentacao
{
    Entrada = 1,
    Saida = 2
}

public class Movimentacao
{
    public int Id { get; set; }
    public int ProdutoId { get; set; }
    public Produto? Produto { get; set; }
    public TipoMovimentacao Tipo { get; set; }
    public int Quantidade { get; set; }
    public DateTime CriadaEmUtc { get; set; }
}
