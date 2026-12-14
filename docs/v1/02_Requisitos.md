# TaskManager — Requisitos do Sistema

**Versão:** 1.0<br/>
**Data:** 2026-05-19<br/>
**Autor:** Lais Costa<br/>
**Status:** Ativo

---

## Sumário

1. [Requisitos Funcionais](#1-requisitos-funcionais)
2. [Requisitos Não Funcionais](#2-requisitos-não-funcionais)
3. [Requisitos de Segurança](#3-requisitos-de-segurança)
4. [Contratos da API REST](#4-contratos-da-api-rest)
5. [Regras de Negócio](#5-regras-de-negócio)

---

## 1. Requisitos Funcionais

### RF-001 — Cadastro de Usuário

- O sistema deve permitir que um novo usuário crie uma conta informando `username` e `password`
- O `username` deve ser único no sistema . Tentativas de cadastro com username já existente devem ser rejeitadas com HTTP 409
- A senha deve ter no mínimo 6 caracteres e no máximo 100
- O `username` deve ter no máximo 100 caracteres
- Após o cadastro bem-sucedido, o sistema deve retornar um access token e um refresh token automaticamente, sem exigir etapa extra de login

### RF-002 — Autenticação de Usuário

- O sistema deve permitir que um usuário autenticado faça login informando `username` e `password`
- Se o username não existir, a resposta deve ser idêntica à de senha incorreta, para não revelar quais usuários existem
- Se a senha estiver incorreta, o sistema deve retornar HTTP 401
- Após login bem-sucedido, o sistema deve retornar um access token JWT e um refresh token

### RF-003 — Renovação de Token (Refresh)

- O sistema deve permitir a renovação do access token sem necessidade de novo login, mediante apresentação de um refresh token válido
- Ao renovar, o refresh token antigo deve ser revogado e um novo par de tokens deve ser emitido (rotação de token)
- Refresh tokens inválidos, expirados ou já revogados devem ser rejeitados com HTTP 401

### RF-004 — Logout (Revogação de Token)

- O sistema deve permitir que o usuário encerre a sessão revogando o refresh token atual
- Após a revogação, o refresh token não deve ser aceito novamente, mesmo que ainda esteja dentro do prazo de validade absoluta
- O endpoint deve retornar HTTP 204 em caso de sucesso

### RF-005 — Criação de Tarefa

- O sistema deve permitir que usuários autenticados criem novas tarefas informando título e descrição
- O título é obrigatório e deve ter no máximo 200 caracteres
- A descrição é opcional e deve ter no máximo 1000 caracteres
- Toda tarefa criada inicia com status **Novo (0)**
- O sistema deve registrar o ID do usuário que criou a tarefa (`created_by_user_id`)

### RF-006 — Listagem de Tarefas

- O sistema deve retornar todas as tarefas disponíveis de forma paginada
- A listagem deve suportar filtro por status (Novo, Em Andamento, Finalizado)
- A listagem deve exibir o nome de usuário de quem criou cada tarefa (`createdByUsername`)
- Os parâmetros `page` (padrão: 1) e `pageSize` (padrão: 20, máximo: 100) devem ser configuráveis via query string

### RF-007 — Visualização de Tarefa por ID

- O sistema deve retornar os dados completos de uma tarefa específica a partir do seu identificador UUID
- Tarefas inexistentes devem retornar HTTP 404

### RF-008 — Atualização Completa de Tarefa

- O sistema deve permitir a atualização do título, da descrição e do status de uma tarefa existente em uma única operação
- Todos os campos são obrigatórios na atualização completa
- Apenas quem criou a tarefa pode realizar esta operação. Caso contrário, retorna HTTP 403 (ver RN-002)

### RF-009 — Atualização de Status (Drag-and-Drop)

- O sistema deve permitir a atualização isolada do status de uma tarefa sem modificar título ou descrição
- Este endpoint é utilizado pelo frontend no evento de drag-and-drop entre colunas Kanban
- O status deve ser um valor inteiro válido: 0 (Novo), 1 (Em Andamento) ou 2 (Finalizado)
- Apenas quem criou a tarefa pode realizar esta operação. Caso contrário, retorna HTTP 403 (ver RN-002)

### RF-010 — Exclusão de Tarefa

- O sistema deve permitir a exclusão permanente de uma tarefa pelo seu ID
- A exclusão deve ser confirmada pelo usuário via modal de confirmação no frontend antes de a requisição ser enviada
- A operação é irreversível e retorna HTTP 204 em caso de sucesso
- Apenas quem criou a tarefa pode realizar esta operação. Caso contrário, retorna HTTP 403 (ver RN-002)

### RF-011 — Interface Kanban

- O frontend deve exibir as tarefas organizadas em três colunas: **Novo**, **Em Andamento** e **Finalizado**
- O usuário deve poder mover cards entre colunas via drag-and-drop
- O frontend deve atualizar o estado local de forma otimista durante o drag-and-drop, confirmando com o servidor em seguida

### RF-012 — Filtro de Status no Frontend

- O frontend deve oferecer um filtro de status que permita visualizar tarefas de uma coluna específica ou de todas as colunas simultaneamente

### RF-013 — Paginação no Frontend

- O frontend deve suportar paginação dos resultados retornados pela API, navegando entre páginas de tarefas

---

## 2. Requisitos Não Funcionais

### RNF-001 — Desempenho

- O backend deve responder a requisições de leitura (GET) em menos de 200 ms em condições normais de carga
- O Redis deve ser utilizado como camada de cache para dados de usuário frequentemente acessados, reduzindo consultas desnecessárias ao banco de dados
- A listagem de tarefas deve ser paginada para evitar consultas sem limite de resultado

### RNF-002 — Disponibilidade

- O sistema deve ser capaz de recuperar-se automaticamente de falhas pontuais via política `restart: unless-stopped` no Docker Compose
- O banco de dados deve estar disponível antes de qualquer serviço que dependa dele, garantido via healthcheck e dependência de serviço

### RNF-003 — Escalabilidade

- O backend deve ser stateless em relação ao usuário, permitindo escala horizontal sem alteração de código
- O estado de autenticação de longa duração (refresh token) é armazenado no banco de dados, e não em memória da instância, preservando a statelessness da API
- O cache Redis deve estar preparado para ser substituído por um cluster distribuído em cenários de múltiplas instâncias

### RNF-004 — Manutenibilidade

- O backend deve seguir Clean Architecture com separação clara entre as camadas Domain, Application, Infrastructure e API
- Dependências entre camadas devem respeitar a regra de dependência. O domínio não conhece nenhuma outra camada
- As migrations de banco de dados devem ser versionadas junto ao código-fonte e executadas de forma controlada via init container em produção

### RNF-005 — Testabilidade

- O sistema deve possuir testes unitários para todos os serviços da camada Application
- O sistema deve possuir testes de integração que exercitem os endpoints HTTP completos com PostgreSQL e Redis reais
- Os testes devem ser executados automaticamente no pipeline de CI a cada push ou pull request

### RNF-006 — Observabilidade

- O backend deve registrar em arquivo todos os erros não tratados com stack trace completo via Serilog
- O backend deve registrar no console os eventos a partir do nível `Information`
- Os arquivos de log devem ser rotativos por dia e mantidos por 7 dias (`retainedFileCountLimit: 7`)
- Os logs de produção devem ser acessíveis no host via volume Docker (`./logs → /app/logs`)

### RNF-007 — Portabilidade e Reprodutibilidade

- O sistema completo deve ser executável localmente via `docker compose up` sem configuração adicional
- Imagens Docker devem usar builds multistage para minimizar o tamanho final das imagens de produção
- Secrets de produção nunca devem estar hardcoded nas imagens. Devem ser injetados via variáveis de ambiente em tempo de execução

### RNF-008 — Compatibilidade de Navegador

- O frontend deve funcionar nos navegadores modernos: Chrome, Firefox, Edge e Safari (versões atuais e anteriores)

---

## 3. Requisitos de Segurança

### RS-001 — Autenticação obrigatória nos endpoints de tarefas

- Todos os endpoints em `/api/tasks/*` devem exigir token JWT válido no header `Authorization: Bearer {token}`
- Requisições sem token ou com token inválido devem ser rejeitadas com HTTP 401

### RS-002 — JWT de curta duração

- O access token JWT deve ter validade de 15 minutos
- A chave de assinatura deve usar HMAC-SHA256 com mínimo de 32 caracteres
- O parâmetro `ClockSkew` deve ser zero para evitar janelas de tolerância indevidas

### RS-003 — Refresh Token rotativo e revogável

- O refresh token deve ser gerado com 64 bytes criptograficamente aleatórios (via `RandomNumberGenerator`)
- Cada uso do refresh token deve gerar um novo par de tokens e invalidar o anterior (rotação obrigatória)
- Se o mesmo refresh token for usado simultaneamente, apenas uma das requisições deve ser aceita
- O refresh token deve expirar em 15 minutos de inatividade ou 7 dias em absoluto, o que ocorrer primeiro
- O banco de dados deve registrar o status de revogação de cada refresh token
- O banco de dados deve armazenar apenas o hash SHA-256 do refresh token, nunca o valor original

### RS-004 — Hash de senhas

- As senhas dos usuários nunca devem ser armazenadas em texto simples
- O hash deve ser gerado via BCrypt com fator de trabalho adequado (padrão: 11)

### RS-005 — Rate Limiting por IP

- Os endpoints `/api/auth/login` e `/api/auth/register` devem aceitar no máximo 5 requisições por minuto por IP
- Os demais endpoints devem aceitar no máximo 100 requisições por minuto por IP
- Requisições acima do limite devem ser rejeitadas com HTTP 429 Too Many Requests
- A porta da API não deve ser exposta externamente: o IP do cliente vem do header `X-Real-IP`, confiável apenas quando definido pelo Nginx
- O rate limiting deve ser o primeiro middleware no pipeline, antes do roteamento e da autenticação

### RS-006 — CORS restrito

- Em produção, CORS não é aplicado pois o Nginx coloca frontend e API no mesmo origin
- Em desenvolvimento, apenas as origins configuradas explicitamente em `appsettings.Development.json` são permitidas
- A lista de origins permitidas não deve existir em `appsettings.json` (configuração base de produção)

### RS-007 — Secrets em produção

- Senhas de banco de dados, chaves JWT e outros segredos nunca devem estar hardcoded nas imagens Docker
- A API não deve iniciar sem uma chave JWT de pelo menos 32 caracteres
- Em produção, todos os secrets devem ser injetados via variáveis de ambiente definidas no servidor

### RS-008 — Logs sem dados sensíveis

- Logs não devem registrar senhas, tokens ou hashes de senha
- O Serilog deve registrar apenas o `username` em eventos de autenticação, nunca credenciais

---

## 4. Contratos da API REST

### Autenticação `/api/auth`

| Método | Endpoint | Auth | Descrição | Resposta |
|---|---|---|---|---|
| POST | `/api/auth/register` | Não | Cadastrar novo usuário | 201 `{token, refreshToken, username}` / 409 |
| POST | `/api/auth/login` | Não | Autenticar usuário | 200 `{token, refreshToken, username}` / 401 |
| POST | `/api/auth/refresh` | Não | Renovar access token via refresh token | 200 `{token, refreshToken, username}` / 401 |
| POST | `/api/auth/revoke` | Não | Revogar refresh token (logout) | 204 / 400 |

### Tarefas `/api/tasks`

| Método | Endpoint | Auth | Descrição | Resposta |
|---|---|---|---|---|
| GET | `/api/tasks` | JWT | Listar tarefas paginadas com filtro opcional por status | 200 `PagedResult<TaskDto>` / 401 |
| GET | `/api/tasks/{id}` | JWT | Buscar tarefa por ID | 200 `TaskDto` / 401 / 404 |
| POST | `/api/tasks` | JWT | Criar nova tarefa | 201 `TaskDto` / 400 / 401 |
| PUT | `/api/tasks/{id}` | JWT | Atualizar tarefa completa | 200 `TaskDto` / 400 / 401 / 403 / 404 |
| PATCH | `/api/tasks/{id}/status` | JWT | Atualizar apenas o status | 200 `TaskDto` / 400 / 401 / 403 / 404 |
| DELETE | `/api/tasks/{id}` | JWT | Excluir tarefa | 204 / 401 / 403 / 404 |

### Estruturas de Dados

**AuthResponseDto** retornado nos endpoints de autenticação:

```json
{
  "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "refreshToken": "dGhpcyBpcyBhIHNhbXBsZSByZWZyZXNo...",
  "username": "lais.c"
}
```

**TaskDto** representação de uma tarefa:

```json
{
  "id": "3fa85f64-5989-4562-b3fc-2c963f66afa6",
  "title": "Revisar relatório financeiro",
  "description": "Verificar se todos os os dados do relatório financeiro estão corretos.",
  "status": "InProgress",
  "statusValue": 1,
  "createdAt": "2026-05-14T19:00:00Z",
  "updatedAt": "2026-05-14T20:30:00Z",
  "createdByUsername": "lais.c",
  "canEdit": true
}
```

**PagedResult\<TaskDto\>** resposta paginada:

```json
{
  "items": [ ... ],
  "totalCount": 42,
  "page": 1,
  "pageSize": 20,
  "totalPages": 3,
  "hasNextPage": true,
  "hasPreviousPage": false
}
```

**Resposta de erro padrão:**

```json
{
  "error": "Mensagem de erro legível",
  "status": 404,
  "timestamp": "2026-05-14T19:00:00Z"
}
```

---

## 5. Regras de Negócio

### RN-001 Status de Tarefas

O campo `status` é um enumerador inteiro com três valores possíveis:

| Valor | Nome | Descrição |
|---|---|---|
| 0 | New | Estado inicial de toda tarefa criada |
| 1 | InProgress | Tarefa em execução |
| 2 | Done | Tarefa concluída |

Qualquer transição entre os três estados é permitida, em qualquer direção.

### RN-002 Visibilidade e Permissões de Tarefas

Todas as tarefas são visíveis para qualquer usuário autenticado, independentemente de quem as criou.<br/>
O campo `created_by_user_id` registra o autor, e somente ele pode editar, mover ou excluir a tarefa. Para os demais, a API responde HTTP 403.<br/>
Tarefas sem autor (anteriores ao vínculo, ou cujo usuário foi excluído) podem ser alteradas por qualquer usuário autenticado.<br/>
O campo `canEdit` do `TaskDto` informa ao frontend se o usuário atual tem essa permissão.


### RN-003 Ciclo de Vida do Refresh Token

Um refresh token é considerado **inativo** quando qualquer uma das condições abaixo for verdadeira:

1. `is_revoked = true` revogado explicitamente (logout ou rotação)
2. `NOW() > expires_at` ultrapassou o prazo absoluto de 7 dias
3. `NOW() > last_used_at + 15 minutos` não foi utilizado por 15 minutos consecutivos

### RN-004 Rastreabilidade de Criação

Ao criar uma tarefa, o sistema extrai o `userId` do claim `NameIdentifier` do JWT e o armazena em `created_by_user_id`.<br/>
Se o usuário for excluído posteriormente, o campo `created_by_user_id` é definido como `NULL` (comportamento `ON DELETE SET NULL`), e a tarefa permanece no sistema sem vínculo de criação.

### RN-005 Unicidade de Username

O `username` funciona como identificador natural do usuário na camada de negócio.<br/>
A verificação de unicidade ocorre na camada de Application (Service) antes da inserção, e o banco de dados possui um índice UNIQUE como segunda linha de defesa.

---

*Documento atualizado em 2026-05-19. Para sugestões ou correções, abra um Pull Request neste repositório.*
