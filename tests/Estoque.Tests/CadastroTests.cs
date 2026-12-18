using System.Net;
using System.Net.Http.Json;
using Estoque.Api.Contratos;
using Estoque.Api.Dados;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Estoque.Tests;

// API inteira apontada para um banco descartável. Precisa do SQL Server no ar.
public sealed class ApiComBanco : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly string _nomeDoBanco = $"EstoqueTeste_{Guid.NewGuid():N}";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        var segredos = new ConfigurationBuilder().AddUserSecrets<Program>().AddEnvironmentVariables().Build();
        var conexao = new SqlConnectionStringBuilder(segredos.GetConnectionString("Estoque"))
        {
            InitialCatalog = _nomeDoBanco
        };
        builder.UseSetting("ConnectionStrings:Estoque", conexao.ConnectionString);
    }

    public Task InitializeAsync() => NoBanco(banco => banco.Database.MigrateAsync());

    async Task IAsyncLifetime.DisposeAsync()
    {
        await NoBanco(banco => banco.Database.EnsureDeletedAsync());
        await DisposeAsync();
    }

    private async Task NoBanco(Func<EstoqueContext, Task> acao)
    {
        using var escopo = Services.CreateScope();
        var banco = escopo.ServiceProvider.GetRequiredService<EstoqueContext>();
        // Trava de segurança: nunca migrar nem apagar o banco de desenvolvimento.
        Assert.Equal(_nomeDoBanco, banco.Database.GetDbConnection().Database);
        await acao(banco);
    }
}

public class CadastroTests(ApiComBanco api) : IClassFixture<ApiComBanco>
{
    private readonly HttpClient _cliente = api.CreateClient();

    [Fact]
    public async Task Produto_valido_e_criado_e_pode_ser_consultado()
    {
        var fornecedor = await CriarFornecedor("11111111000111");

        var criado = await _cliente.PostAsJsonAsync("/api/produtos", new ProdutoEntrada("Porca", "POR-1", 5, fornecedor));

        Assert.Equal(HttpStatusCode.Created, criado.StatusCode);
        var produto = await _cliente.GetFromJsonAsync<ProdutoSaida>(criado.Headers.Location);
        Assert.Equal(("Porca", 0), (produto!.Nome, produto.Saldo));
    }

    [Theory]
    [InlineData("", "SKU", 1, "Nome")]
    [InlineData("Nome", "SKU", 999999, "FornecedorId")]
    public async Task Produto_invalido_retorna_400_com_o_campo(string nome, string sku, int fornecedor, string campo)
    {
        var resposta = await _cliente.PostAsJsonAsync("/api/produtos", new ProdutoEntrada(nome, sku, 0, fornecedor));

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.Contains(campo, await resposta.Content.ReadAsStringAsync());
    }

    [Theory]
    [InlineData("/api/produtos/999999")]
    [InlineData("/api/fornecedores/999999")]
    public async Task Registro_inexistente_retorna_404(string rota)
    {
        Assert.Equal(HttpStatusCode.NotFound, (await _cliente.GetAsync(rota)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _cliente.DeleteAsync(rota)).StatusCode);
    }

    [Fact]
    public async Task Sku_repetido_e_fornecedor_em_uso_retornam_409()
    {
        var fornecedor = await CriarFornecedor("22222222000122");
        var produto = new ProdutoEntrada("Arruela", "ARR-1", 0, fornecedor);
        (await _cliente.PostAsJsonAsync("/api/produtos", produto)).EnsureSuccessStatusCode();

        var repetido = await _cliente.PostAsJsonAsync("/api/produtos", produto);
        var exclusao = await _cliente.DeleteAsync($"/api/fornecedores/{fornecedor}");

        Assert.Equal(HttpStatusCode.Conflict, repetido.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, exclusao.StatusCode);
    }

    [Fact]
    public async Task Atualizar_e_excluir_alteram_o_que_e_consultado()
    {
        var fornecedor = await CriarFornecedor("77777777000177");
        var criado = await _cliente.PostAsJsonAsync("/api/produtos", new ProdutoEntrada("Prego", "PRE-1", 1, fornecedor));
        var rotaProduto = criado.Headers.Location!;
        var rotaFornecedor = $"/api/fornecedores/{fornecedor}";

        var produtoAtualizado = await _cliente.PutAsJsonAsync(rotaProduto, new ProdutoEntrada("Prego 2", "PRE-2", 3, fornecedor));
        var fornecedorAtualizado = await _cliente.PutAsJsonAsync(rotaFornecedor, new FornecedorEntrada("Novo nome", "77777777000177"));

        Assert.Equal(HttpStatusCode.NoContent, produtoAtualizado.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, fornecedorAtualizado.StatusCode);
        var produto = await _cliente.GetFromJsonAsync<ProdutoSaida>(rotaProduto);
        Assert.Equal(("Prego 2", "PRE-2", 3), (produto!.Nome, produto.Sku, produto.EstoqueMinimo));
        var lista = await _cliente.GetFromJsonAsync<List<FornecedorSaida>>("/api/fornecedores?tamanho=100");
        Assert.Contains(lista!, f => f.Id == fornecedor && f.Nome == "Novo nome");

        Assert.Equal(HttpStatusCode.NoContent, (await _cliente.DeleteAsync(rotaProduto)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await _cliente.DeleteAsync(rotaFornecedor)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _cliente.GetAsync(rotaProduto)).StatusCode);
    }

    private async Task<int> CriarFornecedor(string cnpj)
    {
        var resposta = await _cliente.PostAsJsonAsync("/api/fornecedores", new FornecedorEntrada("Ferragens", cnpj));
        resposta.EnsureSuccessStatusCode();
        return (await resposta.Content.ReadFromJsonAsync<FornecedorSaida>())!.Id;
    }
}
