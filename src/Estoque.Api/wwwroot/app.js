'use strict';

const $ = (id) => document.getElementById(id);
let produtos = [];
let fornecedores = [];

// Sempre textContent e nunca innerHTML: nomes vêm de quem cadastrou e não podem virar HTML.
function el(tag, props = {}, ...filhos) {
  const no = Object.assign(document.createElement(tag), props);
  no.append(...filhos);
  return no;
}
const botao = (texto, classe, onclick) =>
  el('button', { type: 'button', className: `botao ${classe}`, textContent: texto, onclick });

async function api(caminho, metodo = 'GET', corpo) {
  const resposta = await fetch(`api/${caminho}`, {
    method: metodo,
    headers: corpo ? { 'Content-Type': 'application/json' } : {},
    body: corpo ? JSON.stringify(corpo) : undefined,
  });
  const texto = await resposta.text();
  const dados = texto && resposta.headers.get('content-type')?.includes('json') ? JSON.parse(texto) : null;
  if (!resposta.ok) {
    const campos = Object.values(dados?.errors ?? {}).flat().join('\n');
    throw new Error(campos || dados?.title || `Erro ${resposta.status}`);
  }
  return dados;
}

let relogio;
function avisar(mensagem) {
  $('aviso').textContent = mensagem;
  clearTimeout(relogio);
  relogio = setTimeout(() => ($('aviso').textContent = ''), 4000);
}

// shortcut: mostra os 100 primeiros itens; com catálogo maior, paginar na tela.
async function carregar() {
  try {
    const [resumo, p, f, movimentos] = await Promise.all([
      api('relatorios/resumo'),
      api('produtos?tamanho=100'),
      api('fornecedores?tamanho=100'),
      api('relatorios/movimentacoes?tamanho=100'),
    ]);
    produtos = p;
    fornecedores = f;
    $('n-produtos').textContent = resumo.produtos.toLocaleString('pt-BR');
    $('n-unidades').textContent = resumo.unidades.toLocaleString('pt-BR');
    $('n-baixo').textContent = resumo.paraRepor.toLocaleString('pt-BR');
    $('n-fornecedores').textContent = resumo.fornecedores.toLocaleString('pt-BR');
    desenharProdutos();
    desenharGrafico(movimentos);
    desenharFornecedores();
  } catch (erro) {
    avisar(`Não foi possível carregar: ${erro.message}`);
  }
}

function estado(p) {
  if (p.saldo === 0) return ['critico', '✕ Sem estoque'];
  if (p.saldo < p.estoqueMinimo) return ['atencao', '▲ Abaixo do mínimo'];
  return ['ok', '✓ Em dia'];
}

function desenharProdutos() {
  const busca = $('busca').value.trim().toLowerCase();
  const visiveis = produtos.filter((p) =>
    (!$('so-baixo').checked || p.saldo < p.estoqueMinimo) &&
    `${p.nome} ${p.sku}`.toLowerCase().includes(busca));

  $('produtos').replaceChildren(...visiveis.map((p) => {
    const [classe, rotulo] = estado(p);
    const fornecedor = fornecedores.find((f) => f.id === p.fornecedorId)?.nome ?? '';
    const barra = el('i');
    // A barra enche quando o saldo chega ao dobro do mínimo.
    barra.style.width = `${Math.min(100, (p.saldo / Math.max(p.estoqueMinimo * 2, 1)) * 100)}%`;
    const saida = botao('Saída', 'fantasma', () => movimentar(p, 'Saida'));
    saida.disabled = p.saldo === 0;

    return el('li', { className: 'cartao' },
      el('div', {}, el('h3', { textContent: p.nome }), el('small', { textContent: `${p.sku} · ${fornecedor}` })),
      el('div', { className: 'saldo', textContent: p.saldo.toLocaleString('pt-BR') },
        el('span', { textContent: `mín. ${p.estoqueMinimo}` })),
      el('div', { className: `medidor ${classe}`, ariaHidden: 'true' }, barra),
      el('div', { className: `estado ${classe}`, textContent: rotulo }),
      el('div', { className: 'acoes' },
        botao('Entrada', '', () => movimentar(p, 'Entrada')),
        saida,
        botao('Histórico', 'fantasma', () => historico(p)),
        botao('Editar', 'fantasma', () => editarProduto(p)),
        botao('Excluir', 'fantasma', () => excluir(`produtos/${p.id}`, p.nome))));
  }));
  $('vazio').hidden = produtos.length > 0;
  $('sem-resultado').hidden = produtos.length === 0 || visiveis.length > 0;
}

