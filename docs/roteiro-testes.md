# Roteiro de testes

Testes executados em 04/12/2026 contra a API rodando em `http://localhost:5171`, com o banco recém-criado
(sem dados além dos 4 serviços do seed e do admin). Todos os casos foram executados; a coluna
**Obtido** traz o status e a mensagem que a API realmente devolveu.

## Como reproduzir no Swagger

1. Rode a API (`dotnet run --project AgendaAuto.Api --launch-profile http`) e abra http://localhost:5171/swagger.
2. Cadastre os usuários de teste em `POST /api/auth/registrar` (casos T01 e a preparação do João).
3. Faça login em `POST /api/auth/login`, copie o valor de `token` da resposta.
4. Clique em **Authorize** (cadeado no topo), cole **apenas o token** (sem a palavra `Bearer`) e confirme.
5. Execute os casos na ordem abaixo. Para trocar de usuário (Maria, João, Admin), faça login com ele e
   repita o passo 4 (em **Authorize**, clique em *Logout* e cole o novo token).

Os ids citados (veículo 1, agendamento 3...) são os gerados nesta ordem num banco vazio.

## Dados usados

| Usuário | E-mail | Senha | Perfil |
|---|---|---|---|
| Maria Souza | maria@email.com | Senha@123 | Cliente |
| Joao Lima | joao@email.com | Senha@123 | Cliente |
| Admin | admin@agendaauto.local | definida em `Admin:Senha` | Admin |

Preparação (não são casos de teste, só criam dados): João registra a conta, cadastra o veículo
`ABC-1234` (id 2) e agenda o serviço 2 em 15/03/2027 11:00 (agendamento 2). Maria agenda o serviço 3
em 16/03/2027 08:00 (agendamento 3).

## Autenticação

| # | Caso | Requisição | Esperado | Obtido |
|---|---|---|---|---|
| T01 | Cadastro público tentando virar Admin | `POST /api/auth/registrar` Maria com `"perfil":"Admin"` | 201, perfil Cliente | ✅ 201 — perfil = Cliente |
| T02 | E-mail repetido | `POST /api/auth/registrar` com maria@email.com | 409 | ✅ 409 — "Já existe um usuário com este e-mail." |
| T03 | Dados inválidos | nome "X", e-mail "email-invalido", senha "123" | 400 com os 3 erros | ✅ 400 — "O nome deve ter entre 3 e 100 caracteres."; "E-mail inválido."; "A senha deve ter entre 8 e 100 caracteres." |
| T04 | Senha errada | `POST /api/auth/login` | 401 | ✅ 401 — "E-mail ou senha inválidos." |
| T05 | Login correto | `POST /api/auth/login` Maria | 200 com token | ✅ 200 — token recebido, perfil Cliente |
| T06 | Sem token | `GET /api/veiculos` sem Authorize | 401 | ✅ 401 — "Envie um token válido no cabeçalho Authorization: Bearer {token}." |
| T06b | Token inválido | `GET /api/veiculos` com `token.invalido.123` | 401 | ✅ 401 — mesma mensagem |

## Veículos

| # | Caso | Requisição | Esperado | Obtido |
|---|---|---|---|---|
| T07 | Cadastrar (Mercosul) | Maria `POST /api/veiculos` placa `BRA2E19` | 201 + Location | ✅ 201 — id 1 |
| T08 | Placa inválida | placa `AB12` | 400 | ✅ 400 — "Placa inválida. Use o formato antigo (ABC1234 ou ABC-1234) ou Mercosul (ABC1D23)." |
| T09 | Placa repetida (minúscula e com hífen) | placa `bra-2e19` | 409 | ✅ 409 — "Já existe um veículo com a placa BRA2E19." |
| T10 | Cliente lista só os seus | Maria `GET /api/veiculos` | 200, 1 item | ✅ 200 — 1 item: BRA2E19 |
| T11 | Veículo de outro cliente | Maria `GET /api/veiculos/2` (do João) | 403 | ✅ 403 — "Você só pode acessar os seus próprios veículos." |
| T12 | Atualizar | Maria `PUT /api/veiculos/1` km 41200 | 200 | ✅ 200 — id 1 atualizado |
| T13 | Inexistente | `GET /api/veiculos/999` | 404 | ✅ 404 — "Veículo 999 não encontrado." |
| T13b | Admin vê todos | Admin `GET /api/veiculos` | 200, 2 itens | ✅ 200 — ABC1234, BRA2E19 |

