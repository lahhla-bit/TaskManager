# Task Manager

Gerenciador de tarefas full-stack com Kanban board, drag-and-drop e autenticação JWT.

## Tecnologias

| Camada      | Stack                                                                     |
|-------------|---------------------------------------------------------------------------|
| Frontend    | TypeScript · React 18 · Vite 8 · React Router DOM 7 · @hello-pangea/dnd · react-hot-toast · Axios |
| Backend     | C# · .NET 10 (LTS) · Clean Architecture · EF Core 10 · BCrypt.Net  |
| Banco       | PostgreSQL 16                                                             |
| Cache       | Redis 7 (cache distribuído de dados de usuário)                          |
| Auth        | JWT Bearer (HMAC-SHA256 · access token 15 min · refresh token 7 dias)    |
| Rate Limit  | AspNetCoreRateLimit (por IP)                                              |
| Logs        | Serilog (console + arquivo de erros com rotação diária)                      |
| Testes      | xUnit · Moq (unitários) · WebApplicationFactory + Testcontainers (integração) · Vitest + Testing Library (frontend) |
| Infra       | Docker · Docker Compose · Nginx · GitHub Actions (CI)                    |

---

## Estrutura do projeto

```
taskmanager/
├── docker-compose.yml
├── docker-compose.prod.yml
├── docs/
│   └── v1/
│       ├── 01_Visao_Geral.md        # Arquitetura (C4), modelo de dados, fluxos, riscos
│       ├── 02_Requisitos.md         # Requisitos, contratos da API, regras de negócio
│       └── 03_ADRs/                 # Decisões de arquitetura
├── backend/
│   ├── Dockerfile
│   ├── TaskManager.sln
│   ├── TaskManager.Domain/          # Entidades (TaskItem, User, RefreshToken), Enums, Interfaces de repositório
│   ├── TaskManager.Application/     # DTOs, Interfaces de serviço, Services (AuthService, TaskService, UserCacheService)
│   ├── TaskManager.Infrastructure/  # AppDbContext (EF Core), Repositórios, Migrations
│   ├── TaskManager.API/             # Controllers, Middleware, Program.cs, Startup.cs
│   ├── TaskManager.Tests/           # Testes unitários (xUnit + Moq)
│   └── TaskManager.IntegrationTests/# Testes de integração (WebApplicationFactory + Testcontainers)
└── frontend/
    ├── Dockerfile
    ├── nginx.conf
    ├── vite.config.ts
    └── src/
        ├── api/          # axiosConfig, session, tasksApi, authApi
        ├── constants/    # taskStatus
        ├── context/      # AuthContext, TaskContext
        ├── components/
        │   ├── Board/    # Board, Column, TaskCard
        │   ├── Filters/  # StatusFilter
        │   ├── Layout/   # Header
        │   └── Modals/   # TaskModal, ConfirmModal
        ├── pages/        # LoginPage, BoardPage
        ├── test/         # setup e factories
        ├── types/        # auth, task
        ├── utils/        # getErrorMessage
        └── styles/       # index.css
```

---

## Arquitetura — Clean Architecture

```mermaid
graph LR
    API["API<br/>Controllers · Middleware · Swagger"] --> APP["Application<br/>Serviços · DTOs"]
    API -.->|"registro de DI"| INFRA["Infrastructure<br/>EF Core · Repositórios · Migrations"]
    APP --> DOM["Domain<br/>Entidades · Interfaces · Enums"]
    INFRA --> DOM
```

As dependências apontam para o **Domain**, que não conhece nenhuma outra camada. Ele define as interfaces de repositório, e a **Infrastructure** as implementa.
A **API** só referencia a Infrastructure para registrar as implementações e aplicar as migrations em desenvolvimento, no `Startup.cs`.

A visão completa está em [docs/v1/01_Visao_Geral.md](docs/v1/01_Visao_Geral.md), e as decisões, nos [ADRs](docs/v1/03_ADRs).

---

## Pré-requisitos (WSL Ubuntu + VSCode)

