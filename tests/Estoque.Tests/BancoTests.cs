using Estoque.Api.Dados;
using Estoque.Api.Dominio;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Estoque.Tests;

// Precisa do SQL Server no ar: docker compose up -d --wait
public sealed class BancoTests : IClassFixture<WebApplicationFactory<Program>>, IAsyncLifetime
{
    private readonly EstoqueContext _banco;

    public BancoTests(WebApplicationFactory<Program> fabrica)
    {
        var configurada = fabrica.Services.GetRequiredService<IConfiguration>().GetConnectionString("Estoque");
        // Banco descartável: os testes nunca tocam no banco de desenvolvimento.
        var conexao = new SqlConnectionStringBuilder(configurada) { InitialCatalog = $"EstoqueTeste_{Guid.NewGuid():N}" };
        _banco = new EstoqueContext(
            new DbContextOptionsBuilder<EstoqueContext>().UseSqlServer(conexao.ConnectionString).Options);
    }

    public Task InitializeAsync() => _banco.Database.MigrateAsync();

    public async Task DisposeAsync()
    {
        await _banco.Database.EnsureDeletedAsync();
        await _banco.DisposeAsync();
    }

    [Fact]
    public async Task Banco_criado_por_migration_recusa_saldo_negativo()
    {
        var produto = new Produto
        {
            Nome = "Parafuso",
            Sku = "PAR-1",
            Saldo = -1,
            Fornecedor = new Fornecedor { Nome = "Ferragens", Cnpj = "00000000000000" }
        };
        _banco.Add(produto);

        var erro = await Assert.ThrowsAsync<DbUpdateException>(() => _banco.SaveChangesAsync());

        Assert.Contains("CK_Produtos_Saldo", erro.InnerException!.Message);
    }
}
