// Aplicação AgendaAuto: login/cadastro e as telas de agendamentos, veículos e serviços.
import { api, sessao } from './api.js';
import {
  el, toast, mostrarErros, confirmar, comBotaoOcupado,
  formatarData, formatarHora, formatarMoeda, formatarNumero, formatarDuracao, hojeIso
} from './ui.js';

const $ = id => document.getElementById(id);
const HORARIOS = [8, 9, 10, 11, 12, 13, 14, 15, 16, 17];
const ROTULO_STATUS = { Agendado: 'Agendado', Concluido: 'Concluído', Cancelado: 'Cancelado' };
const COR_STATUS = { Agendado: 'text-bg-primary', Concluido: 'text-bg-success', Cancelado: 'text-bg-secondary' };

// Dados carregados da API (cache da tela atual).
const estado = { veiculos: [], servicos: [], agendamentos: [] };

// =====================================================================
// Navegação e sessão
// =====================================================================

function mostrarView(nome) {
  for (const secao of document.querySelectorAll('.view')) secao.classList.add('d-none');
  $(`view-${nome}`).classList.remove('d-none');
  for (const link of document.querySelectorAll('#menu-links .nav-link')) {
    link.classList.toggle('active', link.dataset.view === nome);
  }
}

/** Aplica o perfil na interface: menus, colunas e botões exclusivos do Admin. */
function aplicarPerfil() {
  const atual = sessao.obter();
  const logado = atual !== null;
  $('menu-links').classList.toggle('d-none', !logado);
  $('menu-usuario').classList.toggle('d-none', !logado);
  $('menu-usuario').classList.toggle('d-flex', logado);
  if (!logado) return;

  const admin = sessao.ehAdmin;
  $('usuario-nome').textContent = atual.usuario.nome;
  $('usuario-perfil').textContent = admin ? 'Admin' : 'Cliente';
  $('usuario-perfil').className = `badge ${admin ? 'text-bg-warning' : 'text-bg-light'}`;

  for (const item of document.querySelectorAll('.so-admin')) item.classList.toggle('d-none', !admin);
  document.querySelector('[data-view="veiculos"]').textContent = admin ? 'Veículos' : 'Meus veículos';
  $('veiculos-titulo').textContent = admin ? 'Veículos de todos os clientes' : 'Meus veículos';
  $('servicos-sub').textContent = admin
    ? 'Cadastre, altere e desative os serviços da oficina.'
    : 'Serviços disponíveis para agendamento.';
}

async function irPara(nome) {
  if (!sessao.obter()) {
    aplicarPerfil();
    mostrarView('auth');
    return;
  }
  aplicarPerfil();
  mostrarView(nome);
  try {
    if (nome === 'agendamentos') await carregarAgendamentos();
    if (nome === 'veiculos') await carregarVeiculos();
    if (nome === 'servicos') await carregarServicos();
  } catch (erro) {
    if (erro.status !== 401) toast(erro.message, 'danger');
  }
}

function rotaAtual() {
  const nome = location.hash.replace('#', '');
  return ['agendamentos', 'veiculos', 'servicos'].includes(nome) ? nome : 'agendamentos';
}

window.addEventListener('hashchange', () => irPara(rotaAtual()));

/** Apaga os dados da sessão anterior das telas (para o próximo usuário não ver o que ficou). */
function limparTelas() {
  estado.veiculos = [];
  estado.servicos = [];
  estado.agendamentos = [];
  $('filtro-veiculo').replaceChildren(el('option', { value: '' }, 'Todos os veículos'));
  for (const id of ['tabela-agendamentos', 'tabela-veiculos', 'tabela-servicos']) $(id).replaceChildren();
}

window.addEventListener('sessao-expirada', () => {
  limparTelas();
  toast('Sua sessão expirou. Entre novamente.', 'warning');
  irPara(rotaAtual());
});

$('btn-sair').addEventListener('click', () => {
  sessao.limpar();
  limparTelas();
  // Volta sempre para a aba "Entrar" do formulário.
  bootstrap.Tab.getOrCreateInstance(document.querySelector('[data-bs-target="#aba-login"]')).show();
  toast('Você saiu da sua conta.', 'info');
  irPara(rotaAtual());
});

// Fecha o menu recolhido (celular) ao escolher uma opção.
for (const link of document.querySelectorAll('#menu-links .nav-link')) {
  link.addEventListener('click', () => bootstrap.Collapse.getInstance($('menu'))?.hide());
}

// =====================================================================
// Login e cadastro
// =====================================================================

