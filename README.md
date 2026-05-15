# Task Manager

Gerenciador de tarefas full-stack com Kanban board, drag-and-drop e autenticação JWT.

## Tecnologias

| Camada      | Stack                                                                     |
|-------------|---------------------------------------------------------------------------|
| Frontend    | React 18 · Vite 5 · React Router DOM 6 · @hello-pangea/dnd · react-hot-toast · Axios |
| Backend     | C# .NET 8 · Clean Architecture · EF Core 8 · BCrypt.Net                  |
| Banco       | PostgreSQL 16                                                             |
| Auth        | JWT Bearer (HMAC-SHA256 · expira em 8h)                                  |
| Logs        | Serilog (console + arquivo rotacionado diariamente)                      |
| Testes      | xUnit · Moq                                                              |
| Infra       | Docker · Docker Compose · Nginx                                          |

---

## Estrutura do projeto

```
taskmanager/
├── docker-compose.yml
├── backend/
│   ├── Dockerfile
│   ├── TaskManager.sln
│   ├── TaskManager.Domain/          # Entidades (TaskItem, User), Enums, Interfaces de repositório
│   ├── TaskManager.Application/     # DTOs, Interfaces de serviço, Services (AuthService, TaskService)
│   ├── TaskManager.Infrastructure/  # AppDbContext (EF Core), Repositórios, Migrations
│   ├── TaskManager.API/             # Controllers, Middleware, Program.cs, Startup.cs
│   └── TaskManager.Tests/           # Testes unitários (xUnit + Moq)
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
 └── Application (casos de uso · AuthService · TaskService · DTOs)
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

- [.NET 8 SDK](https://learn.microsoft.com/en-us/dotnet/core/install/linux-ubuntu) instalado no WSL
- [Node.js](https://github.com/nvm-sh/nvm) ≥ 18 instalado no WSL (recomendado via `nvm`)
- PostgreSQL acessível (local no WSL ou via Docker)

---

## Como rodar

### Opção 1 — Docker Compose (recomendado)

```bash
# Na raiz do projeto (dentro do WSL)
docker compose up --build
```

| Serviço  | URL                           |
|----------|-------------------------------|
| Frontend | http://localhost              |
| API      | http://localhost:8080         |
| Swagger  | http://localhost:8080/swagger |
| Postgres | localhost:5432                |

> A API aplica as migrations automaticamente na inicialização.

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
dotnet test --logger "console;verbosity=detailed"
```

---

## Endpoints da API

### Auth

| Método | Rota                 | Descrição           | Auth |
|--------|----------------------|---------------------|------|
| POST   | /api/auth/register   | Criar conta         | Não   |
| POST   | /api/auth/login      | Login → retorna JWT | Não   |

### Tasks

| Método | Rota                       | Descrição                          | Auth |
|--------|----------------------------|------------------------------------|------|
| GET    | /api/tasks                 | Listar tarefas (paginado, filtro)  | Sim   |
| GET    | /api/tasks/{id}            | Buscar por ID                      | Sim   |
| POST   | /api/tasks                 | Criar tarefa                       | Sim   |
| PUT    | /api/tasks/{id}            | Atualizar título/descrição/status  | Sim   |
| PATCH  | /api/tasks/{id}/status     | Atualizar apenas status (drag)     | Sim   |
| DELETE | /api/tasks/{id}            | Excluir tarefa                     | Sim   |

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
  "updatedAt": "2024-01-02T00:00:00Z | null"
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

---

## Logs

Os logs são escritos via **Serilog** em dois destinos:

- **Console** — formato compacto, colorido
- **Arquivo** — `logs/taskmanager-YYYYMMDD.log`, rotação diária, retém 7 dias

Em produção (Docker), os logs ficam no bind mount `./logs` mapeado para `/app/logs` no container.

---

## Variáveis de ambiente (API)

| Variável                               | Descrição                       |
|----------------------------------------|---------------------------------|
| `ConnectionStrings__DefaultConnection` | String de conexão PostgreSQL    |
| `Jwt__Key`                             | Chave secreta (≥ 32 chars)      |
| `Jwt__Issuer`                          | Issuer do token                 |
| `Jwt__Audience`                        | Audience do token               |
| `AllowedOrigins__0`                    | URL do frontend (CORS)          |

> !! Em produção, substitua `Jwt__Key` por um valor secreto seguro.

---

## Funcionalidades

- CRUD completo de tarefas
- Autenticação com JWT (login + registro, senha com BCrypt)
- Board Kanban com 3 colunas (Novo / Em Andamento / Finalizado)
- Drag-and-drop entre colunas
- Modal de confirmação ao excluir tarefa
- Filtro por status
- Paginação na API
- Cards com cor por status
- Notificações toast
- Roteamento com React Router DOM (rota privada)
- Logs estruturados com Serilog
- Testes unitários (xUnit + Moq)
- Swagger/OpenAPI com autenticação JWT integrada
- Docker Compose (postgres + api + frontend)
- Nginx como reverse proxy para o frontend
- Migrations automáticas na inicialização da API
