# ADR-006 — Associação Parcial entre Tarefa e Usuário

**Status:** Implementado em 2026-12. Leitura compartilhada, escrita restrita ao criador<br/>
**Data:** 2026-05<br/>
**Autora:** Lais Costa

> **Atualização (2026-12):** PUT, PATCH e DELETE em `/api/tasks/{id}` agora exigem que o usuário autenticado seja o criador da tarefa. Caso contrário, a API responde 403.
>
> - A regra fica na entidade (`TaskItem.CanBeModifiedBy`) e é aplicada no `TaskService`.
> - A resposta é 403, e não 404, porque a tarefa é visível para todos no board e não há existência a esconder.
> - A leitura continua compartilhada: o board é de equipe.
> - Tarefas sem criador continuam alteráveis por qualquer usuário autenticado, pois do contrário ninguém poderia geri-las.
>
> O texto abaixo registra a análise original, de 2026-05.

---

## Contexto

Na versão inicial do sistema, a tabela `tasks` não possuía nenhuma referência ao usuário. Qualquer usuário autenticado podia ver, editar e excluir todas as tarefas de todos os outros usuários, comportamento adequado para um MVP de uso pessoal único, mas inaceitável para controle de permissões.

O débito técnico foi identificado e uma primeira evolução foi implementada: a adição da coluna `created_by_user_id` com FK para a tabela `users`. No entanto, a implementação foi realizada de forma incremental.

---

## Decisão

### O que foi implementado

A migration `20260519100000_AddCreatedByToTask` adicionou a coluna `created_by_user_id` à tabela `tasks`:

```sql
ALTER TABLE tasks ADD COLUMN created_by_user_id UUID NULL;

ALTER TABLE tasks
    ADD CONSTRAINT FK_tasks_users_created_by_user_id
    FOREIGN KEY (created_by_user_id) REFERENCES users(id)
    ON DELETE SET NULL;

CREATE INDEX IX_tasks_created_by_user_id ON tasks (created_by_user_id);
```

A entidade `TaskItem` foi atualizada com a propriedade `CreatedByUserId` e o relacionamento `CreatedBy` (navigation property para `User`).<br/>
O `TasksController.Create` extrai o `userId` do claim JWT e passa para `TaskService.CreateAsync`, que armazena em `created_by_user_id`.<br/>
O `TaskDto` expõe o campo `createdByUsername`, preenchido via `UserCacheService` (Redis → PostgreSQL).

### O que NÃO foi implementado

O filtro de tarefas por usuário autenticado **não foi aplicado**.<br/>
O endpoint `GET /api/tasks` continua retornando todas as tarefas de todos os usuários, sem filtro por `created_by_user_id`.

### Estado atual do modelo

```mermaid
erDiagram
    users {
        uuid id PK
        varchar username UK
    }

    tasks {
        uuid id PK
        varchar title
        int status
        uuid created_by_user_id FK "nullable — rastreia criador"
    }

    users ||--o{ tasks : "criou (para rastreamento)"
```

O relacionamento existe para **fins de auditoria e exibição** (quem criou cada tarefa), mas não para controle de acesso.

---

## Consequências

**Positivas:**

- A coluna `created_by_user_id` estabelece a base necessária para implementar isolamento por usuário no futuro sem alterar a estrutura da tabela
- O campo `createdByUsername` no `TaskDto` oferece rastreabilidade visual de quem criou cada tarefa
- O comportamento `ON DELETE SET NULL` garante que tarefas não sejam excluídas em cascata quando o usuário é removido

**Negativas:**

- Qualquer usuário autenticado ainda pode ver, editar e excluir tarefas de outros usuários. Risco de privacidade em ambientes que precisão controlar visualização de tasks
- O sistema não garante isolamento de dados por usuário

---

## Ação Futura

Para implementar isolamento completo, a mudança necessária é mínima e cirúrgica:

1. **No repositório** (`TaskRepository.GetAllAsync`): adicionar `WHERE created_by_user_id = @userId` na query
2. **No serviço** (`TaskService.GetAllAsync`): receber e repassar o `userId` do usuário autenticado
3. **No controller** (`TasksController.GetAll`): extrair o `userId` do claim JWT e passar ao serviço
4. **Regras de autorização**: verificar `created_by_user_id == userId` nas operações de UPDATE, PATCH e DELETE para evitar modificação de tarefas alheias

Enquanto esta evolução não é implementada, o sistema deve ser usado em contextos onde todos os usuários cadastrados têm confiança mútua (equipe fechada ou uso pessoal único).

---

*ADR-006 última revisão em 2026-12-13*
