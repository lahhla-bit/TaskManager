# Task Manager — Visão Geral do Sistema

**Versão:** 1.0<br/>
**Data:** 2026-05-19<br/>
**Autor:** Lais Costa<br/>
**Status:** Ativo

---

## Sumário

1. [Descrição do Sistema](#1-descrição-do-sistema)
2. [Stack Tecnológica](#2-stack-tecnológica)
3. [Diagrama de Contexto — C4 Nível 1](#3-diagrama-de-contexto--c4-nível-1)
4. [Diagrama de Containers — C4 Nível 2](#4-diagrama-de-containers--c4-nível-2)
5. [Diagrama de Componentes Backend — C4 Nível 3](#5-diagrama-de-componentes-backend--c4-nível-3)
6. [Diagrama de Componentes Frontend — C4 Nível 3](#6-diagrama-de-componentes-frontend--c4-nível-3)
7. [Modelo de Dados](#7-modelo-de-dados)
8. [Fluxos Principais](#8-fluxos-principais)
9. [Arquitetura de Deploy e Infraestrutura](#9-arquitetura-de-deploy-e-infraestrutura)
10. [Pipeline de CI](#10-pipeline-de-ci)
11. [Estratégia de Testes](#11-estratégia-de-testes)
12. [Capacidade Computacional Estimada](#12-capacidade-computacional-estimada)
13. [Riscos e Débitos Técnicos](#13-riscos-e-débitos-técnicos)

---

## 1. Descrição do Sistema

O **Task Manager** é uma aplicação web full-stack de gerenciamento de tarefas com interface estilo Kanban.<br/>
Permite que usuários autenticados criem, editem, movam via drag-and-drop e excluam tarefas organizadas em três colunas de status: **Novo**, **Em Andamento** e **Finalizado**.

O sistema foi projetado para uso pessoal ou de pequenas equipes, com foco em simplicidade operacional, segurança na autenticação e facilidade de deploy via contêineres Docker.

### Princípios Arquiteturais

| Camada | Princípio |
|---|---|
| Backend | Clean Architecture — isolamento total entre domínio, aplicação, infraestrutura e apresentação |
| Frontend | Context + Hooks nativos do React — sem dependência externa de gerenciamento de estado |
| Autenticação | JWT de curta duração (15 min) com Refresh Token rotativo, garantindo sessões seguras de longa duração |
| Deploy | Infraestrutura 100% containerizada e reproduzível via Docker Compose |

---

## 2. Stack Tecnológica

| Camada | Tecnologia | Versão |
|---|---|---|
| Frontend | TypeScript + React + Vite + React Router | 6 / 18 / 8 / 7 |
| Backend | ASP.NET Core — Clean Architecture | .NET 10 (LTS) |
| Banco de Dados | PostgreSQL | 16-alpine |
| Cache Distribuído | Redis | 7-alpine |
| Autenticação | JWT Bearer (HMAC-SHA256) + Refresh Token | — |
| Rate Limiting | AspNetCoreRateLimit (IP-based) | 5.0.0 |
| Logging | Serilog (console + arquivo de erros, rolling diário) | — |
| Reverse Proxy | Nginx | 1.27-alpine |
| Containerização | Docker + Docker Compose | — |
| CI | GitHub Actions | — |
| Testes unitários | xUnit + Moq | 2.9.3 / 4.20.72 |
| Testes de integração | xUnit + WebApplicationFactory | .NET 10 |
| Testes de frontend | Vitest + Testing Library | 5 / 16 |

---

## 3. Diagrama de Contexto — C4 Nível 1

Visão de mais alto nível: quem interage com o sistema e quais sistemas externos fazem parte do ecossistema.

```mermaid
C4Context
    title TaskManager — Diagrama de Contexto

    Person(user, "Usuário", "Acessa via navegador web para gerenciar suas tarefas pessoais ou de equipe")

    System(taskmanager, "TaskManager", "Aplicação web full-stack de gerenciamento de tarefas com quadro Kanban, autenticação JWT e cache Redis")

    System_Ext(github, "GitHub / GitHub Actions", "Repositório de código-fonte e pipeline de CI automatizado")
    System_Ext(docker, "Docker Engine", "Runtime de containerização local ou em servidor de produção")

    Rel(user, taskmanager, "Acessa via HTTPS pelo navegador")
    Rel(github, taskmanager, "Executa build, testes unitários e testes de integração")
    Rel(taskmanager, docker, "Executa como conjunto de contêineres orquestrados")
```

---

## 4. Diagrama de Containers — C4 Nível 2

Visão dos contêineres que compõem o sistema, suas responsabilidades e como se comunicam entre si.

```mermaid
C4Container
    title TaskManager — Diagrama de Containers

    Person(user, "Usuário", "Navegador web")

    Container_Boundary(sys, "TaskManager System") {
        Container(nginx, "Nginx", "nginx:1.27-alpine", "Reverse proxy. Serve o SPA React estático. Roteia /api/* para o backend. Aplica compressão gzip e cache de assets de longa duração.")
        Container(frontend, "Frontend SPA", "TypeScript, React 18 + Vite 8", "Single Page Application com interface Kanban e drag-and-drop. Gerencia estado de autenticação e tarefas via Context API.")
        Container(backend, "Backend API", "ASP.NET Core 10", "API REST com autenticação JWT e refresh token rotativo. Implementa Clean Architecture com quatro camadas isoladas.")
        ContainerDb(db, "PostgreSQL", "postgres:16-alpine", "Banco relacional principal. Armazena usuários, tarefas e refresh tokens. Schema gerenciado por EF Core Migrations.")
        ContainerDb(redis, "Redis", "redis:7-alpine", "Cache distribuído em memória. Armazena mapeamento userId → username com TTL de 30 minutos, evitando consultas repetidas ao banco.")
    }

    Rel(user, nginx, "HTTPS :80", "HTTP/1.1")
    Rel(nginx, frontend, "Serve arquivos estáticos", "Sistema de arquivos")
    Rel(nginx, backend, "Proxy /api/*", "HTTP :8080")
    Rel(frontend, nginx, "Chamadas REST via /api/*", "JSON/HTTP")
    Rel(backend, db, "Consultas ORM via EF Core", "TCP :5432 / Npgsql")
    Rel(backend, redis, "Leitura e escrita de cache", "TCP :6379 / StackExchange.Redis")
```

---

## 5. Diagrama de Componentes Backend — C4 Nível 3

Estrutura interna do backend seguindo Clean Architecture.<br/>
A regra de dependência determina que todas as dependências apontam para dentro — o domínio não conhece nenhuma outra camada.

```mermaid
graph TD
    subgraph API["TaskManager.API — Camada de Apresentação"]
        AC[AuthController]
        TC[TasksController]
        EH[ErrorHandlingMiddleware]
        SW["Swagger / OpenAPI"]
        SL["Serilog<br/>Console + Rolling File"]
    end

    subgraph APP["TaskManager.Application — Casos de Uso"]
        AS[AuthService]
        TS[TaskService]
        UCS[UserCacheService]
        IAS[IAuthService]
        ITS[ITaskService]
        IUCS[IUserCacheService]
        DTO["DTOs<br/>AuthDtos / TaskDto<br/>PagedResult"]
    end

    subgraph INFRA["TaskManager.Infrastructure — Dados"]
        DBC["AppDbContext<br/>EF Core"]
        TR[TaskRepository]
        UR[UserRepository]
        RTR[RefreshTokenRepository]
        MIG["Migrations EF Core<br/>InitialCreate<br/>AddRefreshTokens<br/>AddCreatedByToTask"]
    end

    subgraph DOM["TaskManager.Domain — Núcleo"]
        TI[TaskItem Entity]
        US[User Entity]
        RT[RefreshToken Entity]
        ITR[ITaskRepository]
        IUR[IUserRepository]
        IRTR[IRefreshTokenRepository]
        EN[TaskItemStatus Enum]
    end

    PG[(PostgreSQL 16)]
    RD[(Redis 7)]

    AC --> IAS
    AC --> IUR
    TC --> ITS
    IAS --> AS
    ITS --> TS
    IUCS --> UCS
    AS --> IUR
    AS --> IRTR
    TS --> ITR
    TS --> IUCS
    UCS --> IUR
    UCS --> RD
    TR --> ITR
    UR --> IUR
    RTR --> IRTR
    TR --> DBC
    UR --> DBC
    RTR --> DBC
    DBC --> MIG
    DBC --> PG

    style DOM fill:#d4edda,stroke:#28a745,color:#000
    style APP fill:#cce5ff,stroke:#004085,color:#000
    style INFRA fill:#fff3cd,stroke:#856404,color:#000
    style API fill:#f8d7da,stroke:#721c24,color:#000
```

**Regra de dependência:** `API → Application → Domain ← Infrastructure`

A camada de Domínio não depende de nada. Infrastructure e Application dependem do Domain.<br/>
A camada de API depende de Application e referencia Infrastructure exclusivamente para registro de injeção de dependência.

---

## 6. Diagrama de Componentes Frontend — C4 Nível 3

```mermaid
graph TD
    subgraph Router["React Router v6"]
        LOGIN["/login — LoginPage"]
        BOARD["/ — BoardPage (rota privada)"]
    end

    subgraph Contexts["Context API — Estado Global"]
        AC["AuthContext<br/>JWT token / username<br/>login / register / logout"]
        TC["TaskContext<br/>tarefas / filtros / paginação<br/>operações CRUD"]
    end

    subgraph Components["Componentes de Interface"]
        HEADER[Header.tsx]
        BOARDCOMP["Board.tsx<br/>hello-pangea/dnd"]
        COL["Column.tsx × 3<br/>New / InProgress / Done"]
        CARD["TaskCard.tsx<br/>createdBy / drag handle"]
        TASKMODAL[TaskModal.tsx]
        CONFIRMMODAL[ConfirmModal.tsx]
        STATUSFILTER[StatusFilter.tsx]
    end

    subgraph APILayer["Camada de Comunicação com API"]
        AXIOS["axiosConfig.ts<br/>Bearer token automático<br/>Renova o token durante o uso<br/>Interceptor 401 → refresh → logout"]
        AUTHAPI[authApi.ts]
        TASKSAPI[tasksApi.ts]
    end

    BACKEND[("Backend API<br/>/api/*")]

    LOGIN --> AC
    BOARD --> TC
    BOARD --> BOARDCOMP
    BOARDCOMP --> COL
    COL --> CARD
    COL --> TASKMODAL
    COL --> CONFIRMMODAL
    BOARD --> STATUSFILTER
    HEADER --> AC
    TC --> TASKSAPI
    AC --> AUTHAPI
    TASKSAPI --> AXIOS
    AUTHAPI --> AXIOS
    AXIOS --> BACKEND

    style Contexts fill:#cce5ff,stroke:#004085,color:#000
    style APILayer fill:#fff3cd,stroke:#856404,color:#000
    style Components fill:#f8d7da,stroke:#721c24,color:#000
```

---

## 7. Modelo de Dados

### Diagrama Entidade-Relacionamento

```mermaid
erDiagram
    users {
        id uuid PK
        username varchar(100) UK "NOT NULL"
        password_hash text "NOT NULL"
        created_at timestamptz "NOT NULL"
    }

    tasks {
        id uuid PK
        title varchar(200) "NOT NULL"
        description varchar(1000) "nullable"
        status int "NOT NULL — 0=New 1=InProgress 2=Done"
        created_at timestamptz "NOT NULL"
        updated_at timestamptz"nullable"
        created_by_user_id uuid FK "nullable"
    }

    refresh_tokens {
        id uuid PK
        token_hash varchar(64) UK "NOT NULL"
        user_id uuid FK "NOT NULL"
        expires_at timestamptz "NOT NULL"
        last_used_at timestamptz "NOT NULL"
        is_revoked bool "NOT NULL"
        created_at timestamptz "NOT NULL"
    }

    users ||--o{ tasks : "cria (SET NULL ao deletar)"
    users ||--o{ refresh_tokens : "possui (CASCADE ao deletar)"
```

### Índices

| Tabela | Coluna(s) | Tipo | Finalidade |
|---|---|---|---|
| `users` | `username` | UNIQUE | Verificação de duplicidade no cadastro |
| `tasks` | `status` | B-Tree | Filtro por coluna Kanban |
| `tasks` | `created_at` | B-Tree | Ordenação cronológica |
| `tasks` | `created_by_user_id` | B-Tree | Join com tabela de usuários |
| `refresh_tokens` | `token_hash` | UNIQUE | Lookup pelo SHA-256 do token opaco |
| `refresh_tokens` | `user_id` | B-Tree | Revogação de tokens por usuário |

### Comportamento de Exclusão em Cascata

- Ao excluir um **usuário**: seus refresh tokens são removidos em cascata (`ON DELETE CASCADE`).<br/>
- As tarefas criadas pelo usuário permanecem, mas `created_by_user_id` é definido como `NULL` (`ON DELETE SET NULL`).

---

## 8. Fluxos Principais

### 8.1 Cadastro de Novo Usuário

```mermaid
sequenceDiagram
    actor U as Usuário
    participant FE as Frontend React
    participant NG as Nginx
    participant BE as Backend API
    participant DB as PostgreSQL

    U->>FE: Preenche username e senha, clica em Cadastrar
    FE->>NG: POST /api/auth/register {username, password}
    NG->>BE: POST /api/auth/register (proxy)
    BE->>DB: SELECT EXISTS(users WHERE username = ?)
    DB-->>BE: false (usuário disponível)
    BE->>BE: BCrypt.HashPassword(password, workFactor=11)
    BE->>DB: INSERT INTO users (id, username, password_hash, created_at)
    DB-->>BE: Usuário criado
    BE->>BE: Gera JWT (HS256, expiry 15 min)
    BE->>BE: Gera refresh token (64 bytes aleatórios, base64)
    BE->>DB: INSERT INTO refresh_tokens (token_hash, user_id, expires_at = +7d)
    DB-->>BE: Refresh token armazenado
    BE-->>FE: 201 Created {token, refreshToken, username}
    FE->>FE: Armazena token e refreshToken no estado da aplicação
    FE->>U: Redireciona para o quadro Kanban
```

### 8.2 Autenticação (Login)

```mermaid
sequenceDiagram
    actor U as Usuário
    participant FE as Frontend React
    participant NG as Nginx
    participant BE as Backend API
    participant DB as PostgreSQL

    U->>FE: Preenche username e senha, clica em Entrar
    FE->>NG: POST /api/auth/login {username, password}
    NG->>BE: POST /api/auth/login (proxy)
    BE->>DB: SELECT * FROM users WHERE username = ?
    DB-->>BE: Registro do usuário
    BE->>BE: BCrypt.Verify(password, hash)
    alt Credenciais válidas
        BE->>BE: Gera JWT (HS256, expiry 15 min)
        BE->>BE: Gera refresh token (64 bytes aleatórios)
        BE->>DB: INSERT INTO refresh_tokens (...)
        DB-->>BE: Token armazenado
        BE-->>FE: 200 OK {token, refreshToken, username}
        FE->>FE: Armazena tokens no estado
        FE->>U: Redireciona para o quadro Kanban
    else Usuário inexistente ou senha incorreta
        BE-->>FE: 401 Unauthorized {error: "Usuário ou senha inválidos"}
        FE->>U: Exibe mensagem de erro
    end
```

### 8.3 Renovação de Token (Refresh)

Este fluxo ocorre automaticamente quando o access token expira (a cada ~14 minutos), sem interação do usuário.

```mermaid
sequenceDiagram
    participant FE as Frontend React
    participant NG as Nginx
    participant BE as Backend API
    participant DB as PostgreSQL

    FE->>NG: POST /api/auth/refresh {refreshToken}
    NG->>BE: POST /api/auth/refresh (proxy)
    BE->>DB: SELECT * FROM refresh_tokens WHERE token_hash = SHA256(token)
    DB-->>BE: Registro do refresh token
    BE->>BE: Verifica: não revogado + não expirado absolutamente + não inativo por 15 min
    alt Token válido
        BE->>DB: UPDATE refresh_tokens SET is_revoked = true (revoga o token antigo)
        BE->>BE: Gera novo JWT (15 min)
        BE->>BE: Gera novo refresh token (rotação)
        BE->>DB: INSERT INTO refresh_tokens (hash do novo token, expires_at = +7d)
        DB-->>BE: Novo token armazenado
        BE-->>FE: 200 OK {token, refreshToken, username}
        FE->>FE: Substitui tokens armazenados pelos novos
    else Token inválido ou expirado
        BE-->>FE: 401 Unauthorized
        FE->>FE: Redireciona para /login
    end
```

### 8.4 Logout (Revogação de Token)

```mermaid
sequenceDiagram
    actor U as Usuário
    participant FE as Frontend React
    participant BE as Backend API
    participant DB as PostgreSQL

    U->>FE: Clica em Sair
    FE->>BE: POST /api/auth/revoke {refreshToken}
    BE->>DB: SELECT * FROM refresh_tokens WHERE token_hash = SHA256(token)
    DB-->>BE: Registro do refresh token
    BE->>DB: UPDATE refresh_tokens SET is_revoked = true
    DB-->>BE: 1 linha afetada
    BE-->>FE: 204 No Content
    FE->>FE: Limpa tokens do estado
    FE->>U: Redireciona para /login
```

### 8.5 Criação de Tarefa

```mermaid
sequenceDiagram
    actor U as Usuário
    participant FE as Frontend React
    participant NG as Nginx
    participant BE as Backend API
    participant DB as PostgreSQL

    U->>FE: Clica em "Adicionar Tarefa" e preenche o formulário
    FE->>NG: POST /api/tasks {title, description} [Authorization: Bearer JWT]
    NG->>BE: POST /api/tasks (proxy)
    BE->>BE: Valida JWT — extrai userId do claim NameIdentifier
    BE->>BE: Valida DTO — título obrigatório, máximo 200 caracteres
    BE->>DB: INSERT INTO tasks (id, title, description, status=0, created_at, created_by_user_id)
    DB-->>BE: Tarefa criada
    BE->>BE: MapToDtoAsync — busca username via UserCacheService (Redis → DB)
    BE-->>FE: 201 Created {TaskDto com createdByUsername}
    FE->>FE: Adiciona card na coluna "Novo"
    FE->>U: Exibe confirmação de tarefa criada
```

### 8.6 Drag-and-Drop (Mudança de Status)

```mermaid
sequenceDiagram
    actor U as Usuário
    participant FE as Frontend dnd
    participant NG as Nginx
    participant BE as Backend API
    participant DB as PostgreSQL

    U->>FE: Arrasta card de "Novo" para "Em Andamento"
    FE->>FE: Atualiza estado local de forma otimista (UI imediata)
    FE->>NG: PATCH /api/tasks/{id}/status {status: 1} [Bearer JWT]
    NG->>BE: PATCH /api/tasks/{id}/status (proxy)
    BE->>BE: Valida JWT
    BE->>DB: SELECT * FROM tasks WHERE id = ?
    DB-->>BE: Tarefa encontrada
    BE->>BE: Verifica se o usuário é o criador (senão, 403)
    BE->>DB: UPDATE tasks SET status=1, updated_at=NOW() WHERE id=?
    DB-->>BE: 1 linha afetada
    BE-->>FE: 200 OK {TaskDto atualizado}
    FE->>FE: Confirma estado local com dados do servidor
```

### 8.7 Exclusão de Tarefa

```mermaid
sequenceDiagram
    actor U as Usuário
    participant FE as Frontend React
    participant NG as Nginx
    participant BE as Backend API
    participant DB as PostgreSQL

    U->>FE: Clica no ícone de excluir no card da tarefa
    FE->>U: Exibe modal de confirmação
    alt Usuário confirma
        FE->>NG: DELETE /api/tasks/{id} [Bearer JWT]
        NG->>BE: DELETE /api/tasks/{id} (proxy)
        BE->>BE: Valida JWT
        BE->>DB: SELECT * FROM tasks WHERE id = ?
        DB-->>BE: Tarefa encontrada
        BE->>BE: Verifica se o usuário é o criador (senão, 403)
        BE->>DB: DELETE FROM tasks WHERE id = ?
        DB-->>BE: 1 linha afetada
        BE-->>FE: 204 No Content
        FE->>FE: Remove card do estado local
        FE->>U: Exibe confirmação de exclusão
    else Usuário cancela
        FE->>U: Fecha modal, nenhuma ação tomada
    end
```

### 8.8 Tratamento Global de Erros

```mermaid
sequenceDiagram
    participant C as Controller / Service
    participant EH as ErrorHandlingMiddleware
    participant SL as Serilog Logger
    participant FE as Frontend React

    C->>C: Lança exceção não tratada
    EH->>EH: Captura exceção no pipeline ASP.NET Core
    EH->>SL: LogError com método, path e mensagem
    SL->>SL: Grava no console e em logs/taskmanager-YYYYMMDD.txt
    EH->>EH: Mapeia tipo de exceção para HTTP status code
    Note over EH: ArgumentException → 400<br/>KeyNotFoundException → 404<br/>UnauthorizedAccessException → 401<br/>ForbiddenAccessException → 403<br/>DuplicateUsernameException → 409<br/>Exception → 500
    EH-->>FE: JSON {error, status, timestamp}
    FE->>FE: Interceptor Axios exibe toast de erro ao usuário
```

### 8.9 Cache de Nomes de Usuário (Redis)

```mermaid
sequenceDiagram
    participant TS as TaskService
    participant UCS as UserCacheService
    participant RD as Redis
    participant DB as PostgreSQL

    TS->>UCS: GetUsernameByIdAsync(userId)
    UCS->>RD: GET "taskmanager:user:username:{userId}"
    alt Cache hit (TTL 30 min)
        RD-->>UCS: username (string)
        UCS-->>TS: username
    else Cache miss
        RD-->>UCS: null
        UCS->>DB: SELECT username FROM users WHERE id = ?
        DB-->>UCS: username
        UCS->>RD: SET "taskmanager:user:username:{userId}" = username (EX 1800s)
        RD-->>UCS: OK
        UCS-->>TS: username
    end
```

---

## 9. Arquitetura de Deploy e Infraestrutura

### Diagrama de Infraestrutura (Docker Compose)

```mermaid
graph TB
    subgraph Host["Servidor / Máquina Local"]
        subgraph DC["Rede Docker Compose (taskmanager_default)"]
            subgraph FEC["frontend — nginx:1.27-alpine — :80"]
                NX["Nginx<br/>Serve SPA estático<br/>Proxy /api/* → api:8080<br/>Gzip + Cache de assets"]
            end

            subgraph BEC["api — aspnet:10.0 — :8080"]
                NET[".NET API<br/>JWT + Refresh Token<br/>Rate Limiting<br/>Serilog Logger"]
            end

            subgraph DBC["postgres — postgres:16-alpine — :5432"]
                PG[("PostgreSQL 16<br/>Volume: postgres_data")]
            end

            subgraph RDC["redis — redis:7-alpine — :6379"]
                RD[("Redis 7<br/>maxmemory: 128mb<br/>policy: allkeys-lru")]
            end

            MIGRATE["db-migrate<br/>Init Container<br/>dotnet ef database update<br/>Encerra com exit 0"]
        end

        VOL1[Volume: postgres_data]
        VOL2["Volume: ./logs → /app/logs"]
    end

    BROWSER["Navegador :80"] --> FEC
    FEC -->|"/api/* proxy"| BEC
    BEC --> DBC
    BEC --> RDC
    MIGRATE --> DBC
    MIGRATE -.->|"service_completed_successfully"| BEC
    DBC --- VOL1
    BEC --- VOL2
```

### Estratégia de Migrations em Produção

As migrations do EF Core **não são executadas no startup da API**.<br/>
Um serviço dedicado (`db-migrate`) atua como init container, garantindo a separação de responsabilidades:

1. `db-migrate` é construído usando o target `migrator` do Dockerfile multistage (imagem SDK com `dotnet-ef` instalado)
2. Executa `dotnet ef database update` e encerra com código de saída 0
3. O serviço `api` sobe apenas após `db-migrate` concluir com sucesso (`condition: service_completed_successfully`)
4. Em desenvolvimento local (`ASPNETCORE_ENVIRONMENT=Development`), a migration é aplicada automaticamente no startup da API para facilitar o fluxo do desenvolvedor

### Build Multistage

**Backend (Dockerfile):**

| Stage | Imagem Base | Ação |
|---|---|---|
| `build` | `sdk:10.0` | `dotnet publish -c Release -o /app/publish` |
| `migrator` | `sdk:10.0` | Instala `dotnet-ef`, aguarda execução de migrations |
| `runtime` | `aspnet:10.0` | Copia binários publicados, cria `/app/logs`, expõe :8080 |

**Frontend (Dockerfile):**

| Stage | Imagem Base | Ação |
|---|---|---|
| `build` | `node:24-alpine` | `npm ci && npm run build → /app/dist` |
| `runtime` | `nginx:1.27-alpine` | Copia `/app/dist` e `nginx.conf`, expõe :80 |

### Nginx — Configuração de Roteamento

| Path | Destino | Estratégia |
|---|---|---|
| `/api/*` | `http://api:8080` | Proxy reverso com timeout |
| `/*` (assets estáticos) | `/usr/share/nginx/html` | Serve estático + cache 1 ano |
| `/*` (rotas React Router) | `index.html` | Fallback `try_files` para deep links |

---

## 10. Pipeline de CI

```mermaid
flowchart LR
    PUSH["Push ou PR<br/>em qualquer branch"] --> TEST

    subgraph TEST["Job: test — ubuntu-latest"]
        T1[Checkout] --> T2["Setup .NET<br/>10.0.x"]
        T2 --> T3[dotnet restore]
        T3 --> T4["dotnet test<br/>TaskManager.Tests<br/>xUnit + Moq"]
        T4 --> T5["dotnet test<br/>TaskManager.IntegrationTests<br/>WebApplicationFactory + Testcontainers"]
    end

    PUSH --> FRONT

    subgraph FRONT["Job: frontend — ubuntu-latest"]
        F1[Checkout] --> F2["Setup Node<br/>24"]
        F2 --> F3[npm ci]
        F3 --> F4[npm run lint]
        F4 --> F5["npm test<br/>Vitest"]
        F5 --> F6["npm run build<br/>tsc + vite"]
    end

    style TEST fill:#cce5ff,stroke:#004085,color:#000
```

O pipeline não faz deploy. Para subir o ambiente de produção com `docker-compose.prod.yml`, defina no servidor:

| Variável | Descrição |
|---|---|
| `DB_PASSWORD` | Senha do PostgreSQL em produção |
| `JWT_KEY` | Chave secreta de assinatura JWT (mínimo 32 caracteres) |
| `JWT_ISSUER` | Issuer do JWT configurado no servidor |
| `JWT_AUDIENCE` | Audience do JWT configurado no servidor |
| `ALLOWED_ORIGIN` | Origin do frontend em produção (usado em desenvolvimento via CORS) |

---

## 11. Estratégia de Testes

O projeto adota dois níveis de teste no backend e uma suíte no frontend, executados no CI:

### Testes Unitários — `TaskManager.Tests` (.NET 10)

- **Tecnologia:** xUnit + Moq
- **Escopo:** Serviços da camada Application em isolamento total do banco de dados
- **Cobertura:** `AuthService` (login, registro, refresh, revogação) e `TaskService` (CRUD completo)
- **Padrão:** Repositórios e dependências substituídos por mocks via Moq

### Testes de Integração — `TaskManager.IntegrationTests` (.NET 10)

- **Tecnologia:** xUnit + `WebApplicationFactory<Startup>` + Testcontainers (PostgreSQL 16 e Redis 7)
- **Escopo:** Fluxos HTTP completos do endpoint até o banco de dados real, com as migrations aplicadas
- **Cobertura:**
  - `AuthIntegrationTests`: registro, login, conflito de username (inclusive simultâneo), senha incorreta, usuário não encontrado
  - `RefreshTokenIntegrationTests`: rotação de token, uso simultâneo do mesmo token, uso de token antigo após rotação, revogação, token inválido
  - `TasksIntegrationTests`: listagem paginada, filtro por status, criação, atualização, deleção, acesso sem autenticação
  - `MigrationsTests`: descoberta de todas as migrations, modelo sem alterações pendentes e conversão dos refresh tokens existentes
- **Configuração especial:** Todos os testes de integração compartilham uma única instância de `WebApplicationFactory` via `[CollectionDefinition]`

### Testes de Frontend (Vitest + Testing Library)

- **Escopo:** ciclo da sessão (renovação, requisições simultâneas, logout), interceptors do Axios, login e board
- **Padrão:** as chamadas HTTP são simuladas e os componentes são testados pelo comportamento visível ao usuário

---

## 12. Capacidade Computacional Estimada

### 12.1 — Perfil de Carga

O TaskManager é uma aplicação CRUD com operações de baixa intensidade computacional:

- Sem processamento assíncrono pesado ou jobs em background
- Sem geração de relatórios ou exportações complexas
- Queries simples: SELECT por status, INSERT, UPDATE por ID, DELETE por ID
- Autenticação stateless — JWT validado em memória sem round-trip ao banco

### 12.2 — Estimativa por Camada

**Frontend (Nginx + SPA estática)**

| Cenário | Usuários Simultâneos | RAM | CPU | Bandwidth |
|---|---|---|---|---|
| Pessoal / Dev | 1–5 | 32 MB | < 0.1 vCPU | < 1 Mbps |
| Pequena equipe | 10–50 | 64 MB | 0.25 vCPU | 5 Mbps |
| Empresa pequena | 100–500 | 128 MB | 0.5 vCPU | 20 Mbps |

**Backend (.NET API)**

| Cenário | RPS | RAM / instância | CPU / instância | Latência p95 |
|---|---|---|---|---|
| Pessoal / Dev | < 10 | 128 MB | 0.1 vCPU | < 50 ms |
| Pequena equipe | 10–100 | 256 MB | 0.5 vCPU | < 100 ms |
| Empresa pequena | 100–500 | 512 MB | 1 vCPU | < 200 ms |
| Escala horizontal | 500–2000 | 512 MB × N | 1 vCPU × N | < 200 ms |

**Banco de Dados (PostgreSQL)**

| Cenário | Conexões | RAM | CPU | Crescimento de dados |
|---|---|---|---|---|
| Pessoal / Dev | 5–10 | 256 MB | 0.25 vCPU | ~1 MB/mês |
| Pequena equipe | 20–50 | 512 MB | 0.5 vCPU | ~50 MB/mês |
| Empresa pequena | 50–200 | 1–2 GB | 1–2 vCPU | ~500 MB/mês |

**Cache Redis**

O Redis armazena exclusivamente mapeamentos `userId → username` com TTL de 30 minutos.<br/>
O consumo de memória é desprezível: ~100 bytes por entrada × número de usuários ativos.<br/>
Configurado com `maxmemory 128mb` e política `allkeys-lru` (evicção automática sob pressão de memória).

**Pool de conexões (Npgsql + EF Core)**

O backend utiliza `AddDbContextPool` com limites definidos na connection string via Npgsql:
- Produção: `Maximum Pool Size=100; Minimum Pool Size=5`
- Desenvolvimento: `Maximum Pool Size=20; Minimum Pool Size=2`

### 12.3 — Configuração de Servidor Recomendada (AWS)

**Ambiente de Desenvolvimento / MVP (~USD 27/mês)**

| Recurso | Especificação | Custo estimado |
|---|---|---|
| EC2 (API + Nginx) | 1x t3.micro (2 vCPUs, 1 GB RAM) | USD 7.60/mês |
| RDS PostgreSQL | 1x db.t3.micro (2 vCPUs, 1 GB RAM) | USD 12.40/mês |
| ElastiCache Redis | 1x cache.t3.micro | USD 2.90/mês |
| Armazenamento EBS + RDS | 20 GB gp3 × 2 | USD 3.60/mês |
| IP Público | EC2 | USD 3.60/mês |

**Pequena Equipe — 10 a 50 usuários (~USD 60/mês)**

| Recurso | Especificação | Custo estimado |
|---|---|---|
| EC2 (API + Nginx) | 1x t3.small (2 vCPUs, 2 GB RAM) | USD 15.20/mês |
| RDS PostgreSQL | 1x db.t3.small (2 vCPUs, 2 GB RAM) | USD 24.80/mês |
| ElastiCache Redis | 1x cache.t3.small | USD 5.80/mês |
| Armazenamento | 40 GB gp3 × 2 | USD 7.20/mês |
| IP Público + Tráfego | ~50 GB outbound | USD 8.10/mês |

**Empresa Pequena — 100 a 500 usuários, alta disponibilidade (~USD 300–420/mês)**

| Recurso | Especificação | Custo estimado |
|---|---|---|
| ALB (Load Balancer) | 1x AWS ALB | USD 22.50/mês |
| EC2 Frontend/API | 2x t3.small | USD 22.50/mês |
| RDS PostgreSQL Multi-AZ | 1x db.t3.large (2 vCPUs, 8 GB RAM) | USD 198.60/mês |
| ElastiCache Redis | 1x cache.t3.medium | USD 23.20/mês |
| Armazenamento | 40 GB EC2 + 100 GB RDS | USD 23.20/mês |
| IPs / NAT Gateway | — | USD 7.20/mês |
| Tráfego de rede | ~200 GB outbound | USD 18.00/mês |

---

## 13. Riscos e Débitos Técnicos

| ID | Risco / Débito | Severidade | Status | Esforço de Resolução |
|---|---|---|---|---|
| DT-001 | .NET Core 3.1 — End of Life desde dezembro de 2022 | Alta | Resolvido (2026-12) | Migrado para .NET 10 LTS — ver ADR-008 |
| DT-002 | HTTPS não forçado no Nginx em produção | Alta | Aberto | Baixo — configuração Nginx + certificado TLS |
| DT-003 | Refresh tokens sem limpeza automática de registros expirados | Baixa | Aberto | Baixo — job agendado ou TTL no banco |
| DT-004 | Rate limiting em memória por instância — não funciona em deploy horizontal | Média | Aberto | Médio — substituir MemoryCache por Redis |
| DT-005 | Tarefas alteráveis por qualquer usuário autenticado | Média | Resolvido (2026-12) | Edição e exclusão restritas ao criador — ver ADR-006. A leitura continua compartilhada por decisão |

---

*Documento atualizado em 2026-05-19. Para sugestões ou correções, abra um Pull Request neste repositório.*