function desenharGrafico(movimentos) {
  const maiores = movimentos
    .filter((m) => m.entradas + m.saidas > 0)
    .sort((a, b) => b.entradas + b.saidas - (a.entradas + a.saidas))
    .slice(0, 8);
  if (!maiores.length) {
    $('grafico').replaceChildren(el('p', { textContent: 'Registre uma entrada ou saída para ver o gráfico.' }));
    return;
  }
  const teto = Math.max(...maiores.flatMap((m) => [m.entradas, m.saidas]));
  const barra = (classe, rotulo, valor) => {
    const traco = el('i');
    traco.style.width = `${(valor / teto) * 85}%`;
    return el('div', { className: `barra ${classe}`, title: `${rotulo}: ${valor}` },
      traco, el('span', { textContent: valor.toLocaleString('pt-BR'), ariaLabel: `${rotulo}: ${valor}` }));
  };
  $('grafico').replaceChildren(...maiores.map((m) =>
    el('div', { className: 'grupo' },
      el('span', { textContent: m.nome }),
      el('div', {}, barra('entrada', 'Entradas', m.entradas), barra('saida', 'Saídas', m.saidas)))));
}

function desenharFornecedores() {
  $('fornecedores').replaceChildren(...(fornecedores.length
    ? fornecedores.map((f) => el('li', {},
        el('span', { textContent: `${f.nome} · CNPJ ${f.cnpj}` }),
        botao('Excluir', 'fantasma', () => excluir(`fornecedores/${f.id}`, f.nome))))
    : [el('li', { textContent: 'Nenhum fornecedor cadastrado.' })]));
}

// Uma única janela para todos os formulários.
function abrir(titulo, campos, enviar) {
  $('janela-titulo').textContent = titulo;
  $('erro').textContent = '';
  $('campos').replaceChildren(...campos.map((c) => {
    const entrada = c.opcoes
      ? el('select', {}, ...c.opcoes.map(([valor, texto]) => el('option', { value: valor, textContent: texto })))
      : el('input', { type: c.tipo ?? 'text' });
    Object.assign(entrada, { name: c.nome, required: true }, c.extra);
    if (c.valor !== undefined) entrada.value = c.valor;
    return el('label', { textContent: c.rotulo }, entrada);
  }));
  $('enviar').hidden = !enviar;
  $('formulario').onsubmit = async (evento) => {
    evento.preventDefault();
    if (!enviar) return;
    $('enviar').disabled = true; // evita registrar duas vezes com clique duplo
    try {
      await enviar(Object.fromEntries(new FormData(evento.target)));
      $('janela').close();
      avisar('Salvo.');
      await carregar();
    } catch (erro) {
      $('erro').textContent = erro.message;
    } finally {
      $('enviar').disabled = false;
    }
  };
  $('janela').showModal();
}

const camposProduto = (p = {}) => [
  { nome: 'nome', rotulo: 'Nome', valor: p.nome, extra: { maxLength: 100 } },
  { nome: 'sku', rotulo: 'SKU (código)', valor: p.sku, extra: { maxLength: 30 } },
  { nome: 'estoqueMinimo', rotulo: 'Estoque mínimo', tipo: 'number', valor: p.estoqueMinimo ?? 0, extra: { min: 0 } },
  { nome: 'fornecedorId', rotulo: 'Fornecedor', valor: p.fornecedorId, opcoes: fornecedores.map((f) => [f.id, f.nome]) },
];
const comoProduto = (d) => ({ ...d, estoqueMinimo: Number(d.estoqueMinimo), fornecedorId: Number(d.fornecedorId) });

function novoProduto() {
  if (!fornecedores.length) return avisar('Cadastre um fornecedor antes do produto.');
  abrir('Novo produto', camposProduto(), (d) => api('produtos', 'POST', comoProduto(d)));
}
const editarProduto = (p) =>
  abrir(`Editar ${p.nome}`, camposProduto(p), (d) => api(`produtos/${p.id}`, 'PUT', comoProduto(d)));

