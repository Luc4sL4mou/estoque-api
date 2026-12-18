using Estoque.Api.Dados;
using Estoque.Api.Dominio;
using Microsoft.EntityFrameworkCore;

namespace Estoque.Api.Servicos;

public enum FalhaDeMovimentacao
{
    ProdutoNaoEncontrado,
    SaldoInsuficiente
}

public class ServicoDeEstoque(EstoqueContext banco)
{
    public async Task<(Movimentacao? Movimentacao, FalhaDeMovimentacao? Falha)> Movimentar(
        int produtoId, TipoMovimentacao tipo, int quantidade)
    {
        var variacao = tipo == TipoMovimentacao.Entrada ? quantidade : -quantidade;

        await using var transacao = await banco.Database.BeginTransactionAsync();

        // Um único UPDATE com a condição no WHERE: o SQL Server trava a linha, então duas saídas
        // simultâneas não conseguem gastar o mesmo saldo. Ler, conferir e gravar falharia aqui.
        var alterados = await banco.Produtos
            .Where(p => p.Id == produtoId && p.Saldo + variacao >= 0)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.Saldo, p => p.Saldo + variacao));

        if (alterados == 0)
        {
            var existe = await banco.Produtos.AnyAsync(p => p.Id == produtoId);
            return (null, existe ? FalhaDeMovimentacao.SaldoInsuficiente : FalhaDeMovimentacao.ProdutoNaoEncontrado);
        }

        var movimentacao = new Movimentacao
        {
            ProdutoId = produtoId,
            Tipo = tipo,
            Quantidade = quantidade,
            CriadaEmUtc = DateTime.UtcNow
        };
        banco.Add(movimentacao);
        await banco.SaveChangesAsync();
        await transacao.CommitAsync();
        return (movimentacao, null);
    }
}
