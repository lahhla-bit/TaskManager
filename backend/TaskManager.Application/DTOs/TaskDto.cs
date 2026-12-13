using System;
using System.Collections.Generic;
using System.Linq;

namespace TaskManager.Application.DTOs
{
    /// <summary>Representação completa de uma tarefa.</summary>
    public class TaskDto
    {
        /// <summary>Identificador único da tarefa (UUID v4).</summary>
        /// <example>3fa85f64-5989-4562-b3fc-2c963f66afa6</example>
        public Guid Id { get; set; }

        /// <summary>Título da tarefa.</summary>
        /// <example>Revisar documentação da API</example>
        public string Title { get; set; } = string.Empty;

        /// <summary>Descrição detalhada da tarefa. Pode ser nula quando não informada.</summary>
        /// <example>Verificar se todos os endpoints estão documentados no Swagger.</example>
        public string Description { get; set; }

        /// <summary>Status atual da tarefa em texto legível.</summary>
        /// <example>Em Andamento</example>
        public string Status { get; set; } = string.Empty;

        /// <summary>Valor numérico do status. 0 = Novo · 1 = Em Andamento · 2 = Finalizado.</summary>
        /// <example>1</example>
        public int StatusValue { get; set; }

        /// <summary>Data e hora de criação da tarefa (UTC).</summary>
        /// <example>2026-05-14T19:00:00Z</example>
        public DateTime CreatedAt { get; set; }

        /// <summary>Data e hora da última atualização (UTC). Nula se a tarefa nunca foi editada.</summary>
        /// <example>2026-05-14T20:30:00Z</example>
        public DateTime? UpdatedAt { get; set; }

        /// <summary>Nome de usuário de quem criou a tarefa. Nulo para tarefas antigas sem vínculo.</summary>
        /// <example>joao.silva</example>
        public string CreatedByUsername { get; set; }

        /// <summary>Indica se o usuário autenticado pode editar, mover ou excluir a tarefa.</summary>
        /// <example>true</example>
        public bool CanEdit { get; set; }
    }

    /// <summary>Resultado paginado de uma consulta.</summary>
    /// <typeparam name="T">Tipo dos itens retornados.</typeparam>
    public class PagedResult<T>
    {
        /// <summary>Lista de itens da página atual.</summary>
        public IEnumerable<T> Items { get; set; } = Enumerable.Empty<T>();

        /// <summary>Total de registros encontrados considerando o filtro aplicado.</summary>
        /// <example>42</example>
        public int TotalCount { get; set; }

        /// <summary>Número da página atual.</summary>
        /// <example>1</example>
        public int Page { get; set; }

        /// <summary>Quantidade máxima de itens por página.</summary>
        /// <example>20</example>
        public int PageSize { get; set; }

        /// <summary>Total de páginas disponíveis.</summary>
        /// <example>3</example>
        public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);

        /// <summary>Indica se existe uma próxima página.</summary>
        /// <example>true</example>
        public bool HasNextPage => Page < TotalPages;

        /// <summary>Indica se existe uma página anterior.</summary>
        /// <example>false</example>
        public bool HasPreviousPage => Page > 1;
    }
}
