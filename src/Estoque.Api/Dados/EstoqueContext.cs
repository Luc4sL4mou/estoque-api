using Estoque.Api.Dominio;
using Microsoft.EntityFrameworkCore;

namespace Estoque.Api.Dados;

public class EstoqueContext(DbContextOptions<EstoqueContext> opcoes) : DbContext(opcoes)
{
    public DbSet<Produto> Produtos => Set<Produto>();
    public DbSet<Fornecedor> Fornecedores => Set<Fornecedor>();
    public DbSet<Movimentacao> Movimentacoes => Set<Movimentacao>();

    protected override void OnModelCreating(ModelBuilder modelo)
    {
        modelo.Entity<Fornecedor>(f =>
        {
            f.Property(x => x.Nome).HasMaxLength(100);
            f.Property(x => x.Cnpj).HasMaxLength(14);
            f.HasIndex(x => x.Cnpj).IsUnique();
        });

        modelo.Entity<Produto>(p =>
        {
            p.Property(x => x.Nome).HasMaxLength(100);
            p.Property(x => x.Sku).HasMaxLength(30);
            p.HasIndex(x => x.Sku).IsUnique();
            // Restrict: apagar um fornecedor não pode apagar produtos em cascata.
            p.HasOne(x => x.Fornecedor).WithMany(x => x.Produtos).OnDelete(DeleteBehavior.Restrict);
            // O banco é a última barreira contra saldo negativo.
            p.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Produtos_Saldo", "[Saldo] >= 0");
                t.HasCheckConstraint("CK_Produtos_EstoqueMinimo", "[EstoqueMinimo] >= 0");
            });
        });

        modelo.Entity<Movimentacao>(m =>
        {
            // Restrict: o histórico não some junto com o produto.
            m.HasOne(x => x.Produto).WithMany(x => x.Movimentacoes).OnDelete(DeleteBehavior.Restrict);
            m.ToTable(t => t.HasCheckConstraint("CK_Movimentacoes_Quantidade", "[Quantidade] > 0"));
        });
    }
}
