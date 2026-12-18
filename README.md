# estoque-api

API REST de controle de estoque: produtos, fornecedores, entradas, saídas e alerta de estoque mínimo.

**Em construção.** Por enquanto existe a base do projeto.

## Requisitos

- .NET SDK 10
- Docker Desktop

## Como rodar

1. Copie `.env.example` para `.env` e defina a senha do banco. O `compose.yaml` aceita a licença do SQL Server Developer.
2. Grave a string de conexão fora do repositório, com a mesma senha:
   ```
   dotnet user-secrets set "ConnectionStrings:Estoque" "Server=127.0.0.1,14333;Database=Estoque;User Id=sa;Password=SUA_SENHA;TrustServerCertificate=True" --project src/Estoque.Api
   ```
   Use `127.0.0.1`, e não `localhost`: o banco só escuta nesse endereço.
3. Suba o banco: `docker compose up -d --wait`
4. Crie as tabelas: `dotnet tool restore` e `dotnet ef database update --project src/Estoque.Api`
5. Inicie a API: `dotnet run --project src/Estoque.Api --launch-profile http`
6. Abra http://localhost:5044/swagger

## Modelo de dados

```mermaid
erDiagram
    FORNECEDOR ||--o{ PRODUTO : fornece
    PRODUTO ||--o{ MOVIMENTACAO : registra
    FORNECEDOR {
        int Id PK
        string Nome
        string Cnpj UK
    }
    PRODUTO {
        int Id PK
        string Nome
        string Sku UK
        int Saldo
        int EstoqueMinimo
        int FornecedorId FK
    }
    MOVIMENTACAO {
        int Id PK
        int ProdutoId FK
        int Tipo
        int Quantidade
        datetime CriadaEmUtc
    }
```

## Testes

Com o banco no ar:

```
dotnet test
```

## Qualidade

Critérios de aceite e metas em [docs/QUALIDADE.md](docs/QUALIDADE.md).
