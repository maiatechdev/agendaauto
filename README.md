# AgendaAuto

API REST e interface web para **agendamento de revisões e serviços automotivos**.
Desafio 03 (Back-end, Sprint 3) do Ford Enter — Andrey Gabriel Maia.

Repositório: https://github.com/maiatechdev/agendaauto

## O problema

Uma oficina recebe pedidos de revisão por telefone e anota numa agenda de papel. Acontecem dois clientes
no mesmo horário, serviços que passam do horário de fechamento e ninguém sabe o histórico do carro.

O AgendaAuto resolve isso: o cliente cadastra os seus veículos e agenda um serviço num horário livre;
o sistema só aceita horários válidos (segunda a sábado, das 8h às 18h, hora cheia, sem sobreposição
considerando a duração do serviço). O administrador da oficina mantém o catálogo de serviços, vê toda
a agenda e marca os atendimentos como concluídos, formando o histórico de cada veículo.

## Tecnologias

| Camada | Tecnologia |
|---|---|
| API | ASP.NET Core Web API (.NET 10) com Controllers |
| Banco | MySQL 8.0 + Entity Framework Core 10 (provedor oficial `MySql.EntityFrameworkCore`) com Migrations |
| Segurança | JWT (Bearer), `PasswordHasher` para senhas, autorização por perfil (Admin / Cliente) |
| Documentação | Swagger (Swashbuckle) com botão **Authorize** |
| Interface | HTML, CSS e JavaScript puro + Bootstrap 5, servidos pela própria API (`wwwroot`) |

## Como executar

### Pré-requisitos

