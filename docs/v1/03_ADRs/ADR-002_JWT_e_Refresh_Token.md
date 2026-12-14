# ADR-002 — JWT de Curta Duração com Refresh Token Rotativo

**Status:** Aceito<br/>
**Data:** 2026-05<br/>
**Autora:** Lais Costa

---

## Contexto

O sistema precisa de autenticação para uma SPA sem estado de sessão no servidor.<br/>
A decisão original usava JWT com validade de 8 horas e sem refresh token, o que apresentava os seguintes problemas:

- Tokens com longa validade são um risco de segurança, se interceptados, são válidos por horas sem possibilidade de revogação
- Não havia mecanismo para encerrar sessões no servidor (logout "lógico" apenas no cliente)
- Credenciais comprometidas não podiam ser invalidadas antes do vencimento natural do token

---

## Decisão

O sistema foi evoluído para uma estratégia de **JWT de curta duração (15 minutos) combinado com Refresh Token rotativo**:

```mermaid
sequenceDiagram
    participant FE as Frontend
    participant BE as Backend
    participant DB as PostgreSQL

    Note over FE,BE: Login / Registro
    FE->>BE: POST /api/auth/login
    BE-->>FE: {token (15 min), refreshToken (7d / 15min inativ.)}

    Note over FE,BE: Uso normal da API
    FE->>BE: GET /api/tasks [Bearer token]
    BE-->>FE: 200 OK

    Note over FE,BE: Token expira (após 15 min)
    FE->>BE: POST /api/auth/refresh {refreshToken}
    BE->>DB: Revoga token antigo, gera novo par
    BE-->>FE: {novoToken, novoRefreshToken}

    Note over FE,BE: Logout
    FE->>BE: POST /api/auth/revoke {refreshToken}
    BE->>DB: SET is_revoked = true
    BE-->>FE: 204 No Content
```

### Especificações do Access Token (JWT)

| Parâmetro | Valor |
|---|---|
| Algoritmo | HMAC-SHA256 (HS256) |
| Validade | 15 minutos |
| Claims | `NameIdentifier` (userId UUID), `Name` (username) |
| ClockSkew | Zero (sem tolerância de relógio) |
| Validações ativas | Issuer, Audience, Assinatura, Expiração |

### Especificações do Refresh Token

| Parâmetro | Valor |
|---|---|
| Geração | 64 bytes via `RandomNumberGenerator.Fill` (CSPRNG) |
| Formato | Base64 URL-safe, 512 caracteres máximos |
| Validade absoluta | 7 dias a partir da criação |
| Expiração por inatividade | 15 minutos sem uso |
| Rotação | Obrigatória. O token antigo é revogado imediatamente ao ser usado, por um `UPDATE` condicional que aceita um único vencedor em usos simultâneos |
| Persistência | Tabela `refresh_tokens` no PostgreSQL, apenas como hash SHA-256 (desde 2026-12) |

### Regras de Validação do Refresh Token

Um refresh token é aceito somente quando **todas** as condições abaixo forem verdadeiras:

1. Existe no banco de dados
2. `is_revoked = false`
3. `NOW() <= expires_at` (não expirou)
4. `NOW() <= last_used_at + 15 minutos` (não ficou inativo)

---

## Consequências

**Positivas:**

- Janela de exposição de um token comprometido limitada a 15 minutos
- Sessões de longa duração (dias) sem exigir novo login, via refresh token
- Logout: revogação do refresh token garante que novos access tokens não possam ser emitidos
- Rotação obrigatória detecta reutilização de token antigo (possível sinal de comprometimento)
- Backend permanece stateless em relação ao access token, validado em memória sem consulta ao banco

**Negativas:**

- O refresh token introduz estado no servidor (tabela no banco de dados), tornando o sistema parcialmente stateful
- A tabela `refresh_tokens` cresce ao longo do tempo, registros expirados e revogados precisam de limpeza periódica (débito técnico DT-003)
- O frontend precisa implementar lógica de renovação automática do token antes de cada requisição ou no interceptor de erro 401

---

## Alternativas Consideradas

| Alternativa | Motivo da rejeição |
|---|---|
| JWT de longa duração (8h) sem refresh | Janela de comprometimento grande, sem mecanismo de revogação |
| Sessões de servidor (cookie + session store) | Quebra o requisito de statelessness horizontal, exigiria Redis para sessões |
| OAuth 2.0 / OpenID Connect externo | Complexidade desnecessária para um sistema sem necessidade de federação de identidade |
| JWT com lista de bloqueados no Redis | Volta a exigir comunicação com o servidor a cada ação, sendo melhor usar atualizações rápidas e de curta duração |

---

*ADR-002 última revisão em 2026-12-13*
