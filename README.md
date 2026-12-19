# estoque-api

API REST de controle de estoque com interface web própria, em **.NET 10**, ASP.NET Core, EF Core e SQL Server.

![Painel: indicadores, cartões de produto, filtro e busca](docs/img/painel.gif)

[Vídeo de demonstração (MP4, 73 s)](docs/video/demo.mp4)

## Destaques

- **Saldo nunca fica negativo.** A saída é um `UPDATE` condicional dentro de uma transação, seguro contra requisições simultâneas, e o banco ainda tem uma restrição `CHECK`.
- **Erros previsíveis** no formato `ProblemDetails`: 400 (dados inválidos), 404 (não existe) e 409 (conflito).
- **23 testes automatizados**, de integração com um SQL Server de verdade em banco temporário.
- **Interface sem etapa de build:** HTML, CSS e JavaScript puros, com tema claro e escuro e layout para celular.

Leia também: [o que é uma API, por que ela foi necessária, desafios e aprendizados](docs/APRENDIZADOS.md).

## Entradas e saídas

![Entrada de mercadoria e recusa de saída maior que o saldo](docs/img/movimentacao.gif)

## API documentada no Swagger

![Consulta do relatório de estoque baixo e resposta 409 no Swagger](docs/img/api.gif)

| Método | Rota | Faz |
|---|---|---|
| GET | `/api/fornecedores`, `/api/produtos` | lista |
| GET | `.../{id}` | consulta um |
| POST | `/api/fornecedores`, `/api/produtos` | cria (201) |
| PUT | `.../{id}` | atualiza (204) |
| DELETE | `.../{id}` | exclui (204) |
| GET, POST | `/api/produtos/{id}/movimentacoes` | histórico; registra `Entrada` ou `Saida` |
| GET | `/api/relatorios/resumo` | totais do painel |
| GET | `/api/relatorios/estoque-baixo` | produtos abaixo do mínimo, com o fornecedor |
| GET | `/api/relatorios/movimentacoes` | entradas e saídas por produto |

As listagens aceitam `?pagina=1&tamanho=20` (máximo 100). O saldo não é editável pelo cadastro. A API não tem autenticação: rode apenas na sua máquina.

## Como rodar

Requisitos: .NET SDK 10 e Docker Desktop.

1. Copie `.env.example` para `.env` e defina a senha do banco. O `compose.yaml` aceita a licença do SQL Server Developer.
2. Grave a string de conexão fora do repositório, com a mesma senha:
   ```
   dotnet user-secrets set "ConnectionStrings:Estoque" "Server=127.0.0.1,14333;Database=Estoque;User Id=sa;Password=SUA_SENHA;TrustServerCertificate=True" --project src/Estoque.Api
   ```
   Use `127.0.0.1`, e não `localhost`: o banco só escuta nesse endereço.
3. Suba o banco: `docker compose up -d --wait`
4. Crie as tabelas: `dotnet tool restore` e `dotnet ef database update --project src/Estoque.Api`
5. Inicie a API: `dotnet run --project src/Estoque.Api --launch-profile http`
6. Abra http://localhost:5044/ (interface) ou http://localhost:5044/swagger (API). Com o banco vazio, o botão **Carregar dados de exemplo** preenche a tela.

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

Critérios de aceite e metas em [docs/QUALIDADE.md](docs/QUALIDADE.md).
