# Plano de qualidade: estoque-api

API com uma interface web simples em `wwwroot`. Os testes automáticos são de integração (xUnit e `WebApplicationFactory`); a interface é conferida à mão no navegador (tema claro, escuro e largura de celular).

## Fluxos críticos

```gherkin
# language: pt
Funcionalidade: Controle de estoque

  Cenário: Cadastrar produto
    Quando envio um produto válido
    Então recebo 201 e consigo consultá-lo

  Cenário: Recusar produto inválido
    Quando envio um produto sem nome
    Então recebo 400 com o campo que está errado

  Cenário: Registrar entrada
    Dado um produto com saldo 0
    Quando registro a entrada de 10 unidades
    Então o saldo passa a ser 10

  Cenário: Recusar saída maior que o saldo
    Dado um produto com saldo 5
    Quando registro a saída de 6 unidades
    Então a saída é recusada e o saldo continua 5

  Cenário: Saídas simultâneas
    Dado um produto com saldo 5
    Quando duas saídas de 5 chegam ao mesmo tempo
    Então só uma é aceita e o saldo fica 0

  Cenário: Listar estoque baixo
    Dado um produto com saldo abaixo do mínimo
    Quando consulto o estoque baixo
    Então o produto aparece na lista
```

## Definição de pronto

- Compila sem avisos e `dotnet format --verify-no-changes` passa.
- Os testes do fluxo passam.
- Erros voltam com o código HTTP certo, sem vazar detalhes internos.
- Nenhum segredo no repositório.
- O autor consegue explicar o que foi feito e por quê.

## Metas

| Meta | Valor | Motivo |
|---|---|---|
| Cobertura de linhas das regras de estoque | ≥ 70% | É onde um erro corrompe dados |
| Complexidade por método | ≤ 10 | Precisa ser explicável em entrevista |
| Tamanho | método ≤ 50 linhas, arquivo ≤ 400 | Idem |
| Suíte de testes | < 2 min | Para rodar a cada mudança |

## Pirâmide e organização

- Muitos testes unitários das regras, alguns de integração com SQL Server real, nenhum teste de tela.
- `src/Estoque.Api`: controllers finos, regras em classes próprias, acesso a dados pelo EF Core.
- Validação na entrada da API; erros no formato `ProblemDetails`.
- Configuração fora do código.

## Portões

Antes de cada PR: `dotnet build`, `dotnet format --verify-no-changes`, `dotnet test`. O CI entra no projeto 2.