- **WSL 2** com Ubuntu (recomendado: Ubuntu 22.04 ou 24.04)
- **VSCode** com a extensão [Remote - WSL](https://marketplace.visualstudio.com/items?itemName=ms-vscode-remote.remote-wsl)
- Abra o projeto direto no WSL: `code .` dentro do terminal WSL

### Para rodar com Docker

- [Docker Desktop](https://docs.docker.com/desktop/windows/install/) com integração WSL2 habilitada
  - Configurações → Resources → WSL Integration → ative sua distro Ubuntu

### Para rodar em modo desenvolvimento (sem Docker)

- [.NET 10 SDK](https://learn.microsoft.com/en-us/dotnet/core/install/linux-ubuntu) instalado no WSL
- [Node.js](https://github.com/nvm-sh/nvm) ≥ 24 instalado no WSL (recomendado via `nvm`)
- PostgreSQL acessível (local no WSL ou via Docker)
- Redis acessível (local no WSL ou via Docker)

---

## Como rodar

### Opção 1 — Docker Compose (recomendado)

```bash
# Na raiz do projeto (dentro do WSL)

# Apenas na primeira vez: gera a chave do JWT (o .env não é versionado)
echo "JWT_KEY=$(openssl rand -base64 48)" > .env

docker compose up --build
```

API, Postgres e Redis ficam acessíveis apenas na própria máquina (`127.0.0.1`). O acesso externo passa pelo Nginx.

O Docker Compose sobe os seguintes serviços na ordem correta:

1. **postgres** — banco de dados PostgreSQL
2. **redis** — cache distribuído
3. **db-migrate** — container init que aplica as migrations EF Core e encerra
4. **api** — API .NET (inicia após a migration concluir com sucesso)
5. **frontend** — aplicação React servida pelo Nginx

| Serviço  | URL                           |
|----------|-------------------------------|
| Frontend | http://localhost              |
| API      | http://localhost:8080         |
| Swagger  | http://localhost:8080/swagger |
| Postgres | localhost:5432                |
| Redis    | localhost:6379                |

---

### Opção 2 — Modo desenvolvimento (sem Docker)

#### Backend

```bash
cd backend

# Restaurar pacotes
dotnet restore

# Instalar a ferramenta do EF Core (apenas na primeira vez)
dotnet tool install --global dotnet-ef --version "10.0.*"

# Aplicar as migrations
dotnet ef database update \
  --project TaskManager.Infrastructure \
  --startup-project TaskManager.API

# Rodar a API
dotnet run --project TaskManager.API
# Disponível em http://localhost:8080
```

#### Frontend

```bash
cd frontend

npm install

# Ajuste a URL da API se necessário
cp .env.example .env

npm run dev
# Disponível em http://localhost:5173
```

O Vite já tem proxy configurado: requisições para `/api` são encaminhadas para `http://localhost:8080` automaticamente.

---

## Rodar os testes

```bash
cd backend

# Testes unitários
dotnet test TaskManager.Tests/TaskManager.Tests.csproj --verbosity normal

# Testes de integração
dotnet test TaskManager.IntegrationTests/TaskManager.IntegrationTests.csproj --verbosity normal

# Todos os testes
dotnet test --logger "console;verbosity=detailed"
```

```bash
cd frontend

npm run lint
npm test
npm run build
```

Os testes de integração do backend usam `WebApplicationFactory` com PostgreSQL e Redis reais, criados e removidos automaticamente pelo Testcontainers. Para rodá-los, basta ter o Docker em execução.

---

## Endpoints da API

### Auth

| Método | Rota                 | Descrição                                         | Auth |
|--------|----------------------|---------------------------------------------------|------|
| POST   | /api/auth/register   | Criar conta (retorna access token + refresh token)| Não  |
| POST   | /api/auth/login      | Login (retorna access token + refresh token)      | Não  |
| POST   | /api/auth/refresh    | Renovar tokens via refresh token (rotacao automatica) | Não  |
| POST   | /api/auth/revoke     | Revogar refresh token (logout)                    | Não  |

### Tasks

| Método | Rota                       | Descrição                          | Auth |
|--------|----------------------------|------------------------------------|------|
| GET    | /api/tasks                 | Listar tarefas (paginado, filtro)  | Sim  |
| GET    | /api/tasks/{id}            | Buscar por ID                      | Sim  |
| POST   | /api/tasks                 | Criar tarefa                       | Sim  |
| PUT    | /api/tasks/{id}            | Atualizar título/descrição/status  | Sim  |
| PATCH  | /api/tasks/{id}/status     | Atualizar apenas status (drag)     | Sim  |
| DELETE | /api/tasks/{id}            | Excluir tarefa                     | Sim  |

**Query params do GET /api/tasks:**

| Param    | Tipo | Default | Descrição                    |
|----------|------|---------|------------------------------|
| page     | int  | 1       | Página                       |
| pageSize | int  | 20      | Itens por página (max: 100)  |
| status   | int? | null    | 0=Novo 1=EmAndamento 2=Done  |

---

## Modelo de dados

### Task

```json
{
  "id": "guid",
  "title": "string (max 200)",
  "description": "string | null (max 1000)",
  "status": "New | InProgress | Done",
  "statusValue": 0,
  "createdAt": "2024-01-01T00:00:00Z",
  "updatedAt": "2024-01-02T00:00:00Z | null",
  "createdByUsername": "string | null",
  "canEdit": true
}
```

### User

```json
{
  "id": "guid",
  "username": "string",
  "passwordHash": "bcrypt hash",
  "createdAt": "2024-01-01T00:00:00Z"
}
```

### AuthResponse (login/register/refresh)

```json
{
  "token": "JWT de acesso (validade 15 minutos)",
  "refreshToken": "token opaco (expira em 15 min de inatividade ou 7 dias absolutos)",
  "username": "string"
}
```

---

## Autenticacao JWT e Refresh Token

O fluxo de autenticacao usa dois tokens:

- **Access token (JWT)** — validade de **15 minutos**. Enviado no header `Authorization: Bearer {token}`.
- **Refresh token** — token opaco, do qual o banco guarda apenas o hash SHA-256. Expira por **inatividade de 15 minutos** ou após **7 dias absolutos**. Use `POST /api/auth/refresh` para obter um novo par de tokens antes do access token vencer.

A rotacao de refresh token e automatica: a cada chamada a `/refresh`, o token anterior e invalidado e um novo par e emitido. Sempre armazene o token mais recente.

Para logout, chame `POST /api/auth/revoke` com o refresh token atual — ele sera imediatamente invalidado no banco.

---

## Logs

Os logs são escritos via **Serilog** em dois destinos:

- **Console** — eventos a partir de `Information`. No Docker: `docker compose logs -f api`
- **Arquivo** — apenas erros, em `logs/taskmanager-YYYYMMDD.txt`, com rotação diária e retenção de 7 dias

No Docker, os arquivos ficam no bind mount `./logs` mapeado para `/app/logs` no container.

---

## Variáveis de ambiente (API)

| Variável                               | Descrição                                   |
|----------------------------------------|---------------------------------------------|
| `ConnectionStrings__DefaultConnection` | String de conexão PostgreSQL                |
| `ConnectionStrings__Redis`             | String de conexão Redis (ex: `redis:6379`)  |
| `Jwt__Key`                             | Chave secreta (≥ 32 chars)                  |
| `Jwt__Issuer`                          | Issuer do token                             |
| `Jwt__Audience`                        | Audience do token                           |
| `AllowedOrigins__0`                    | URL do frontend (CORS)                      |

> A API não inicia sem uma `Jwt__Key` de pelo menos 32 caracteres. No Docker, ela vem de `JWT_KEY`, no arquivo `.env` (veja `.env.example`). Em produção, use `docker-compose.prod.yml` com as variáveis de ambiente definidas no servidor.

---

## CI

O workflow do GitHub Actions (`.github/workflows/ci.yml`) executa em todos os branches e pull requests:

- **Backend:** testes unitários e de integração
- **Frontend:** lint, testes e build com checagem de tipos

Não há deploy automatizado. Para subir o ambiente de produção em um servidor, defina `DB_PASSWORD`, `JWT_KEY`, `JWT_ISSUER`, `JWT_AUDIENCE` e `ALLOWED_ORIGIN` no ambiente e execute:

```bash
docker compose -f docker-compose.yml -f docker-compose.prod.yml up -d --build
```

---

## Funcionalidades

- CRUD completo de tarefas
- Autenticação com JWT + refresh token (login, registro, renovacao e revogacao)
- Senha armazenada com BCrypt
- Board Kanban com 3 colunas (Novo / Em Andamento / Finalizado)
- Drag-and-drop entre colunas
- Modal de confirmação ao excluir tarefa
- Filtro por status
- Paginação na API
- Cards com cor por status
- Notificações toast
- Roteamento com React Router DOM (rota privada)
- Cache distribuído de dados de usuário via Redis
- Rate limiting por IP (AspNetCoreRateLimit)
- Board compartilhado, com edição e exclusão restritas ao criador da tarefa
- Logs estruturados com Serilog
- Testes unitários (xUnit + Moq)
- Testes de integração (WebApplicationFactory + PostgreSQL e Redis reais via Testcontainers)
- Testes de frontend (Vitest + Testing Library)
- Swagger/OpenAPI com autenticação JWT integrada
- Docker Compose com init container para migrations (postgres + redis + migrator + api + frontend)
- `docker-compose.prod.yml` para overrides de produção com secrets
- Nginx como reverse proxy para o frontend
- CI com GitHub Actions
