# Arquitetura do AgendaAuto

## 1. Visão geral

O AgendaAuto é **uma única aplicação ASP.NET Core** que faz duas coisas:

1. expõe a API REST em `/api/...` (documentada no Swagger em `/swagger`);
2. serve a interface web (arquivos estáticos de `wwwroot`) na raiz `/`.

A interface é apenas mais um cliente da API: ela chama os mesmos endpoints que o Swagger, enviando o
token JWT no cabeçalho `Authorization`.

```
Navegador (HTML/CSS/JS + Bootstrap)      Swagger UI
              │  fetch + Bearer token        │
              └──────────────┬───────────────┘
                             ▼
                    ASP.NET Core (.NET 10)
                             │ EF Core
                             ▼
                        MySQL 8.0
```

## 2. Camadas

Cada requisição atravessa as camadas sempre na mesma ordem:

```
Requisição HTTP
   │
   ▼
ErroGlobalMiddleware   ← captura qualquer exceção e devolve ProblemDetails
   │
   ▼
Autenticação JWT       ← lê o token e identifica o usuário (401 se inválido)
   │
   ▼
Controller             ← recebe o DTO, valida (Data Annotations), chama o Service
   │
   ▼
Service                ← regras de negócio e "quem pode o quê" (lança exceções de domínio)
   │
   ▼
Repository             ← consultas e gravações com EF Core
   │
   ▼
AppDbContext → MySQL
```

| Pasta | Responsabilidade | Exemplo |
|---|---|---|
| `Controllers` | Rotas, códigos HTTP, documentação do Swagger. Não tem regra de negócio. | `AgendamentosController` devolve `201 Created` com `Location` |
| `DTOs` | Formato do que entra e sai da API. Separa o contrato público das tabelas. | `AgendamentoCriarDto`, `AgendamentoRespostaDto` |
| `Services` | Regras de negócio e autorização por dono/perfil. | `AgendamentoService.ValidarHorarioDeAtendimento` |
| `Repositories` | Acesso a dados. Cada entidade tem uma interface e uma implementação. | `AgendamentoRepository.ListarAtivosDoDiaComBloqueioAsync` |
| `Models` | Entidades que viram tabelas. | `Agendamento`, `Veiculo` |
| `Data` | `AppDbContext` (mapeamento), migrations e `DbInitializer` (seed do admin). | índice único em `Placa` |
| `Middlewares` | Tratamento global de erros. | exceção não tratada → 500 genérico |
| `Exceptions` | Exceções de domínio, cada uma com o seu status HTTP. | `ConflitoException` → 409 |
| `Validation` | Atributo de validação personalizado. | `[Placa]` |

Todas as dependências são registradas no `Program.cs` com **injeção de dependência por interface**
(`IAgendamentoService` → `AgendamentoService`, `IAgendamentoRepository` → `AgendamentoRepository`...).
Assim cada classe recebe o que precisa no construtor e não cria as suas dependências.

## 3. Entidades

```mermaid
erDiagram
    USUARIO ||--o{ VEICULO : "possui"
    VEICULO ||--o{ AGENDAMENTO : "tem"
    SERVICO ||--o{ AGENDAMENTO : "é usado em"

    USUARIO {
        int Id PK
        string Nome
        string Email UK
        string SenhaHash
        string Perfil "Admin | Cliente"
    }
    VEICULO {
        int Id PK
        string Placa UK
        string Modelo
        int Ano
        int Quilometragem
        int UsuarioId FK
    }
    SERVICO {
        int Id PK
        string Nome
        string Descricao
        decimal Preco
        int DuracaoMinutos
        bool Ativo
    }
    AGENDAMENTO {
        int Id PK
        int VeiculoId FK
        int ServicoId FK
        datetime DataHora
        string Status "Agendado | Concluido | Cancelado"
        string Observacao
        datetime CriadoEm
        datetime HorarioAtivo "coluna gerada, índice único"
    }
```

- As chaves estrangeiras usam `Restrict`: o banco não apaga em cascata. Por isso a API devolve 409
  ao tentar excluir um veículo ou serviço que já tem agendamentos.
- `Perfil` e `Status` são enums gravados como texto, para o banco ficar legível.
- Os 4 serviços iniciais são criados pela migration (`HasData`); o admin é criado ao iniciar a API,
  porque a senha dele vem do user-secrets e não pode ficar na migration.

## 4. Fluxo de autenticação (JWT)