/** Valida o formulário pelos atributos HTML (required, minlength...) antes de chamar a API. */
function formularioValido(formulario) {
  formulario.classList.add('was-validated');
  return formulario.checkValidity();
}

$('form-login').addEventListener('submit', async evento => {
  evento.preventDefault();
  const form = evento.currentTarget;
  mostrarErros(form, null);
  if (!formularioValido(form)) return;

  await comBotaoOcupado(form, async () => {
    try {
      const resposta = await api('POST', '/auth/login', {
        email: $('login-email').value.trim(),
        senha: $('login-senha').value
      });
      sessao.salvar(resposta);
      form.reset();
      form.classList.remove('was-validated');
      toast(`Bem-vindo(a), ${resposta.usuario.nome}!`);
      location.hash = '#agendamentos';
      await irPara('agendamentos');
    } catch (erro) {
      mostrarErros(form, erro);
    }
  });
});

$('form-cadastro').addEventListener('submit', async evento => {
  evento.preventDefault();
  const form = evento.currentTarget;
  mostrarErros(form, null);
  if (!formularioValido(form)) return;

  await comBotaoOcupado(form, async () => {
    try {
      const resposta = await api('POST', '/auth/registrar', {
        nome: $('cad-nome').value.trim(),
        email: $('cad-email').value.trim(),
        senha: $('cad-senha').value
      });
      sessao.salvar(resposta);
      form.reset();
      form.classList.remove('was-validated');
      toast('Conta criada! Agora cadastre o seu veículo.');
      location.hash = '#veiculos';
      await irPara('veiculos');
    } catch (erro) {
      mostrarErros(form, erro);
    }
  });
});

// =====================================================================
// Componentes de tabela
// =====================================================================

function botao(texto, classe, aoClicar, rotulo) {
  return el('button', { type: 'button', className: `btn btn-sm ${classe}`, onClick: aoClicar, 'aria-label': rotulo }, texto);
}

/** Preenche um tbody com as linhas e mostra a mensagem de "vazio" quando não há itens. */
function preencherTabela(idTbody, idVazio, linhas) {
  $(idTbody).replaceChildren(...linhas);
  $(idVazio).classList.toggle('d-none', linhas.length > 0);
}

// =====================================================================
// Agendamentos
// =====================================================================

async function carregarAgendamentos() {
  const veiculoId = $('filtro-veiculo').value;
  const [agendamentos, veiculos] = await Promise.all([
    api('GET', `/agendamentos${veiculoId ? `?veiculoId=${encodeURIComponent(veiculoId)}` : ''}`),
    api('GET', '/veiculos')
  ]);
  estado.agendamentos = agendamentos;
  estado.veiculos = veiculos;
  atualizarFiltroVeiculos(veiculoId);
  renderizarAgendamentos();
}

function atualizarFiltroVeiculos(selecionado) {
  const opcoes = estado.veiculos.map(v =>
    el('option', { value: String(v.id), selected: String(v.id) === selecionado }, `${v.placa} · ${v.modelo}`));
  $('filtro-veiculo').replaceChildren(el('option', { value: '' }, 'Todos os veículos'), ...opcoes);
}

function renderizarAgendamentos() {
  const admin = sessao.ehAdmin;
  const linhas = estado.agendamentos.map(a => {
    const acoes = [];
    if (a.status !== 'Concluido') {
      acoes.push(botao('Editar', 'btn-outline-secondary', () => abrirAgendamento(a), `Editar agendamento ${a.id}`));
    }
    if (a.status === 'Agendado') {
      if (admin) acoes.push(botao('Concluir', 'btn-outline-success', () => mudarStatus(a, 'Concluido'), `Concluir agendamento ${a.id}`));
      acoes.push(botao('Cancelar', 'btn-outline-warning', () => mudarStatus(a, 'Cancelado'), `Cancelar agendamento ${a.id}`));
    }
    if (a.status !== 'Concluido') {
      acoes.push(botao('Excluir', 'btn-outline-danger', () => excluirAgendamento(a), `Excluir agendamento ${a.id}`));
    }

    return el('tr', {},
      el('td', { className: 'text-nowrap' }, formatarData(a.dataHora)),
      el('td', { className: 'text-nowrap' }, `${formatarHora(a.dataHora)}–${formatarHora(a.dataHoraFim)}`),
      el('td', {}, el('span', { className: 'placa' }, a.placa), el('div', { className: 'small text-body-secondary' }, a.modelo)),
      el('td', {}, a.servico),
      el('td', {}, el('span', { className: `badge ${COR_STATUS[a.status]}` }, ROTULO_STATUS[a.status])),
      el('td', { className: 'small text-body-secondary tabela-obs text-truncate', title: a.observacao ?? '' }, a.observacao ?? '—'),
      el('td', { className: 'text-end text-nowrap acoes' }, acoes.length ? acoes : el('span', { className: 'small text-body-secondary' }, 'Finalizado')));
  });
  preencherTabela('tabela-agendamentos', 'vazio-agendamentos', linhas);
}

