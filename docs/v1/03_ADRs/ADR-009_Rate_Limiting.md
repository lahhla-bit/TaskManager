# ADR-009 — Rate Limiting com AspNetCoreRateLimit

**Status:** Aceito<br/>
**Data:** 2026-05<br/>
**Autora:** Lais Costa

---

## Contexto

Os endpoints `/api/auth/login` e `/api/auth/register` estavam expostos a ataques de força bruta sem nenhum mecanismo de limitação de requisições.<br/>
Um atacante poderia realizar milhares de tentativas de login por segundo sem restrição, comprometendo a segurança das contas de usuário.

Além disso, os demais endpoints da API também precisavam de proteção contra uso abusivo, como scripts automatizados que consumissem recursos do servidor de forma desproporcional.

---

## Decisão

O rate limiting por IP foi implementado com a biblioteca open-source **AspNetCoreRateLimit 5.0.0**.

### Regras configuradas

As regras são definidas em `appsettings.json` na seção `IpRateLimiting.GeneralRules`:

| Endpoint | Período | Limite (Produção) |
|---|---|---|
| `POST /api/auth/login` | 1 minuto | 5 requisições por IP |
| `POST /api/auth/register` | 1 minuto | 5 requisições por IP |
| Todos os demais (`*`) | 1 minuto | 100 requisições por IP |

Em desenvolvimento, os limites são relaxados para não atrapalhar o fluxo de trabalho:

| Endpoint | Período | Limite (Desenvolvimento) |
|---|---|---|
| `POST /api/auth/login` | 1 minuto | 30 requisições por IP |
| `POST /api/auth/register` | 1 minuto | 30 requisições por IP |
| Todos os demais | 1 minuto | 500 requisições por IP |

### Posição no pipeline ASP.NET Core

```mermaid
flowchart TD
    REQ["Requisição HTTP"] --> RL
    RL{"Rate Limit<br/>app.UseIpRateLimiting()"}
    RL -->|"Dentro do limite"| EH["ErrorHandlingMiddleware"]
    RL -->|"Acima do limite"| R429["HTTP 429<br/>Too Many Requests"]
    EH --> ROUTE["UseRouting()"]
    ROUTE --> CORS["UseCors() (Dev only)"]
    CORS --> AUTH["UseAuthentication()"]
    AUTH --> AUTHZ["UseAuthorization()"]
    AUTHZ --> CTRL["Controller"]
```

O middleware de rate limiting é registrado **antes de qualquer outro**, garantindo que requisições abusivas sejam rejeitadas sem consumir recursos de autenticação ou banco de dados.

### Configuração de IP Real

O header `RealIpHeader: X-Real-IP` é configurado para que o rate limiting utilize o IP real do cliente quando a API está atrás do Nginx:

```json
"IpRateLimiting": {
  "RealIpHeader": "X-Real-IP",
  "EnableEndpointRateLimiting": true,
  "StackBlockedRequests": false,
  "HttpStatusCode": 429
}
```

O Nginx propaga o IP do cliente para a API via `proxy_set_header X-Real-IP $remote_addr`.

Como a API confia nesse header, um cliente com acesso direto a ela poderia forjá-lo e burlar o limite. Por isso, o Docker Compose publica a porta 8080 apenas em `127.0.0.1`, e o acesso externo passa sempre pelo Nginx, que sobrescreve o header.

---

## Consequências

**Positivas:**

- Proteção direta contra ataques de força bruta nos endpoints de autenticação
- Configuração externalizada em `appsettings.json`, limites ajustáveis sem recompilar ou reimplantar a API
- Regras independentes por endpoint permitem política mais restrita em autenticação e mais permissiva nos demais endpoints
- O middleware rejeita requisições abusivas antes de qualquer processamento custoso (banco de dados, hashing de senha)

**Negativas:**

- Os contadores de rate limiting são mantidos em `MemoryCache` por instância da API . Em cenário de múltiplas instâncias (escala horizontal), cada instância tem seu próprio contador independente, efetivamente multiplicando o limite pelo número de instâncias
- Para produção com múltiplas réplicas, os contadores precisariam ser centralizados em Redis (`IDistributedCache`). Débito técnico DT-004
- Clientes legítimos atrás de NAT corporativo ou VPN compartilham o mesmo IP e podem ser bloqueados por atividade de outros usuários no mesmo egress point

---

## Alternativas Consideradas

| Alternativa | Motivo da rejeição |
|---|---|
| Rate limiting no Nginx | Configuração mais simples para casos básicos, mas não oferece regras por endpoint com a mesma granularidade. Logs de bloqueio menos integrados com a API |
| ASP.NET Core Rate Limiting nativo (.NET 7+) | Indisponível quando a decisão foi tomada (projeto em .NET Core 3.1). Com a migração para .NET 10, passa a ser uma opção viável |
| Sem rate limiting | Inaceitável. Expõe endpoints de autenticação a força bruta sem nenhuma proteção |

---

*ADR-009 última revisão em 2026-12-13*
