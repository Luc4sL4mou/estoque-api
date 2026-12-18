using System.Net;
using System.Net.Http.Json;
using Estoque.Api.Contratos;
using Estoque.Api.Dominio;

namespace Estoque.Tests;

public class MovimentacaoTests(ApiComBanco api) : IClassFixture<ApiComBanco>
{
    private readonly HttpClient _cliente = api.CreateClient();

    [Fact]
    public async Task Entrada_soma_ao_saldo_e_fica_no_historico()
    {
        var produto = await CriarProduto("ENT-1", "33333333000133");

        var resposta = await Movimentar(produto, TipoMovimentacao.Entrada, 10);

        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
        Assert.Equal(10, await Saldo(produto));
        var historico = await _cliente.GetFromJsonAsync<List<MovimentacaoSaida>>($"/api/produtos/{produto}/movimentacoes");
        Assert.Equal(10, Assert.Single(historico!).Quantidade);
    }

    [Fact]
    public async Task Saida_maior_que_o_saldo_e_recusada_sem_alterar_nada()
    {
        var produto = await CriarProduto("REC-1", "44444444000144");
        await Movimentar(produto, TipoMovimentacao.Entrada, 5);

        var resposta = await Movimentar(produto, TipoMovimentacao.Saida, 6);

        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);
        Assert.Equal(5, await Saldo(produto));
        var historico = await _cliente.GetFromJsonAsync<List<MovimentacaoSaida>>($"/api/produtos/{produto}/movimentacoes");
        Assert.Single(historico!);
    }

    [Fact]
    public async Task Saidas_simultaneas_nao_gastam_o_mesmo_saldo()
    {
        var produto = await CriarProduto("SIM-1", "55555555000155");
        await Movimentar(produto, TipoMovimentacao.Entrada, 5);

        var respostas = await Task.WhenAll(
            Enumerable.Range(0, 20).Select(_ => Movimentar(produto, TipoMovimentacao.Saida, 1)));

        Assert.Equal(5, respostas.Count(r => r.StatusCode == HttpStatusCode.Created));
        Assert.Equal(15, respostas.Count(r => r.StatusCode == HttpStatusCode.Conflict));
        Assert.Equal(0, await Saldo(produto));
    }

    [Theory]
    [InlineData(0, 1, HttpStatusCode.BadRequest)]
    [InlineData(1, 0, HttpStatusCode.BadRequest)]
    [InlineData(1, 1, HttpStatusCode.NotFound)]
    public async Task Pedido_invalido_ou_produto_inexistente(int tipo, int quantidade, HttpStatusCode esperado)
    {
        var resposta = await _cliente.PostAsJsonAsync(
            "/api/produtos/999999/movimentacoes", new { Tipo = tipo, Quantidade = quantidade });

        Assert.Equal(esperado, resposta.StatusCode);
    }

    private Task<HttpResponseMessage> Movimentar(int produto, TipoMovimentacao tipo, int quantidade) =>
        _cliente.PostAsJsonAsync($"/api/produtos/{produto}/movimentacoes", new MovimentacaoEntrada(tipo, quantidade));

    private async Task<int> Saldo(int produto) =>
        (await _cliente.GetFromJsonAsync<ProdutoSaida>($"/api/produtos/{produto}"))!.Saldo;

    private async Task<int> CriarProduto(string sku, string cnpj)
    {
        var fornecedor = await Criar<FornecedorSaida>("/api/fornecedores", new FornecedorEntrada("Ferragens", cnpj));
        return (await Criar<ProdutoSaida>("/api/produtos", new ProdutoEntrada("Item", sku, 0, fornecedor.Id))).Id;
    }

    private async Task<T> Criar<T>(string rota, object corpo)
    {
        var resposta = await _cliente.PostAsJsonAsync(rota, corpo);
        resposta.EnsureSuccessStatusCode();
        return (await resposta.Content.ReadFromJsonAsync<T>())!;
    }
}