const novoFornecedor = () => abrir('Novo fornecedor', [
  { nome: 'nome', rotulo: 'Nome', extra: { maxLength: 100 } },
  { nome: 'cnpj', rotulo: 'CNPJ (14 caracteres, sem pontuação)', extra: { maxLength: 14 } },
], (d) => api('fornecedores', 'POST', { ...d, cnpj: d.cnpj.toUpperCase() }));

const movimentar = (p, tipo) => abrir(
  `${tipo === 'Entrada' ? 'Entrada' : 'Saída'} de ${p.nome}`,
  [{ nome: 'quantidade', rotulo: `Quantidade (saldo atual: ${p.saldo})`, tipo: 'number', valor: 1, extra: { min: 1 } }],
  (d) => api(`produtos/${p.id}/movimentacoes`, 'POST', { tipo, quantidade: Number(d.quantidade) }));

async function historico(p) {
  try {
    const lista = await api(`produtos/${p.id}/movimentacoes?tamanho=20`);
    abrir(`Histórico de ${p.nome}`, []);
    $('campos').replaceChildren(lista.length
      ? el('table', {}, el('tbody', {}, ...lista.map((m) => el('tr', {},
          el('td', { textContent: new Date(m.criadaEmUtc.replace(/Z?$/, 'Z')).toLocaleString('pt-BR') }),
          el('td', {
            textContent: `${m.tipo === 'Entrada' ? '+' : '−'}${m.quantidade}`,
            ariaLabel: `${m.tipo} de ${m.quantidade}`,
          })))))
      : el('p', { textContent: 'Sem movimentações.' }));
  } catch (erro) {
    avisar(erro.message);
  }
}

async function excluir(caminho, nome) {
  if (!confirm(`Excluir "${nome}"? Isso não pode ser desfeito.`)) return;
  try {
    await api(caminho, 'DELETE');
    await carregar();
    avisar('Excluído.');
  } catch (erro) {
    avisar(erro.message);
  }
}

async function carregarExemplo() {
  $('exemplo').disabled = true;
  try {
    const criar = (caminho, corpo) => api(caminho, 'POST', corpo);
    const aco = await criar('fornecedores', { nome: 'Aço Sul Ferragens', cnpj: '12345678000195' });
    const luz = await criar('fornecedores', { nome: 'Luz Norte Elétrica', cnpj: '98765432000110' });
    const itens = [
      ['Parafuso sextavado 8mm', 'PAR-008', 100, aco, 480, 130],
      ['Porca autotravante', 'POR-010', 200, aco, 260, 180],
      ['Arruela lisa', 'ARR-006', 150, aco, 90, 90],
      ['Lâmpada LED 9W', 'LED-009', 40, luz, 120, 64],
      ['Cabo flexível 2,5mm', 'CAB-025', 30, luz, 45, 22],
      ['Tomada dupla', 'TOM-002', 25, luz, 60, 12],
    ];
    for (const [nome, sku, estoqueMinimo, fornecedor, entrada, saida] of itens) {
      const p = await criar('produtos', { nome, sku, estoqueMinimo, fornecedorId: fornecedor.id });
      await criar(`produtos/${p.id}/movimentacoes`, { tipo: 'Entrada', quantidade: entrada });
      await criar(`produtos/${p.id}/movimentacoes`, { tipo: 'Saida', quantidade: saida });
    }
    avisar('Dados de exemplo carregados.');
  } catch (erro) {
    avisar(erro.message);
  } finally {
    $('exemplo').disabled = false;
    await carregar();
  }
}

function aplicarTema(tema) {
  document.documentElement.dataset.tema = tema;
  $('tema').textContent = tema === 'escuro' ? 'Tema claro' : 'Tema escuro';
}
aplicarTema(localStorage.getItem('tema') ??
  (matchMedia('(prefers-color-scheme: dark)').matches ? 'escuro' : 'claro'));

$('tema').onclick = () => {
  const tema = document.documentElement.dataset.tema === 'escuro' ? 'claro' : 'escuro';
  localStorage.setItem('tema', tema);
  aplicarTema(tema);
};
$('novo-produto').onclick = novoProduto;
$('novo-fornecedor').onclick = novoFornecedor;
$('exemplo').onclick = carregarExemplo;
$('fechar').onclick = () => $('janela').close();
$('busca').oninput = desenharProdutos;
$('so-baixo').onchange = desenharProdutos;
carregar();
