// Comunicação com a API: guarda a sessão (token JWT) e padroniza as chamadas fetch.

const CHAVE_SESSAO = 'agendaauto.sessao';

/** Sessão no sessionStorage: some quando o navegador é fechado. */
export const sessao = {
  obter() {
    const texto = sessionStorage.getItem(CHAVE_SESSAO);
    if (!texto) return null;
    const dados = JSON.parse(texto);
    // Token expirado: descarta e força novo login.
    if (new Date(dados.expiraEm) <= new Date()) {
      this.limpar();
      return null;
    }
    return dados;
  },
  salvar(resposta) {
    sessionStorage.setItem(CHAVE_SESSAO, JSON.stringify(resposta));
  },
  limpar() {
    sessionStorage.removeItem(CHAVE_SESSAO);
  },
  get ehAdmin() {
    return this.obter()?.usuario.perfil === 'Admin';
  }
};

/** Erro devolvido pela API, já com as mensagens extraídas do ProblemDetails. */
export class ErroApi extends Error {
  constructor(status, titulo, mensagens) {
    super(mensagens.join(' '));
    this.status = status;
    this.titulo = titulo;
    this.mensagens = mensagens;
  }
}

/**
 * Faz uma requisição à API.
 * - Envia o token no cabeçalho Authorization quando há sessão.
 * - Converte respostas de erro (ProblemDetails) em ErroApi.
 * - Em 401, encerra a sessão e avisa a aplicação.
 */
export async function api(metodo, caminho, corpo) {
  const headers = { Accept: 'application/json' };
  if (corpo !== undefined) headers['Content-Type'] = 'application/json';

  const atual = sessao.obter();
  if (atual) headers.Authorization = `Bearer ${atual.token}`;

  let resposta;
  try {
    resposta = await fetch(`/api${caminho}`, {
      method: metodo,
      headers,
      body: corpo === undefined ? undefined : JSON.stringify(corpo)
    });
  } catch {
    throw new ErroApi(0, 'Sem conexão', ['Não foi possível falar com o servidor. Verifique se a API está rodando.']);
  }

  if (resposta.status === 204) return null;

  const tipo = resposta.headers.get('content-type') ?? '';
  const dados = tipo.includes('json') ? await resposta.json() : null;

  if (!resposta.ok) {
    const mensagens = [];
    if (dados?.errors) {
      for (const lista of Object.values(dados.errors)) mensagens.push(...lista);
    }
    if (dados?.detail) mensagens.push(dados.detail);
    if (mensagens.length === 0) mensagens.push(dados?.title ?? `Erro ${resposta.status}.`);

    if (resposta.status === 401 && atual) {
      sessao.limpar();
      window.dispatchEvent(new CustomEvent('sessao-expirada'));
    }
    throw new ErroApi(resposta.status, dados?.title ?? 'Erro', mensagens);
  }

  return dados;
}