- [.NET SDK 10](https://dotnet.microsoft.com/download)
- MySQL 8.0 rodando em `localhost:3306`
- (opcional) ferramenta do EF: `dotnet tool install --global dotnet-ef --version 10.*`

### 1. Configurar os segredos (fora do repositório)

A connection string, a chave do JWT e a senha do admin **não ficam no repositório**. Elas são guardadas
com o *user-secrets* do .NET, na sua máquina. O arquivo `AgendaAuto.Api/appsettings.Example.json`
mostra quais valores são necessários.

```bash
cd AgendaAuto.Api
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "server=localhost;port=3306;database=agendaauto;user=root;password=SUA_SENHA_DO_MYSQL"
dotnet user-secrets set "Jwt:Key" "UMA_CHAVE_ALEATORIA_COM_PELO_MENOS_32_CARACTERES"
dotnet user-secrets set "Admin:Senha" "SENHA_DO_ADMIN_COM_8_OU_MAIS_CARACTERES"
```

### 2. Rodar

```bash
dotnet run --project AgendaAuto.Api --launch-profile http
```

Na primeira execução a API aplica as migrations (cria o banco `agendaauto` e as tabelas), cadastra
4 serviços de exemplo e cria o usuário administrador.

- Interface web: http://localhost:5171
- Swagger: http://localhost:5171/swagger

> Também é possível criar o banco manualmente com o script `docs/script-banco.sql`
> (gerado por `dotnet ef migrations script --idempotent`).

## Usuários de teste

| Perfil | E-mail | Senha |
|---|---|---|
| Admin | `admin@agendaauto.local` | a que você definiu em `Admin:Senha` |
| Cliente | crie pela tela **Criar conta** ou por `POST /api/auth/registrar` | — |

Nos testes documentados foram usados os clientes `maria@email.com` e `joao@email.com`, ambos com a
senha `Senha@123` (criados pelo cadastro público).

O cadastro público **sempre cria um Cliente**, mesmo que o corpo da requisição tente enviar
`"perfil": "Admin"`. O único Admin é o criado pelo seed.

## Endpoints

Todas as rotas, exceto registrar e login, exigem o cabeçalho `Authorization: Bearer {token}`.

### Autenticação

| Método | Rota | Quem | Descrição |
|---|---|---|---|
| POST | `/api/auth/registrar` | público | Cria uma conta de Cliente (201) |
| POST | `/api/auth/login` | público | Devolve o token JWT (200) |
| GET | `/api/auth/eu` | autenticado | Dados do usuário logado |

### Veículos

| Método | Rota | Quem | Descrição |
|---|---|---|---|
| GET | `/api/veiculos` | autenticado | Admin: todos; Cliente: só os seus |
| GET | `/api/veiculos/{id}` | dono ou Admin | Busca um veículo |
| POST | `/api/veiculos` | autenticado | Cadastra (placa antiga ou Mercosul, única) |
| PUT | `/api/veiculos/{id}` | dono ou Admin | Altera |
| DELETE | `/api/veiculos/{id}` | dono ou Admin | Exclui (409 se tiver agendamentos) |

### Serviços

| Método | Rota | Quem | Descrição |
|---|---|---|---|
| GET | `/api/servicos` | autenticado | Admin: todos; Cliente: só os ativos |
| GET | `/api/servicos/{id}` | autenticado | Busca um serviço |
| POST | `/api/servicos` | Admin | Cria |
| PUT | `/api/servicos/{id}` | Admin | Altera (inclusive ativar/desativar) |
| DELETE | `/api/servicos/{id}` | Admin | Exclui (409 se tiver agendamentos) |

### Agendamentos

| Método | Rota | Quem | Descrição |
|---|---|---|---|
| GET | `/api/agendamentos?veiculoId=` | autenticado | Admin: todos; Cliente: só dos seus veículos. Filtro opcional por veículo (histórico) |
| GET | `/api/agendamentos/{id}` | dono ou Admin | Busca um agendamento |
| POST | `/api/agendamentos` | autenticado | Cria (valida data, horário e conflito) |
| PUT | `/api/agendamentos/{id}` | dono ou Admin | Remarca, troca serviço, cancela; só o Admin conclui |
| DELETE | `/api/agendamentos/{id}` | dono ou Admin | Exclui (409 se concluído) |

### Regras de negócio

- Não agenda no passado; só de segunda a sábado; só em hora cheia; das 8h às 18h.
- O serviço precisa **terminar** até as 18h (ex.: revisão de 2 h começa no máximo às 16h).
- Dois agendamentos ativos não podem se sobrepor, considerando a duração do serviço. Isso é verificado
  no código **e** garantido no banco (transação com `SELECT ... FOR UPDATE` + índice único).
- Cliente só agenda para veículo próprio; agendamento concluído não pode ser editado, cancelado nem excluído;
  só o Admin marca como concluído.
- Serviço ou veículo com agendamentos não pode ser excluído (409) — o serviço pode ser desativado.

### Códigos de resposta

`200` OK · `201` criado (com cabeçalho `Location`) · `204` excluído · `400` dados inválidos ou regra de
horário · `401` sem token ou token inválido · `403` sem permissão · `404` não encontrado · `409` conflito
(duplicado, horário ocupado, registro em uso) · `500` erro inesperado (mensagem genérica, sem stack trace).

Todos os erros seguem o formato **ProblemDetails** (`application/problem+json`).

## Documentação

- [`docs/arquitetura.md`](docs/arquitetura.md) — camadas, diagrama das entidades, fluxo de autenticação e decisões
- [`docs/roteiro-testes.md`](docs/roteiro-testes.md) — roteiro de testes no Swagger com resultado esperado e obtido
- [`docs/script-banco.sql`](docs/script-banco.sql) — script do banco
- [`docs/evidencias/`](docs/evidencias) — prints da interface e do Swagger

## Estrutura

```
AgendaAuto.Api/
├── Controllers/     recebem as requisições HTTP e devolvem os códigos de status
├── DTOs/            formatos de entrada e saída da API (as entidades nunca são expostas)
├── Services/        regras de negócio e autorização
├── Repositories/    acesso ao banco com EF Core
├── Models/          entidades (tabelas)
├── Data/            DbContext, migrations e seed
├── Middlewares/     tratamento global de erros
├── Exceptions/      exceções de domínio (viram 400/403/404/409)
├── Validation/      atributo [Placa]
└── wwwroot/         interface web
docs/                documentação e evidências
```
