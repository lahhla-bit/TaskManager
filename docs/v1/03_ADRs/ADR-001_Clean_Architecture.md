# ADR-001 — Clean Architecture no Backend

**Status:** Aceito<br/>
**Data:** 2026-05<br/>
**Autora:** Lais Costa

---

## Contexto

O backend do TaskManager precisava de uma estrutura que permitisse:

- Testar as regras de negócio de forma isolada, sem dependência de banco de dados real
- Evoluir ou trocar detalhes de infraestrutura (banco, ORM, cache) sem impactar as regras de negócio
- Manter fronteiras claras de responsabilidade entre as diferentes preocupações do sistema

Uma estrutura monolítica sem separação de camadas tornaria os testes unitários dependentes de mocks profundos e dificultaria a substituição do ORM ou do banco de dados no futuro.

---

## Decisão

O backend foi dividido em **quatro projetos** seguindo os princípios de Clean Architecture:

```mermaid
graph LR
    API["TaskManager.API<br/>Apresentação"] --> APP
    APP["TaskManager.Application<br/>Casos de Uso"] --> DOM
    INFRA["TaskManager.Infrastructure<br/>Dados"] --> DOM
    DOM["TaskManager.Domain<br/>Núcleo / Entidades"]

    style DOM fill:#d4edda,stroke:#28a745,color:#000
    style APP fill:#cce5ff,stroke:#004085,color:#000
    style INFRA fill:#fff3cd,stroke:#856404,color:#000
    style API fill:#f8d7da,stroke:#721c24,color:#000
```

**Regra de dependência:** as dependências apontam exclusivamente para dentro, o Domínio não conhece nenhuma outra camada.

### Responsabilidades por camada

| Projeto | Responsabilidade | Depende de |
|---|---|---|
| `TaskManager.Domain` | Entidades, enums, interfaces de repositório | Ninguém |
| `TaskManager.Application` | Serviços de caso de uso, DTOs, interfaces de serviço | Domain |
| `TaskManager.Infrastructure` | EF Core, repositórios concretos, migrations, Redis | Domain |
| `TaskManager.API` | Controllers, middlewares, Startup, Swagger, Serilog | Application + Infrastructure (apenas DI) |

### Inversão de dependência aplicada

Os repositórios são definidos como interfaces em `Domain` (`ITaskRepository`, `IUserRepository`, `IRefreshTokenRepository`) e implementados em `Infrastructure`.<br/>
Os serviços em `Application` dependem exclusivamente das interfaces, nunca das implementações concretas.<br/>
O container de DI na camada `API` (Startup.cs) é o único ponto onde as implementações concretas são registradas.

---

## Consequências

**Positivas:**

- As camadas Domain e Application são 100% testáveis sem banco de dados. Os testes unitários usam Moq para substituir os repositórios
- A troca do ORM (EF Core) ou do banco de dados (PostgreSQL → outro) afeta apenas a camada Infrastructure, sem tocar em Application ou Domain
- A separação de responsabilidades facilita o entendimento do código por novos desenvolvedores

**Negativas:**

- Maior quantidade de código inicial: interfaces de repositório, DTOs, mapeamentos entre entidades e DTOs
- Para operações simples, o fluxo passa por mais camadas (Controller → Service → Repository → DbContext), o que aumenta a quantidade de arquivos envolvidos
- A API atualmente referencia diretamente `IUserRepository` em `AuthController` para verificar existência de usuário antes de chamar o serviço, isso é um vazamento de responsabilidade que deveria estar em `AuthService`

---

## Alternativas Consideradas

| Alternativa | Motivo da rejeição |
|---|---|
| Estrutura em camadas simples (Controller → Repository) | Acoplaria regras de negócio diretamente ao ORM, dificultando testes e substituição de tecnologia |
| CQRS com MediatR | Adicionaria complexidade desnecessária para o tamanho atual do projeto |
| Vertical Slice Architecture | Adequada para sistemas maiores. Para este escopo, Clean Architecture oferece melhor clareza estrutural |

---

*ADR-001 última revisão em 2026-05-19*
