// Utilitários de interface. Regra de segurança: dados vindos do usuário ou da API
// entram na página só como texto (textContent / createTextNode), nunca com innerHTML.

/**
 * Cria um elemento: el('td', { className: 'x' }, 'texto', outroElemento).
 * Strings viram nós de texto, então qualquer "<script>" aparece como texto puro.
 */
export function el(tag, atributos = {}, ...filhos) {
  const elemento = document.createElement(tag);
  for (const [nome, valor] of Object.entries(atributos)) {
    if (valor === undefined || valor === null || valor === false) continue;
    if (nome.startsWith('on') && typeof valor === 'function') {
      elemento.addEventListener(nome.slice(2).toLowerCase(), valor);
    } else if (nome === 'className' || nome === 'textContent' || nome === 'value' || nome === 'disabled' || nome === 'selected') {
      elemento[nome] = valor;
    } else {
      elemento.setAttribute(nome, valor);
    }
  }
  for (const filho of filhos.flat()) {
    if (filho === null || filho === undefined || filho === false) continue;
    elemento.append(filho instanceof Node ? filho : document.createTextNode(String(filho)));
  }
  return elemento;
}

/** Mensagem rápida no canto da tela (sucesso, erro ou aviso). */
export function toast(mensagem, tipo = 'success') {
  const cores = { success: 'text-bg-success', danger: 'text-bg-danger', warning: 'text-bg-warning', info: 'text-bg-secondary' };
  const caixa = el('div', { className: `toast align-items-center border-0 ${cores[tipo] ?? cores.info}`, role: 'status', 'aria-atomic': 'true' },
    el('div', { className: 'd-flex' },
      el('div', { className: 'toast-body' }, mensagem),
      el('button', { type: 'button', className: 'btn-close btn-close-white me-2 m-auto', 'data-bs-dismiss': 'toast', 'aria-label': 'Fechar' })));
  document.getElementById('toasts').append(caixa);
  caixa.addEventListener('hidden.bs.toast', () => caixa.remove());
  new bootstrap.Toast(caixa, { delay: tipo === 'danger' ? 7000 : 4000 }).show();
}

/** Mostra os erros de validação/regra dentro do formulário (ou limpa, se erro for null). */
export function mostrarErros(formulario, erro) {
  const area = formulario.querySelector('.erros');
  area.replaceChildren();
  if (!erro) return;
  const mensagens = erro.mensagens ?? [erro.message];
  area.append(el('div', { className: 'alert alert-danger py-2', role: 'alert' },
    mensagens.length === 1
      ? mensagens[0]
      : el('ul', { className: 'mb-0 ps-3' }, mensagens.map(m => el('li', {}, m)))));
}

/** Modal de confirmação. Devolve uma Promise que resolve true (confirmou) ou false. */
export function confirmar(texto, rotuloBotao = 'Confirmar') {
  const modalEl = document.getElementById('modal-confirmar');
  const botao = document.getElementById('btn-confirmar');
  document.getElementById('texto-confirmar').textContent = texto;
  botao.textContent = rotuloBotao;
  const modal = bootstrap.Modal.getOrCreateInstance(modalEl);

  return new Promise(resolve => {
    let confirmou = false;
    const aoConfirmar = () => { confirmou = true; modal.hide(); };
    botao.addEventListener('click', aoConfirmar, { once: true });
    modalEl.addEventListener('hidden.bs.modal', () => {
      botao.removeEventListener('click', aoConfirmar);
      resolve(confirmou);
    }, { once: true });
    modal.show();
  });
}

/** Desabilita o botão de envio enquanto a requisição está em andamento. */
export async function comBotaoOcupado(formulario, acao) {
  const botao = formulario.querySelector('[type=submit]');
  botao.disabled = true;
  try {
    return await acao();
  } finally {
    botao.disabled = false;
  }
}

// ----- Formatação -----
// As datas da API vêm como "2026-12-07T09:00:00" (horário local da oficina, sem fuso).
// Lemos as partes direto do texto para não haver conversão de fuso horário.

export function formatarData(iso) {
  const [data] = iso.split('T');
  const [ano, mes, dia] = data.split('-');
  const diaSemana = new Date(Number(ano), Number(mes) - 1, Number(dia))
    .toLocaleDateString('pt-BR', { weekday: 'short' }).replace('.', '');
  return `${diaSemana} ${dia}/${mes}/${ano}`;
}

export const formatarHora = iso => iso.split('T')[1].slice(0, 5);

export const formatarMoeda = valor =>
  valor.toLocaleString('pt-BR', { style: 'currency', currency: 'BRL' });

export const formatarNumero = valor => valor.toLocaleString('pt-BR');

export function formatarDuracao(minutos) {
  const h = Math.floor(minutos / 60);
  const m = minutos % 60;
  if (h === 0) return `${m} min`;
  return m === 0 ? `${h} h` : `${h} h ${m} min`;
}

/** Data de hoje no formato do input type="date" (AAAA-MM-DD), no fuso do navegador. */
export function hojeIso() {
  const d = new Date();
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
}
