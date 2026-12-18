using System.Net;
using System.Net.Http.Json;
using Estoque.Api.Contratos;
using Estoque.Api.Controllers;
using Estoque.Api.Dominio;

namespace Estoque.Tests;

public class RelatorioTests(ApiComBanco api) : IClassFixture<ApiComBanco>
{
    private readonly HttpClient _cliente = api.CreateClient();

    [Fact]
    public async Task Relatorios_mostram_estoque_baixo_totais_e_paginam()
    {
        var fornecedor = await Criar<FornecedorSaida>("/api/fornecedores", new FornecedorEntrada("Aço Sul", "66666666000166"));
        var baixo = await Criar<ProdutoSaida>("/api/produtos", new ProdutoEntrada("A-baixo", "BX-1", 10, fornecedor.Id));
        await Criar<ProdutoSaida>("/api/produtos", new ProdutoEntrada("B-ok", "OK-1", 0, fornecedor.Id));
        var rota = $"/api/produtos/{baixo.Id}/movimentacoes";
        await Criar<MovimentacaoSaida>(rota, new MovimentacaoEntrada(TipoMovimentacao.Entrada, 7));
        await Criar<MovimentacaoSaida>(rota, new MovimentacaoEntrada(TipoMovimentacao.Saida, 3));

        var emFalta = await _cliente.GetFromJsonAsync<List<EstoqueBaixo>>("/api/relatorios/estoque-baixo");
        var resumo = await _cliente.GetFromJsonAsync<List<ResumoDeProduto>>("/api/relatorios/movimentacoes");
        var pagina2 = await _cliente.GetFromJsonAsync<List<ProdutoSaida>>("/api/produtos?pagina=2&tamanho=1");

        var item = Assert.Single(emFalta!);
        Assert.Equal(("A-baixo", 4, "Aço Sul"), (item.Nome, item.Saldo, item.Fornecedor));
        Assert.Equal((7, 3, 4), (resumo![0].Entradas, resumo[0].Saidas, resumo[0].Saldo));
        Assert.Equal((0, 0), (resumo[1].Entradas, resumo[1].Saidas));
        Assert.Equal("B-ok", Assert.Single(pagina2!).Nome);
    }

    [Theory]
    [InlineData("/api/produtos?tamanho=101")]
    [InlineData("/api/fornecedores?pagina=0")]
    public async Task Paginacao_fora_do_limite_retorna_400(string rota)
    {
        Assert.Equal(HttpStatusCode.BadRequest, (await _cliente.GetAsync(rota)).StatusCode);
    }

    private async Task<T> Criar<T>(string rota, object corpo)
    {
        var resposta = await _cliente.PostAsJsonAsync(rota, corpo);
        resposta.EnsureSuccessStatusCode();
        return (await resposta.Content.ReadFromJsonAsync<T>())!;
    }
}
