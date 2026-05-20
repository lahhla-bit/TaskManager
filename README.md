# Task Manager

Gerenciador de tarefas full-stack com Kanban board, drag-and-drop e autenticação JWT.

## Tecnologias

| Camada      | Stack                                                                     |
|-------------|---------------------------------------------------------------------------|
| Frontend    | React 18 · Vite 5 · React Router DOM 6 · @hello-pangea/dnd · react-hot-toast · Axios |
| Backend     | C# .NET (netcoreapp3.1) · Clean Architecture · EF Core 3.1 · BCrypt.Net  |
| Banco       | PostgreSQL 16                                                             |
| Cache       | Redis 7 (cache distribuído de dados de usuário)                          |
| Auth        | JWT Bearer (HMAC-SHA256 · access token 15 min · refresh token 7 dias)    |
| Rate Limit  | AspNetCoreRateLimit (por IP)                                              |
| Logs        | Serilog (console + arquivo rotacionado diariamente)                      |
| Testes      | xUnit · Moq (unitários) · WebApplicationFactory + EF InMemory (integração) |
| Infra       | Docker · Docker Compose · Nginx · GitHub Actions (CI/CD)                 |

---

## Estrutura do projeto

```
taskmanager/
├── docker-compose.yml
├── docker-compose.prod.yml
├── docs/
│   ├── ARCHITECTURE.md
│   └── v1/
├── backend/
│   ├── Dockerfile
│   ├── TaskManager.sln
│   ├── TaskManager.Domain/          # Entidades (TaskItem, User, RefreshToken), Enums, Interfaces de repositório
│   ├── TaskManager.Application/     # DTOs, Interfaces de serviço, Services (AuthService, TaskService, UserCacheService)
│   ├── TaskManager.Infrastructure/  # AppDbContext (EF Core), Repositórios, Migrations
│   ├── TaskManager.API/             # Controllers, Middleware, Program.cs, Startup.cs
│   ├── TaskManager.Tests/           # Testes unitários (xUnit + Moq)
│   └── TaskManager.IntegrationTests/# Testes de integração (WebApplicationFactory + EF InMemory)
└── frontend/
    ├── Dockerfile
    ├── nginx.conf
    ├── vite.config.js
    └── src/
        ├── api/          # axiosConfig, tasksApi, authApi
        ├── context/      # AuthContext, TaskContext
        ├── components/
        │   ├── Board/    # Board, Column, TaskCard
        │   ├── Filters/  # StatusFilter
        │   ├── Layout/   # Header
        │   └── Modals/   # TaskModal, ConfirmModal
        ├── pages/        # LoginPage, BoardPage
        └── styles/       # index.css
```

---

## Arquitetura — Clean Architecture

```
API (HTTP · Controllers · Middleware · Swagger)
 └── Application (casos de uso · AuthService · TaskService · UserCacheService · DTOs)
      └── Domain (entidades · interfaces de repositório · enums)
           └── Infrastructure (AppDbContext · EF Core · Repositórios · Migrations)
```

Cada camada só referencia a camada imediatamente abaixo — sem dependências cruzadas.
O `Startup.cs` registra todas as dependências via injeção de dependência do ASP.NET Core.

---

## Pré-requisitos (WSL Ubuntu + VSCode)

- **WSL 2** com Ubuntu (recomendado: Ubuntu 22.04 ou 24.04)
- **VSCode** com a extensão [Remote - WSL](https://marketplace.visualstudio.com/items?itemName=ms-vscode-remote.remote-wsl)
- Abra o projeto direto no WSL: `code .` dentro do terminal WSL

### Para rodar com Docker

- [Docker Desktop](https://docs.docker.com/desktop/windows/install/) com integração WSL2 habilitada
  - Configurações → Resources → WSL Integration → ative sua distro Ubuntu

### Para rodar em modo desenvolvimento (sem Docker)

- [.NET 3.1 SDK](https://learn.microsoft.com/en-us/dotnet/core/install/linux-ubuntu) instalado no WSL
- [Node.js](https://github.com/nvm-sh/nvm) ≥ 18 instalado no WSL (recomendado via `nvm`)
- PostgreSQL acessível (local no WSL ou via Docker)
- Redis acessível (local no WSL ou via Docker)

---

## Como rodar

### Opção 1 — Docker Compose (recomendado)

```bash
# Na raiz do projeto (dentro do WSL)
docker compose up --build
```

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

# Criar migration inicial (apenas na primeira vez)
dotnet ef migrations add InitialCreate \
  --project TaskManager.Infrastructure \
  --startup-project TaskManager.API

# Aplicar migration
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

Os testes de integração usam `WebApplicationFactory` + EF Core InMemory e cobrem os fluxos de autenticação e CRUD de tarefas via HTTP real, sem dependência de banco externo.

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
  "createdByUsername": "string | null"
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
- **Refresh token** — token opaco persistido no banco. Expira por **inatividade de 15 minutos** ou após **7 dias absolutos**. Use `POST /api/auth/refresh` para obter um novo par de tokens antes do access token vencer.

A rotacao de refresh token e automatica: a cada chamada a `/refresh`, o token anterior e invalidado e um novo par e emitido. Sempre armazene o token mais recente.

Para logout, chame `POST /api/auth/revoke` com o refresh token atual — ele sera imediatamente invalidado no banco.

---

## Logs

Os logs são escritos via **Serilog** em dois destinos:

- **Console** — formato compacto, colorido
- **Arquivo** — `logs/taskmanager-YYYYMMDD.log`, rotação diária, retém 7 dias

Em produção (Docker), os logs ficam no bind mount `./logs` mapeado para `/app/logs` no container.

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

> !! Em produção, substitua `Jwt__Key` por um valor secreto seguro. Use `docker-compose.prod.yml` com variáveis de ambiente via secrets do GitHub Actions.

---

## CI/CD

O pipeline GitHub Actions (`.github/workflows/deploy.yml`) executa em todos os branches:

1. **test** — restaura dependencias, roda testes unitarios e de integracao
2. **deploy** (apenas na branch `main`) — faz build das imagens Docker e sobe o ambiente de producao com `docker-compose.prod.yml`

As variaveis sensiveis de producao (`DB_PASSWORD`, `JWT_KEY`, `JWT_ISSUER`, `JWT_AUDIENCE`, `ALLOWED_ORIGIN`) sao injetadas via secrets do repositorio.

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
- Tarefas vinculadas ao usuário criador (`createdByUsername`)
- Logs estruturados com Serilog
- Testes unitários (xUnit + Moq)
- Testes de integração (WebApplicationFactory + EF Core InMemory)
- Swagger/OpenAPI com autenticação JWT integrada
- Docker Compose com init container para migrations (postgres + redis + migrator + api + frontend)
- `docker-compose.prod.yml` para overrides de produção com secrets
- Nginx como reverse proxy para o frontend
- Pipeline CI/CD com GitHub Actions
