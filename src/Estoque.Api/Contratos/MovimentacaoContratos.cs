using System.ComponentModel.DataAnnotations;
using Estoque.Api.Dominio;

namespace Estoque.Api.Contratos;

// O limite de quantidade mantém o saldo longe do estouro de int.
public record MovimentacaoEntrada(
    [EnumDataType(typeof(TipoMovimentacao))] TipoMovimentacao Tipo,
    [Range(1, 1_000_000)] int Quantidade);

public record MovimentacaoSaida(int Id, int ProdutoId, TipoMovimentacao Tipo, int Quantidade, DateTime CriadaEmUtc);