```mermaid
sequenceDiagram
    participant U as Usuário (navegador/Swagger)
    participant A as API
    participant B as MySQL

    U->>A: POST /api/auth/login {email, senha}
    A->>B: busca usuário pelo e-mail
    B-->>A: usuário com SenhaHash
    A->>A: PasswordHasher verifica a senha
    A-->>U: 200 {token, expiraEm, usuario}
    Note over U: guarda o token (sessionStorage na interface)
    U->>A: GET /api/veiculos  Authorization: Bearer {token}
    A->>A: valida assinatura, emissor, público e validade
    A->>A: lê sub (id) e role (perfil) do token
    A->>B: veículos onde UsuarioId = id (Cliente) ou todos (Admin)
    A-->>U: 200 [...]
```

1. **Registro**: `POST /api/auth/registrar` grava o usuário com a senha transformada em hash pelo
   `PasswordHasher` (PBKDF2 com salt). A senha em texto nunca é gravada. O perfil é sempre Cliente.
2. **Login**: se e-mail e senha conferem, a API gera um token assinado com HMAC-SHA256 contendo
   `sub` (id), `name`, `email`, `role` (perfil) e `jti`. Validade: 120 minutos. E-mail inexistente e
   senha errada recebem a mesma mensagem, para não revelar quais e-mails estão cadastrados.
3. **Requisições**: o middleware de autenticação valida o token. Sem token ou com token inválido → 401.
4. **Autorização** em dois níveis:
   - por **perfil**, no controller: `[Authorize(Roles = "Admin")]` nas operações de escrita de serviços;
   - por **dono**, no service: o Cliente só acessa veículos e agendamentos ligados ao seu id → 403.

## 5. Decisões e motivos

| Decisão | Motivo |
|---|---|
| Controllers em vez de Minimal APIs | Organização por recurso, fácil de explicar e de documentar no Swagger. |
| DTOs em todas as entradas e saídas | Não expor `SenhaHash` nem permitir que o cliente envie campos que não deveria (ex.: `Perfil`). |
| Mapeamento manual (`Mapeamentos.cs`) em vez de AutoMapper | Poucas classes; o código fica explícito e sem "mágica". |
| Exceções de domínio + middleware global | Os services só dizem "isso é conflito" ou "não encontrado"; o middleware transforma em ProblemDetails no formato padrão, sem stack trace. |
| **Conflito de horário garantido em duas camadas** | Ver abaixo. |
| Provedor oficial da Oracle (`MySql.EntityFrameworkCore`) | Requisito do desafio; compatível com EF Core 10. |
| Segredos em user-secrets | Connection string, chave JWT e senha do admin ficam fora do Git; o repositório tem só `appsettings.Example.json`. |
| Interface em JavaScript puro, sem `innerHTML` | Todo dado do usuário entra na página como texto (`createTextNode`/`textContent`), o que impede injeção de HTML/script (XSS). |
| Token em `sessionStorage` | Some ao fechar a aba; evita que fique salvo indefinidamente no navegador. |
| Datas sem fuso (horário local da oficina) | A agenda é de uma oficina física; "09:00" significa 9h no relógio da oficina. |

### Por que duas proteções contra horário duplicado?

Verificar no código ("existe agendamento nesse horário?") não basta: se duas pessoas clicarem em
"Salvar" no mesmo instante, as duas verificações podem acontecer antes de qualquer gravação, e as duas
passariam. Por isso:

1. **Transação com bloqueio** — o `AgendamentoService` abre uma transação e lê os agendamentos do dia com
   `SELECT ... FOR UPDATE`. A segunda requisição espera a primeira terminar e então já enxerga o
   agendamento gravado, recebendo 409. Isso cobre a **sobreposição pela duração** (ex.: 9h–11h contra 10h).
2. **Índice único no banco** — a coluna gerada `HorarioAtivo` vale `DataHora` quando o agendamento não
   está cancelado e `NULL` quando está. Um índice único nessa coluna impede dois agendamentos ativos
   começando no mesmo horário, mesmo que alguém grave direto no banco. Cancelados não bloqueiam o horário
   porque o MySQL permite vários `NULL` num índice único.

Erros de banco de duplicidade (1062), deadlock (1213) ou espera de bloqueio (1205) são convertidos em 409.
No teste com 10 requisições simultâneas para o mesmo horário, 1 foi aceita (201) e 9 receberam 409.