$('filtro-veiculo').addEventListener('change', () =>
  carregarAgendamentos().catch(erro => toast(erro.message, 'danger')));

$('btn-novo-agendamento').addEventListener('click', () => abrirAgendamento(null));

let agendamentoEmEdicao = null;

async function abrirAgendamento(agendamento) {
  agendamentoEmEdicao = agendamento;
  const form = $('form-agendamento');
  form.reset();
  form.classList.remove('was-validated');
  mostrarErros(form, null);

  try {
    const [veiculos, servicos] = await Promise.all([api('GET', '/veiculos'), api('GET', '/servicos')]);
    estado.veiculos = veiculos;
    estado.servicos = servicos;
  } catch (erro) {
    toast(erro.message, 'danger');
    return;
  }

  if (estado.veiculos.length === 0) {
    toast('Cadastre um veículo antes de agendar.', 'warning');
    location.hash = '#veiculos';
    return;
  }

  $('ag-veiculo').replaceChildren(...estado.veiculos.map(v =>
    el('option', { value: String(v.id) }, `${v.placa} · ${v.modelo}`)));

  // Serviços inativos só aparecem se forem o serviço atual do agendamento em edição.
  const servicos = estado.servicos.filter(s => s.ativo || s.id === agendamento?.servicoId);
  $('ag-servico').replaceChildren(...servicos.map(s =>
    el('option', { value: String(s.id) }, `${s.nome} (${formatarDuracao(s.duracaoMinutos)})`)));

  $('ag-hora').replaceChildren(...HORARIOS.map(h =>
    el('option', { value: String(h) }, `${String(h).padStart(2, '0')}:00`)));

  $('ag-data').min = hojeIso();
  $('ag-status-grupo').classList.toggle('d-none', agendamento === null);
  // Só o Admin pode concluir: para o Cliente a opção fica oculta e desabilitada.
  $('ag-opcao-concluido').hidden = !sessao.ehAdmin;
  $('ag-opcao-concluido').disabled = !sessao.ehAdmin;
  $('titulo-agendamento').textContent = agendamento ? 'Editar agendamento' : 'Novo agendamento';

  if (agendamento) {
    $('ag-veiculo').value = String(agendamento.veiculoId);
    $('ag-servico').value = String(agendamento.servicoId);
    const [data, hora] = agendamento.dataHora.split('T');
    $('ag-data').value = data;
    $('ag-hora').value = String(Number(hora.slice(0, 2)));
    $('ag-status').value = agendamento.status;
    $('ag-observacao').value = agendamento.observacao ?? '';
  } else if ($('filtro-veiculo').value) {
    $('ag-veiculo').value = $('filtro-veiculo').value;
  }

  atualizarInfoServico();
  bootstrap.Modal.getOrCreateInstance($('modal-agendamento')).show();
}

function atualizarInfoServico() {
  const servico = estado.servicos.find(s => String(s.id) === $('ag-servico').value);
  $('ag-servico-info').textContent = servico
    ? `${formatarMoeda(servico.preco)} · duração de ${formatarDuracao(servico.duracaoMinutos)}. O serviço precisa terminar até as 18h.`
    : '';
}
$('ag-servico').addEventListener('change', atualizarInfoServico);

function dadosDoFormularioAgendamento() {
  const hora = String($('ag-hora').value).padStart(2, '0');
  return {
    veiculoId: Number($('ag-veiculo').value),
    servicoId: Number($('ag-servico').value),
    dataHora: `${$('ag-data').value}T${hora}:00:00`,
    observacao: $('ag-observacao').value.trim() || null
  };
}

$('form-agendamento').addEventListener('submit', async evento => {
  evento.preventDefault();
  const form = evento.currentTarget;
  mostrarErros(form, null);
  if (!formularioValido(form)) return;

  await comBotaoOcupado(form, async () => {
    try {
      const dados = dadosDoFormularioAgendamento();
      if (agendamentoEmEdicao) {
        await api('PUT', `/agendamentos/${agendamentoEmEdicao.id}`, { ...dados, status: $('ag-status').value });
        toast('Agendamento atualizado.');
      } else {
        await api('POST', '/agendamentos', dados);
        toast('Agendamento criado com sucesso.');
      }
      bootstrap.Modal.getInstance($('modal-agendamento')).hide();
      await carregarAgendamentos();
    } catch (erro) {
      mostrarErros(form, erro);
    }
  });
});

