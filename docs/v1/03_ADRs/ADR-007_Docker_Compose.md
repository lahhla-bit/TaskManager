# ADR-007 — Docker Compose para Orquestração de Contêineres

**Status:** Aceito<br/>
**Data:** 2026-05<br/>
**Autora:** Lais Costa

---

## Contexto

O sistema é composto por cinco serviços interdependentes que precisam ser orquestrados de forma reproduzível:

1. **PostgreSQL** banco de dados relacional
2. **Redis** cache distribuído
3. **db-migrate** init container para migrations
4. **api** backend .NET
5. **frontend** Nginx + SPA React

Esses serviços precisam subir em ordem específica, com verificação de saúde, e serem configuráveis de forma diferente entre os ambientes de desenvolvimento e produção.

---

## Decisão

O sistema utiliza **Docker Compose** com dois arquivos sobrepostos:

- `docker-compose.yml` configuração base (desenvolvimento com valores padrão)
- `docker-compose.prod.yml` sobrescrita de produção (substitui apenas as variáveis sensíveis por referências a secrets)

### Diagrama de Dependências entre Serviços

```mermaid
graph TB
    PG["postgres<br/>healthcheck:<br/>pg_isready"]
    RD["redis<br/>healthcheck:<br/>redis-cli ping"]
    MIG["db-migrate<br/>condition:<br/>service_healthy ← postgres"]
    API["api<br/>condition:<br/>service_completed_successfully ← db-migrate<br/>service_healthy ← redis"]
    FE["frontend<br/>depends_on: api"]

    PG --> MIG
    MIG --> API
    RD --> API
    API --> FE
```

### Ordem de inicialização garantida

1. `postgres` sobe e passa no healthcheck (`pg_isready`)
2. `redis` sobe e passa no healthcheck (`redis-cli ping`)
3. `db-migrate` sobe após `postgres` estar saudável, executa `dotnet ef database update` e encerra com código 0
4. `api` sobe após `db-migrate` concluir com sucesso e `redis` estar saudável
5. `frontend` sobe após `api` estar disponível

### Estratégia de Secrets

| Ambiente | Estratégia |
|---|---|
| Desenvolvimento | Chave JWT obrigatória no arquivo `.env`, não versionado. Senha padrão do banco no `docker-compose.yml`, com a porta restrita a `127.0.0.1` |
| Produção | Valores injetados via variáveis de ambiente do shell do servidor |

O arquivo `docker-compose.prod.yml` nunca contém valores literais de secrets, apenas referências via `${VAR_NAME:?mensagem}`, que interrompem a subida se a variável não estiver definida:

```yaml
api:
  environment:
    Jwt__Key: ${JWT_KEY:?defina JWT_KEY}
    ConnectionStrings__DefaultConnection: "...Password=${DB_PASSWORD:?defina DB_PASSWORD}..."
```

### Volumes e Persistência

| Volume | Tipo | Finalidade |
|---|---|---|
| `postgres_data` | Named volume Docker | Dados do PostgreSQL. Sobrevive a restarts. |
| `./logs → /app/logs` | Bind mount | Logs do Serilog acessíveis no host para monitoramento |

---

## Consequências

**Positivas:**

- Ambiente 100% reproduzível. `docker compose up` inicializa todo o sistema localmente sem configuração manual
- Healthchecks e dependências de serviço garantem ordem de inicialização correta, evitando race conditions
- Secrets de produção nunca são hardcoded nas imagens Docker nem nos arquivos de configuração
- Separação entre `docker-compose.yml` e `docker-compose.prod.yml` mantém o arquivo base limpo e os overrides de produção isolados

**Negativas:**

- Docker Compose não oferece alta disponibilidade, auto-healing avançado ou distribuição de carga entre hosts
- Para produção com mais de um servidor, seria necessário migrar para Kubernetes, AWS ECS ou similar
- O bind mount de logs (`./logs`) cria dependência do diretório do host. Em ambientes gerenciados (ECS, Kubernetes), a estratégia de logging precisaria mudar para envio centralizado

---

## Alternativas Consideradas

| Alternativa | Motivo da rejeição |
|---|---|
| Kubernetes (K8s) | Complexidade operacional desproporcional ao tamanho e à escala atual do projeto |
| AWS ECS / Fargate | Plataforma proprietária; Docker Compose mantém portabilidade entre provedores |
| Docker Swarm | Adequado para cluster simples, mas adoção em declínio. K8s é o padrão de mercado quando escalabilidade for necessária |
| Ansible / scripts shell | Menos reproduzível, não oferece gerenciamento de ciclo de vida de contêineres |

---

*ADR-007 última revisão em 2026-05-19*
