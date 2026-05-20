# ADR-005 — React Context API como Gerenciador de Estado Global

**Status:** Aceito<br/>
**Data:** 2026-05<br/>
**Autora:** Lais Costa

---

## Contexto

O frontend precisa compartilhar dois tipos de estado entre componentes que não estão diretamente relacionados na árvore do React:

1. **Estado de autenticação**: token JWT, refresh token e username do usuário logado, consumido pelo Header, pelo interceptor Axios e pela proteção de rotas
2. **Estado de tarefas**: lista de tarefas, filtros ativos e informações de paginação, consumido pelo Board, pelas colunas Kanban e pelo filtro de status

A escolha da estratégia de gerenciamento de estado afeta a quantidade de dependências, a complexidade do código e a facilidade de manutenção.

---

## Decisão

O gerenciamento de estado foi implementado com **Context API nativa do React**, sem dependência de bibliotecas externas como Redux ou Zustand.

### Estrutura dos Contextos

**AuthContext** estado de autenticação:

```
AuthContext
  ├── token (string)         — JWT de acesso
  ├── refreshToken (string)  — refresh token opaco
  ├── username (string)      — nome do usuário logado
  ├── login(dto)             — faz POST /api/auth/login, armazena tokens
  ├── register(dto)          — faz POST /api/auth/register, armazena tokens
  └── logout()               — revoga refresh token, limpa estado
```

**TaskContext** estado de tarefas:

```
TaskContext
  ├── tasks (TaskDto[])      — lista de tarefas carregadas
  ├── totalCount (int)       — total de tarefas (para paginação)
  ├── page (int)             — página atual
  ├── statusFilter (int?)    — filtro de status ativo
  ├── loadTasks()            — GET /api/tasks paginado
  ├── createTask(dto)        — POST /api/tasks
  ├── updateTask(id, dto)    — PUT /api/tasks/{id}
  ├── updateStatus(id, dto)  — PATCH /api/tasks/{id}/status
  └── deleteTask(id)         — DELETE /api/tasks/{id}
```

### Hooks de consumo

Os contextos são acessados via hooks customizados:
- `useAuth()` retorna o AuthContext
- `useTask()` retorna o TaskContext

### Diagrama de dependência

```mermaid
graph TD
    APP["App.jsx<br/>AuthProvider + TaskProvider"] --> ROUTER

    subgraph ROUTER["React Router v6"]
        LOGIN["/login<br/>LoginPage"]
        BOARD["/<br/>BoardPage (privada)"]
    end

    subgraph CONTEXT["Contextos"]
        AC["AuthContext"]
        TC["TaskContext"]
    end

    BOARD --> TC
    BOARD --> BOARDCOMP["Board.jsx<br/>Column.jsx<br/>TaskCard.jsx"]
    LOGIN --> AC
    HEADER["Header.jsx"] --> AC
    PRIVATE["PrivateRoute"] --> AC
```

---

## Consequências

**Positivas:**

- Zero dependência externa para gerenciamento de estado. Menos código de terceiros para manter e atualizar
- Integração nativa com o modelo de componentes do React, sem necessidade de aprender uma biblioteca adicional
- Para dois contextos de baixa frequência de atualização (autenticação e tarefas), a Context API oferece desempenho adequado

**Negativas:**

- Qualquer alteração no valor do contexto causa re-render em todos os componentes consumidores do contexto, mesmo que o dado relevante para aquele componente não tenha mudado
- A ausência de `useMemo` e `useCallback` nas funções e valores expostos pelos providers pode gerar re-renders desnecessários à medida que o número de consumidores cresce
- Não há ferramentas de debugging comparáveis ao Redux DevTools para inspecionar histórico de mudanças de estado

---

## Alternativas Consideradas

| Alternativa | Motivo da rejeição |
|---|---|
| Redux Toolkit | Curva de aprendizado mais alta, boilerplate significativo para o escopo atual de dois contextos simples |
| Zustand | Solução elegante e leve, mas introduz dependência externa para um problema que a Context API resolve adequadamente |
| Jotai / Recoil | Atomicidade é vantajosa para estados granulares complexos, desnecessária para dois contextos de escopo limitado |

> Caso o número de contextos ou a frequência de atualização aumente significativamente, a migração para Zustand é a evolução recomendada. A API é simples e a migração de Context para Zustand é pouco invasiva.

---

*ADR-005 última revisão em 2026-05-19*
