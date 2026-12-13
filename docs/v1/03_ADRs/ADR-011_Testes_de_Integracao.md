# ADR-011 — Testes de Integração com WebApplicationFactory e .NET 10

**Status:** Aceito<br/>
**Data:** 2026-05<br/>
**Autora:** Lais Costa

---

## Contexto

Os testes unitários com Moq validam as regras de negócio dos serviços em isolamento, mas não garantem que os endpoints HTTP respondem corretamente de ponta a ponta, desde o recebimento da requisição, passando pelo middleware de autenticação, até a persistência no banco e o retorno da resposta.

Bugs que surgem na integração entre camadas (como erros de serialização JSON, validação de DTO incorreta ou problema no pipeline de middleware) só são detectados por testes que exercitem o fluxo completo.

---

## Decisão

Um projeto dedicado de testes de integração foi criado: **`TaskManager.IntegrationTests`**, com as seguintes características:

### Target Framework: .NET 10

O projeto usa `net10.0`, o mesmo framework da API desde a migração descrita no ADR-008.

### WebApplicationFactory

```mermaid
graph TD
    TF["TaskManagerFactory<br/>WebApplicationFactory&lt;Startup&gt;"] --> HOST
    subgraph HOST["Servidor de Teste em Memória"]
        EF["EF Core InMemory<br/>(substitui PostgreSQL)"]
        RL["Rate Limiting<br/>desativado nos testes"]
        JWT["JWT com chave fixa<br/>de teste"]
        REDIS["IDistributedCache<br/>MemoryCache (substitui Redis)"]
        APP["Pipeline ASP.NET Core<br/>completo (middlewares, roteamento, auth)"]
    end
    TF --> CLIENT["HttpClient de Teste"]
    CLIENT --> TC["Testes de Integração"]
```

**Substituições no ambiente de teste:**

| Dependência real | Substituição em teste | Razão |
|---|---|---|
| PostgreSQL (EF Core Npgsql) | EF Core InMemory | Sem necessidade de banco externo. Isolamento por execução |
| Redis (StackExchange.Redis) | `MemoryDistributedCache` | `IDistributedCache` é resolvido pelo container DI sem configuração extra |
| Chave JWT de produção | Chave fixa hardcoded no factory | Permitir geração de tokens válidos nos testes sem secrets externos |
| Rate limiting real | Desativado | Evitar que testes rápidos sejam bloqueados por limite de requisições |

### Cobertura dos testes

**`AuthIntegrationTests`:**
- Registro de novo usuário retorna 201 com par de tokens
- Registro com username duplicado retorna 409
- Login com credenciais válidas retorna 200
- Login com senha incorreta retorna 401
- Login com usuário inexistente responde igual a senha errada (401)

**`RefreshTokenIntegrationTests`:**
- Refresh com token válido retorna 200 com novo par de tokens (rotação verificada)
- Uso do token antigo após rotação retorna 401
- Revogação de token retorna 204
- Refresh com token revogado retorna 401
- Refresh com token inválido retorna 401

**`TasksIntegrationTests`:**
- Listagem paginada retorna 200 com estrutura correta
- Filtro por status retorna apenas tarefas do status solicitado
- Criação de tarefa retorna 201 com dados corretos
- Atualização de status via PATCH retorna 200
- Deleção retorna 204
- Acesso sem autenticação retorna 401

### Estratégia de isolamento: coleção única

Todos os testes de integração compartilham **uma única instância** de `WebApplicationFactory` via `[CollectionDefinition("IntegrationTests")]` e `ICollectionFixture<TaskManagerFactory>`:

```csharp
[CollectionDefinition("IntegrationTests")]
public class IntegrationTestsCollection : ICollectionFixture<TaskManagerFactory>
{
}
```

**Motivo original:** quando múltiplas instâncias de `WebApplicationFactory` hospedavam simultaneamente a API .NET 3.1 em um processo .NET 10, ocorria um conflito de `PipeWriter` no Kestrel que causava falhas de teste não-determinísticas. Com a API em .NET 10 essa incompatibilidade de versões deixou de existir, mas a coleção foi mantida: ela garante execução sequencial entre as classes de teste, compartilhando o servidor de teste.

---

## Consequências

**Positivas:**

- Testes exercitam o pipeline HTTP completo: middleware de rate limiting (desativado nos testes), autenticação JWT, controllers, serviços e repositórios
- Bugs de serialização, validação de DTO e integração entre camadas são detectados sem necessidade de executar o sistema completo
- Sem dependência de infraestrutura externa, os testes rodam no CI sem banco de dados ou Redis reais
- A coleção única evita subir um servidor de teste por classe

**Negativas:**

- O EF Core InMemory não é um banco relacional, não aplica restrições de FK, unicidade ou comportamentos `ON DELETE`. Bugs relacionados a essas features do PostgreSQL não são detectados
- A execução sequencial (coleção única) torna os testes de integração mais lentos que se rodassem em paralelo

---

## Alternativas Consideradas

| Alternativa | Motivo da rejeição |
|---|---|
| Testes de integração com PostgreSQL real via `Testcontainers` | Detectaria bugs de FK e comportamentos reais do banco; exige Docker no CI e aumenta significativamente o tempo de execução |
| Apenas testes unitários com Moq | Não detecta problemas de integração entre camadas, serialização e pipeline de middleware |
| Testcontainers com PostgreSQL + Redis | Ideal para cobertura máxima; considerado como evolução futura quando o CI tiver capacidade de executar Docker |

---

*ADR-011 última revisão em 2026-12-13*
