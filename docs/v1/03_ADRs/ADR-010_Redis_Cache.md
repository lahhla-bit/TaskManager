# ADR-010 — Redis como Cache Distribuído para Dados de Usuário

**Status:** Aceito<br/>
**Data:** 2026-05<br/>
**Autora:** Lais Costa

> **Atualização (2026-12):** a listagem (`GET /api/tasks`) passou a obter o autor por JOIN no repositório. Resolver os usernames em paralelo pelo cache usava o mesmo `DbContext` de forma concorrente e falhava com o cache vazio. O `UserCacheService` segue em uso nas operações sobre uma única tarefa.

---

## Contexto

O `TaskDto` expõe o campo `createdByUsername`, que exige uma consulta à tabela `users` para cada tarefa retornada na listagem.<br/>
Em uma listagem paginada de 20 tarefas, isso representava até 20 consultas adicionais ao banco de dados por requisição, uma para cada `created_by_user_id` distinto.

Como o `username` de um usuário raramente muda, consultar o banco em cada requisição para obter esse dado é desnecessário e aumenta a carga no PostgreSQL sem benefício proporcional.

---

## Decisão

O **Redis 7** foi adicionado como cache distribuído, acessado via `IDistributedCache` da abstração nativa do ASP.NET Core com o provedor `StackExchange.Redis`.

Um serviço dedicado, `UserCacheService`, implementa a interface `IUserCacheService` e encapsula toda a lógica de cache:

### Fluxo de resolução de username

```mermaid
flowchart TD
    TS["TaskService<br/>MapToDtoAsync(task)"] --> UCS
    UCS{"UserCacheService<br/>GetUsernameByIdAsync(userId)"}
    UCS -->|"GET key"| RD[(Redis)]
    RD -->|"Cache hit (TTL 30 min)"| RETURN["Retorna username"]
    RD -->|"Cache miss"| DB[(PostgreSQL)]
    DB -->|"SELECT username FROM users WHERE id = ?"| UCS2["Armazena no Redis<br/>SET key = username EX 1800"]
    UCS2 --> RETURN
```

### Especificações do cache

| Parâmetro | Valor |
|---|---|
| Imagem Docker | `redis:7-alpine` |
| Memória máxima | 128 MB |
| Política de evicção | `allkeys-lru` (remove os menos recentemente usados) |
| TTL por entrada | 30 minutos (1800 segundos) |
| Prefixo de chave | `taskmanager:` (configurado via `InstanceName`) |
| Formato da chave | `taskmanager:user:username:{userId}` |
| Valor armazenado | `username` (string) |

### Configuração do container Redis

```yaml
redis:
  image: redis:7-alpine
  command: redis-server --maxmemory 128mb --maxmemory-policy allkeys-lru
  healthcheck:
    test: ["CMD", "redis-cli", "ping"]
    interval: 10s
    timeout: 5s
    retries: 5
```

### Integração com `IDistributedCache`

O uso da abstração `IDistributedCache` (e não de `IConnectionMultiplexer` diretamente) é intencional: permite substituir o Redis por qualquer outro provedor de cache distribuído (SQL Server, NCache, etc.) sem alterar `UserCacheService`. Em testes de integração, a implementação InMemory da interface é usada automaticamente pelo `WebApplicationFactory`.

---

## Consequências

**Positivas:**

- Consultas à tabela `users` por `userId` são eliminadas após o primeiro acesso. Dados de usuário servidos diretamente da memória RAM do Redis
- Redução de carga no PostgreSQL proporcional ao número de tarefas e usuários ativos
- A abstração `IDistributedCache` desacopla `UserCacheService` do Redis. Substituição por outro provedor não exige mudança no serviço
- O Redis é configurado com política `allkeys-lru`, garantindo que o cache se gerencie automaticamente sob pressão de memória

**Negativas:**

- Adiciona mais um serviço ao Docker Compose e ao deploy, aumentando a complexidade operacional
- Em caso de falha do Redis, o sistema pode degradar. `UserCacheService` deve ser resiliente a erros do Redis (fallback para banco)
- O campo `username` em cache pode ficar desatualizado se o username do usuário for alterado. Atualmente não há endpoint de alteração de username, mas isso pode ser considerado em evoluções futuras
- Em ambiente de múltiplas instâncias da API, o Redis deve ser um serviço compartilhado (não por instância). A configuração atual já suporta isso

---

## Alternativas Consideradas

| Alternativa | Motivo da rejeição |
|---|---|
| `IMemoryCache` (MemoryCache em processo) | Não é compartilhado entre instâncias horizontais da API, dados inconsistentes em escala horizontal |
| Consulta direta ao banco a cada requisição | Funcional, mas ineficiente. N+1 queries por listagem de tarefas |
| Incluir o username na entidade `TaskItem` desnormalizando | Viola a normalização do banco de dados e cria problemas de consistência se o username mudar |
| Carregar users via JOIN no repositório | Adequado como alternativa ao cache, mas exige query mais complexa e ainda depende do banco em toda requisição |

---

*ADR-010 última revisão em 2026-05-19*
