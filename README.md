# estoque-api

API REST de controle de estoque: produtos, fornecedores, entradas, saídas e alerta de estoque mínimo.

**Em construção.** Por enquanto existe a base do projeto.

## Requisitos

- .NET SDK 10
- Docker Desktop

## Como rodar

1. Copie `.env.example` para `.env` e defina a senha do banco. O `compose.yaml` aceita a licença do SQL Server Developer.
2. Suba o banco: `docker compose up -d --wait`
3. Inicie a API: `dotnet run --project src/Estoque.Api --launch-profile http`
4. Abra http://localhost:5044/swagger

## Testes

```
dotnet test
```

## Qualidade

Critérios de aceite e metas em [docs/QUALIDADE.md](docs/QUALIDADE.md).