## Serviços

| # | Caso | Requisição | Esperado | Obtido |
|---|---|---|---|---|
| T14 | Cliente lista ativos | Maria `GET /api/servicos` | 200, 4 serviços | ✅ 200 — 4 itens |
| T15 | Cliente tenta criar | Maria `POST /api/servicos` | 403 | ✅ 403 — "Seu perfil não tem permissão para esta operação." |
| T16 | Admin cria | Admin `POST /api/servicos` "Troca de pastilhas de freio" | 201 | ✅ 201 — id 5 |
| T17 | Admin desativa | Admin `PUT /api/servicos/5` `"ativo": false` | 200 | ✅ 200 — id 5 inativo |
| T17b | Cliente não vê inativo | Maria `GET /api/servicos/5` | 404 | ✅ 404 — "Serviço 5 não encontrado." |
| T18 | Excluir serviço com agendamentos | Admin `DELETE /api/servicos/3` | 409 | ✅ 409 — "O serviço possui agendamentos e não pode ser excluído. Em vez disso, desative-o..." |
| T19 | Excluir serviço sem agendamentos | Admin `DELETE /api/servicos/5` | 204 | ✅ 204 |

> T18 e T19 foram executados no fim, depois dos agendamentos.

## Agendamentos

| # | Caso | Requisição | Esperado | Obtido |
|---|---|---|---|---|
| T20 | Criar | Maria veículo 1, serviço 1 (2 h), 15/03/2027 09:00 | 201 | ✅ 201 — id 1, Agendado |
| T21 | Data no passado | 06/01/2025 09:00 | 400 | ✅ 400 — "Não é possível agendar em data ou horário que já passou." |
| T22 | Domingo | 14/03/2027 09:00 | 400 | ✅ 400 — "A oficina atende de segunda a sábado." |
| T23 | Fora da hora cheia | 16/03/2027 09:30 | 400 | ✅ 400 — "Os agendamentos começam sempre em hora cheia (ex.: 09:00)." |
| T24 | Termina depois das 18h | serviço de 2 h às 17:00 | 400 | ✅ 400 — "O atendimento vai até as 18h. Este serviço dura 120 min e terminaria às 19:00." |
| T25 | Sobreposição pela duração | 15/03/2027 10:00 (T20 ocupa 09:00–11:00) | 409 | ✅ 409 — "Horário indisponível: já existe agendamento das 09:00 às 11:00." |
| T26 | Veículo de outro cliente | Maria agenda com o veículo 2 (do João) | 403 | ✅ 403 — "Você só pode agendar para os seus próprios veículos." |
| T27 | Cliente tenta concluir | Maria `PUT /api/agendamentos/3` `"status":"Concluido"` | 403 | ✅ 403 — "Somente o Admin pode marcar um agendamento como concluído." |
| T28 | Cliente cancela | Maria `PUT /api/agendamentos/1` `"status":"Cancelado"` | 200 | ✅ 200 — Cancelado |
| T29 | Admin conclui | Admin `PUT /api/agendamentos/3` `"status":"Concluido"` | 200 | ✅ 200 — Concluido |
| T30 | Alterar concluído | Maria `PUT /api/agendamentos/3` | 409 | ✅ 409 — "Agendamento concluído não pode ser alterado nem cancelado." |
| T31 | Excluir concluído | Maria `DELETE /api/agendamentos/3` | 409 | ✅ 409 — "Agendamento concluído faz parte do histórico do veículo e não pode ser excluído." |
| T32 | Excluir veículo com agendamentos | Maria `DELETE /api/veiculos/1` | 409 | ✅ 409 — "O veículo possui agendamentos e não pode ser excluído." |
| T33 | Excluir agendamento cancelado | Maria `DELETE /api/agendamentos/1` | 204 | ✅ 204 |
| T34 | Histórico do veículo | Maria `GET /api/agendamentos?veiculoId=1` | 200 | ✅ 200 — 1 item (o concluído) |
| T34b | Admin vê todos | Admin `GET /api/agendamentos` | 200, 2 itens | ✅ 200 — BRA2E19 e ABC1234 |
| T35 | Agendamento de outro cliente | Maria `PUT /api/agendamentos/2` (do João) | 403 | ✅ 403 — "Você só pode acessar os seus próprios agendamentos." |

