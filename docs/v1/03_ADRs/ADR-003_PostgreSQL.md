# ADR-003 — PostgreSQL como Banco de Dados Relacional

**Status:** Aceito<br/>
**Data:** 2026-05<br/>
**Autora:** Lais Costa

---

## Contexto

O sistema precisa persistir três tipos de dados com relacionamentos claros:

- **Usuários** entidade central, identificada por username único
- **Tarefas** entidade principal do negócio, com vínculo opcional ao usuário criador
- **Refresh Tokens** entidade de segurança, com FK obrigatória para o usuário e comportamento de cascata na exclusão

Os requisitos de dados incluem: UUIDs como chaves primárias, timestamps com timezone, índices de busca eficientes, integridade referencial entre tabelas e schema gerenciado por migrations versionadas.

---

## Decisão

O banco de dados relacional escolhido foi o **PostgreSQL 16** acessado via **EF Core** com o provedor **Npgsql**.

### Justificativas técnicas

| Requisito | Solução PostgreSQL |
|---|---|
| Chaves primárias sem colisão distribuída | UUID nativo (`gen_random_uuid()`) como PK |
| Timestamps sem problemas de timezone | Tipo `timestamptz` (timestamp with time zone) |
| Integridade referencial | FK `refresh_tokens → users (CASCADE)` e `tasks → users (SET NULL)` |
| Índices eficientes | B-Tree em `status`, `created_at` e `created_by_user_id` |
| Schema versionado | EF Core Migrations com histórico no próprio banco |

### Configuração de Pool de Conexões (Npgsql)

O pool de conexões é configurado diretamente na connection string via parâmetros Npgsql:

| Ambiente | Maximum Pool Size | Minimum Pool Size |
|---|---|---|
| Produção | 100 | 5 |
| Desenvolvimento | 20 | 2 |

O `AddDbContextPool` do EF Core reutiliza instâncias de `DbContext` entre requisições, reduzindo overhead de alocação.

### Estratégia de Migrations em Produção

As migrations **não são executadas no startup da API em produção**.<br/>
Um init container dedicado (`db-migrate`) é responsável por executar `dotnet ef database update` antes da API subir, garantindo que o schema esteja sempre atualizado de forma controlada.

Em desenvolvimento, a migration é aplicada automaticamente no startup da API para facilitar o fluxo do desenvolvedor (`db.Database.Migrate()` no `Configure` do `Startup.cs`, condicionado a `env.IsDevelopment()`).

---

## Consequências

**Positivas:**

- UUIDs como PK eliminam colisões em cenários de geração distribuída e não expõem sequência de criação
- `timestamptz` armazena tudo em UTC internamente, evitando bugs de timezone em diferentes ambientes
- EF Core Migrations mantém o histórico de evolução do schema versionado junto ao código-fonte
- O PostgreSQL suporta features avançadas (JSONB, full-text search, particionamento) que podem ser utilizadas em evoluções futuras sem troca de banco

**Negativas:**

- Requer um container adicional (postgres) em qualquer ambiente de execução, inclusive desenvolvimento local
- Migrations aplicadas no startup em desenvolvimento podem falhar silenciosamente se o banco não estiver disponível. Mitigado pelo healthcheck no Docker Compose

---

## Alternativas Consideradas

| Alternativa | Motivo da rejeição |
|---|---|
| SQLite | Não suporta `timestamptz` nativo nem concorrência real para múltiplos usuários |
| MySQL / MariaDB | Suporte a UUID e timezone menos robusto. Ecossistema .NET menos maduro via EF Core |
| SQL Server | Licença comercial, imagem Docker significativamente maior |
| MongoDB | Dados têm estrutura relacional clara, banco NoSQL não traz benefício neste contexto |

---

*ADR-003 última revisão em 2026-05-19*