async function mudarStatus(a, novoStatus) {
  const texto = novoStatus === 'Cancelado'
    ? `Cancelar o agendamento de ${a.placa} em ${formatarData(a.dataHora)} às ${formatarHora(a.dataHora)}?`
    : `Marcar como concluído o serviço "${a.servico}" de ${a.placa}? Depois disso ele não poderá mais ser alterado.`;
  const rotulo = novoStatus === 'Cancelado' ? 'Cancelar agendamento' : 'Concluir';
  if (!await confirmar(texto, rotulo)) return;

  try {
    await api('PUT', `/agendamentos/${a.id}`, {
      veiculoId: a.veiculoId, servicoId: a.servicoId, dataHora: a.dataHora,
      observacao: a.observacao, status: novoStatus
    });
    toast(novoStatus === 'Cancelado' ? 'Agendamento cancelado.' : 'Agendamento concluído.');
    await carregarAgendamentos();
  } catch (erro) {
    toast(erro.message, 'danger');
  }
}

async function excluirAgendamento(a) {
  if (!await confirmar(`Excluir definitivamente o agendamento de ${a.placa} em ${formatarData(a.dataHora)}?`, 'Excluir')) return;
  try {
    await api('DELETE', `/agendamentos/${a.id}`);
    toast('Agendamento excluído.');
    await carregarAgendamentos();
  } catch (erro) {
    toast(erro.message, 'danger');
  }
}

// =====================================================================
// Veículos
// =====================================================================

async function carregarVeiculos() {
  estado.veiculos = await api('GET', '/veiculos');
  const admin = sessao.ehAdmin;
  const linhas = estado.veiculos.map(v => el('tr', {},
    el('td', {}, el('span', { className: 'placa' }, v.placa)),
    el('td', {}, v.modelo),
    el('td', {}, String(v.ano)),
    el('td', {}, `${formatarNumero(v.quilometragem)} km`),
    admin ? el('td', {}, v.nomeProprietario, el('span', { className: 'small text-body-secondary' }, ` (id ${v.usuarioId})`)) : null,
    el('td', { className: 'text-end text-nowrap acoes' },
      botao('Histórico', 'btn-outline-primary', () => verHistorico(v), `Histórico de ${v.placa}`),
      botao('Editar', 'btn-outline-secondary', () => abrirVeiculo(v), `Editar ${v.placa}`),
      botao('Excluir', 'btn-outline-danger', () => excluirVeiculo(v), `Excluir ${v.placa}`))));
  preencherTabela('tabela-veiculos', 'vazio-veiculos', linhas);
}

function verHistorico(veiculo) {
  // Garante que a opção exista no filtro antes de selecioná-la.
  atualizarFiltroVeiculos(String(veiculo.id));
  if (location.hash === '#agendamentos') irPara('agendamentos');
  else location.hash = '#agendamentos';
}

$('btn-novo-veiculo').addEventListener('click', () => abrirVeiculo(null));

let veiculoEmEdicao = null;

function abrirVeiculo(veiculo) {
  veiculoEmEdicao = veiculo;
  const form = $('form-veiculo');
  form.reset();
  form.classList.remove('was-validated');
  mostrarErros(form, null);
  $('titulo-veiculo').textContent = veiculo ? `Editar veículo ${veiculo.placa}` : 'Novo veículo';
  // O dono só é escolhido pelo Admin, e só no cadastro.
  $('ve-dono-grupo').classList.toggle('d-none', !sessao.ehAdmin || veiculo !== null);

  if (veiculo) {
    $('ve-placa').value = veiculo.placa;
    $('ve-modelo').value = veiculo.modelo;
    $('ve-ano').value = veiculo.ano;
    $('ve-km').value = veiculo.quilometragem;
  }
  bootstrap.Modal.getOrCreateInstance($('modal-veiculo')).show();
}