## Concorrência e erro interno

| # | Caso | Como | Esperado | Obtido |
|---|---|---|---|---|
| T36 | 10 agendamentos simultâneos no mesmo horário | 10 `POST /api/agendamentos` disparados em paralelo por script | 1 × 201 e 9 × 409 | ✅ 1 × 201 e 9 × 409 |
| T37 | Erro inesperado devolve 500 sem detalhes internos | — | 500 com mensagem genérica, sem stack trace | ⚠️ Verificado durante o desenvolvimento (uma data `9999-12-31T23:00` estourava o cálculo de horário e o middleware devolveu 500 genérico). Esse defeito foi corrigido — hoje a mesma entrada devolve 400 — e não há outro caminho conhecido que produza 500, então este caso **não é reproduzível** na versão final. |

## Interface web

Testada manualmente no Chrome (prints em `docs/evidencias/`): login e cadastro; listagem de agendamentos;
criação com mensagem de horário ocupado; edição; cancelamento e exclusão com modal de confirmação;
veículos com histórico; serviços; menus diferentes para Admin e Cliente; tela de celular.

## Evidências

| Arquivo | O que mostra |
|---|---|
| `01-interface-login.jpg` | Tela de login / criar conta |
| `02-interface-agendamentos-cliente.jpg` | Agendamentos da cliente Maria |
| `03-interface-editar-agendamento.jpg` | Modal de edição (PUT) |
| `04-interface-erro-horario-ocupado.jpg` | Revisão de 2 h às 13h esbarrando no agendamento das 14h (409) |
| `05-interface-agendamento-criado.jpg` | Agendamento criado (POST) com mensagem de sucesso |
| `06-interface-confirmacao-exclusao.jpg` | Confirmação antes de excluir (DELETE) |
| `07-interface-veiculos-cliente.jpg` | Meus veículos |
| `08-interface-servicos-cliente.jpg` | Serviços ativos (visão do Cliente, sem botões de edição) |
| `09-interface-celular.jpg` | Layout responsivo em tela de celular |
| `10-swagger-visao-geral.jpg` | Swagger com o botão Authorize |
| `11-swagger-401-sem-token.jpg` | `GET /api/veiculos` sem token → 401 |
| `12-swagger-login-200.jpg` | Login → 200 com token |
| `13-swagger-authorize.jpg` | Token informado no Authorize |
| `14-swagger-get-veiculos-200.jpg` | `GET /api/veiculos` autenticado → 200 |
| `15-swagger-409-conflito.jpg` | `POST /api/agendamentos` em horário ocupado → 409 |
| `16-swagger-403-acesso-negado.jpg` | Veículo de outro cliente → 403 |
| `17-swagger-400-placa-invalida.jpg` | Placa inválida → 400 |
| `18-swagger-documentacao-endpoint.jpg` | Resumo, regras e exemplo de um endpoint |

### Prints que você precisa tirar logado como Admin

Os prints acima são da cliente Maria. A senha do Admin é a sua senha pessoal, então eu não a digitei no
navegador. Faça login como `admin@agendaauto.local` em http://localhost:5171 e salve em `docs/evidencias/`:

1. `19-interface-admin-agendamentos.jpg` — tela de Agendamentos (o Admin vê os agendamentos de todos os clientes e o botão **Concluir**).
2. `20-interface-admin-servicos.jpg` — tela de Serviços com os botões **Novo serviço**, **Editar** e **Excluir**.
3. `21-interface-admin-novo-servico.jpg` — modal de novo serviço preenchido.
4. `22-interface-admin-excluir-servico-409.jpg` — mensagem ao tentar excluir um serviço que tem agendamentos.
5. `23-interface-admin-veiculos.jpg` — veículos de todos os clientes, com a coluna de proprietário.
