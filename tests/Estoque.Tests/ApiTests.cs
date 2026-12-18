using Microsoft.AspNetCore.Mvc.Testing;

namespace Estoque.Tests;

public class ApiTests(WebApplicationFactory<Program> fabrica) : IClassFixture<WebApplicationFactory<Program>>
{
    [Theory]
    [InlineData("/openapi/v1.json")]
    [InlineData("/swagger/index.html")]
    public async Task Documentacao_responde_em_desenvolvimento(string rota)
    {
        var resposta = await fabrica.CreateClient().GetAsync(rota);

        resposta.EnsureSuccessStatusCode();
    }
}
