using System.Net.Http.Json;
using Estoque.Api.Controllers;

namespace Estoque.Tests;

public class InterfaceTests(ApiComBanco api) : IClassFixture<ApiComBanco>
{
    private readonly HttpClient _cliente = api.CreateClient();

    [Theory]
    [InlineData("/", "Seu estoque")]
    [InlineData("/app.js", "function carregar")]
    [InlineData("/app.css", ":root")]
    public async Task Interface_e_servida(string rota, string trecho)
    {
        Assert.Contains(trecho, await _cliente.GetStringAsync(rota));
    }

    [Fact]
    public async Task Resumo_de_banco_vazio_e_zero()
    {
        var resumo = await _cliente.GetFromJsonAsync<ResumoGeral>("/api/relatorios/resumo");

        Assert.Equal(new ResumoGeral(0, 0, 0, 0), resumo);
    }
}