$('form-veiculo').addEventListener('submit', async evento => {
  evento.preventDefault();
  const form = evento.currentTarget;
  mostrarErros(form, null);
  if (!formularioValido(form)) return;

  const dados = {
    placa: $('ve-placa').value.trim(),
    modelo: $('ve-modelo').value.trim(),
    ano: Number($('ve-ano').value),
    quilometragem: Number($('ve-km').value)
  };

  await comBotaoOcupado(form, async () => {
    try {
      if (veiculoEmEdicao) {
        await api('PUT', `/veiculos/${veiculoEmEdicao.id}`, dados);
        toast('Veículo atualizado.');
      } else {
        const dono = $('ve-dono').value;
        await api('POST', '/veiculos', { ...dados, usuarioId: dono ? Number(dono) : null });
        toast('Veículo cadastrado com sucesso.');
      }
      bootstrap.Modal.getInstance($('modal-veiculo')).hide();
      await carregarVeiculos();
    } catch (erro) {
      mostrarErros(form, erro);
    }
  });
});

async function excluirVeiculo(v) {
  if (!await confirmar(`Excluir o veículo ${v.placa} (${v.modelo})?`, 'Excluir')) return;
  try {
    await api('DELETE', `/veiculos/${v.id}`);
    toast('Veículo excluído.');
    await carregarVeiculos();
  } catch (erro) {
    toast(erro.message, 'danger');
  }
}

// =====================================================================
// Serviços
// =====================================================================

async function carregarServicos() {
  estado.servicos = await api('GET', '/servicos');
  const admin = sessao.ehAdmin;
  const linhas = estado.servicos.map(s => el('tr', { className: s.ativo ? '' : 'text-body-secondary' },
    el('td', { className: 'fw-medium' }, s.nome),
    el('td', { className: 'small' }, s.descricao || '—'),
    el('td', { className: 'text-end text-nowrap' }, formatarMoeda(s.preco)),
    el('td', { className: 'text-end text-nowrap' }, formatarDuracao(s.duracaoMinutos)),
    admin ? el('td', {}, el('span', { className: `badge ${s.ativo ? 'text-bg-success' : 'text-bg-secondary'}` }, s.ativo ? 'Ativo' : 'Inativo')) : null,
    admin ? el('td', { className: 'text-end text-nowrap acoes' },
      botao('Editar', 'btn-outline-secondary', () => abrirServico(s), `Editar ${s.nome}`),
      botao('Excluir', 'btn-outline-danger', () => excluirServico(s), `Excluir ${s.nome}`)) : null));
  preencherTabela('tabela-servicos', 'vazio-servicos', linhas);
}

$('btn-novo-servico').addEventListener('click', () => abrirServico(null));

let servicoEmEdicao = null;

function abrirServico(servico) {
  servicoEmEdicao = servico;
  const form = $('form-servico');
  form.reset();
  form.classList.remove('was-validated');
  mostrarErros(form, null);
  $('titulo-servico').textContent = servico ? 'Editar serviço' : 'Novo serviço';
  if (servico) {
    $('se-nome').value = servico.nome;
    $('se-descricao').value = servico.descricao;
    $('se-preco').value = servico.preco;
    $('se-duracao').value = servico.duracaoMinutos;
    $('se-ativo').checked = servico.ativo;
  }
  bootstrap.Modal.getOrCreateInstance($('modal-servico')).show();
}

$('form-servico').addEventListener('submit', async evento => {
  evento.preventDefault();
  const form = evento.currentTarget;
  mostrarErros(form, null);
  if (!formularioValido(form)) return;

  const dados = {
    nome: $('se-nome').value.trim(),
    descricao: $('se-descricao').value.trim(),
    preco: Number($('se-preco').value),
    duracaoMinutos: Number($('se-duracao').value),
    ativo: $('se-ativo').checked
  };

  await comBotaoOcupado(form, async () => {
    try {
      if (servicoEmEdicao) {
        await api('PUT', `/servicos/${servicoEmEdicao.id}`, dados);
        toast('Serviço atualizado.');
      } else {
        await api('POST', '/servicos', dados);
        toast('Serviço cadastrado com sucesso.');
      }
      bootstrap.Modal.getInstance($('modal-servico')).hide();
      await carregarServicos();
    } catch (erro) {
      mostrarErros(form, erro);
    }
  });
});

async function excluirServico(s) {
  if (!await confirmar(`Excluir o serviço "${s.nome}"? Se ele já tiver agendamentos, desative-o em vez de excluir.`, 'Excluir')) return;
  try {
    await api('DELETE', `/servicos/${s.id}`);
    toast('Serviço excluído.');
    await carregarServicos();
  } catch (erro) {
    toast(erro.message, 'danger');
  }
}

// =====================================================================
// Início
// =====================================================================
irPara(rotaAtual());
