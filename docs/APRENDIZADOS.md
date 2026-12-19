# API, aprendizados e desafios

## O que é uma API

API (*Application Programming Interface*) é o contrato pelo qual um programa pede algo a outro. Quem pede não precisa saber como o outro funciona por dentro: basta saber o que pedir e o que esperar de volta.

Pense em um restaurante. O cliente não entra na cozinha; ele faz o pedido ao garçom, escolhendo entre o que está no cardápio. A cozinha é o banco de dados, o garçom é a API e o cardápio é a documentação (aqui, o Swagger).

Neste projeto é uma API REST: a conversa acontece por HTTP, com dados em JSON.

| Pedido | Significa | Resposta |
|---|---|---|
| `GET /api/produtos` | quais produtos existem? | 200 e a lista |
| `POST /api/produtos` | cadastre este produto | 201, ou 400 se faltar algo |
| `POST /api/produtos/1/movimentacoes` | dê saída em 5 unidades | 201, ou 409 se não houver saldo |

## Por que ela foi necessária

A tela não acessa o banco de dados. Ela pede à API, e isso resolve quatro problemas:

1. **As regras ficam em um lugar só.** "Não existe saldo negativo" vale para a tela, para o Swagger e para qualquer outro programa. Se a regra estivesse na tela, bastaria chamar o sistema por fora para burlá-la.
2. **A senha do banco não vai para o navegador.** Só a API a conhece.
3. **A tela pode mudar sem mexer nas regras.** A interface web foi criada depois de a API estar pronta e precisou de um único endpoint novo, o de resumo. Um aplicativo de celular usaria a mesma API.
4. **Dá para testar sem tela.** Os testes chamam a API e conferem respostas e efeitos no banco.

## Desafios

| Desafio | O problema | A solução |
|---|---|---|
| Saídas simultâneas | Ler o saldo, conferir e gravar permite que dois pedidos gastem as mesmas unidades | Um único `UPDATE` com a condição no `WHERE`, dentro de uma transação. No teste, 20 saídas sobre saldo 5 aceitam exatamente 5 |
| Conexão com o banco | `localhost` estourava o tempo de conexão | O contêiner escuta só em IPv4; usar `127.0.0.1` |
| Versão de pacote | A versão mais nova do pacote de testes exigia .NET 11 | Fixar a versão 10 |
| Testes sem sujar dados | Testar contra o banco de desenvolvimento apagaria ou misturaria registros | Cada classe de teste cria um banco temporário e o apaga no fim, com uma verificação do nome antes |
| Nomes maliciosos na tela | Um nome de produto com HTML poderia virar código na página | Montar a tela com `textContent`, nunca `innerHTML` |

## Aprendizados

- **O banco é a última barreira.** Restrições `CHECK` e índices únicos protegem os dados mesmo se o código errar.
- **O que entra não é o que está gravado.** Objetos de entrada separados das entidades impedem que alguém altere o saldo editando o cadastro.
- **Códigos HTTP comunicam.** 400 (pedido errado), 404 (não existe) e 409 (conflito) dizem a quem chama o que corrigir.
- **Concorrência se prova com teste.** Um código que parece certo com um usuário pode falhar com dois.
- **Interface faz diferença.** A mesma API ficou muito mais fácil de entender com uma tela.

## O que ainda falta

Autenticação, paginação na própria tela, validação dos dígitos do CNPJ e uma versão pronta para baixar.
