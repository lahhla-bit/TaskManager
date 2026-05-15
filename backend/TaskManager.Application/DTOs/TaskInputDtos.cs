using System.ComponentModel.DataAnnotations;

namespace TaskManager.Application.DTOs
{
    /// <summary>Dados para criação de uma nova tarefa.</summary>
    public class CreateTaskDto
    {
        /// <summary>Título da tarefa. Obrigatório. Máximo de 200 caracteres.</summary>
        /// <example>Gerar relatório para auditoria.</example>
        [Required(ErrorMessage = "Title is required")]
        [MaxLength(200, ErrorMessage = "Title cannot exceed 200 characters")]
        public string Title { get; set; } = string.Empty;

        /// <summary>Descrição detalhada da tarefa. Opcional. Máximo de 1000 caracteres.</summary>
        /// <example>Verificar se todos os endpoints estão documentados no Swagger com exemplos em português.</example>
        [MaxLength(1000, ErrorMessage = "Description cannot exceed 1000 characters")]
        public string Description { get; set; }
    }

    /// <summary>Dados para atualização completa de uma tarefa existente.</summary>
    public class UpdateTaskDto
    {
        /// <summary>Novo título da tarefa. Obrigatório. Máximo de 200 caracteres.</summary>
        /// <example>Gerar relatório para auditoria. (concluído)</example>
        [Required(ErrorMessage = "Title is required")]
        [MaxLength(200, ErrorMessage = "Title cannot exceed 200 characters")]
        public string Title { get; set; } = string.Empty;

        /// <summary>Nova descrição da tarefa. Opcional. Máximo de 1000 caracteres.</summary>
        /// <example>Relatório para auditoria gerado e revisado.</example>
        [MaxLength(1000, ErrorMessage = "Description cannot exceed 1000 characters")]
        public string Description { get; set; }

        /// <summary>
        /// Novo status da tarefa.
        /// <list type="bullet">
        ///   <item><description><b>0</b> — Novo</description></item>
        ///   <item><description><b>1</b> — Em Andamento</description></item>
        ///   <item><description><b>2</b> — Finalizado</description></item>
        /// </list>
        /// </summary>
        /// <example>2</example>
        [Required(ErrorMessage = "Status is required")]
        [Range(0, 2, ErrorMessage = "Status must be 0 (New), 1 (InProgress) or 2 (Done)")]
        public int Status { get; set; }
    }

    /// <summary>Dados para atualização isolada do status de uma tarefa.</summary>
    public class UpdateTaskStatusDto
    {
        /// <summary>
        /// Novo status da tarefa.
        /// <list type="bullet">
        ///   <item><description><b>0</b> — Novo</description></item>
        ///   <item><description><b>1</b> — Em Andamento</description></item>
        ///   <item><description><b>2</b> — Finalizado</description></item>
        /// </list>
        /// </summary>
        /// <example>1</example>
        [Required(ErrorMessage = "Status is required")]
        [Range(0, 2, ErrorMessage = "Status must be 0 (New), 1 (InProgress) or 2 (Done)")]
        public int Status { get; set; }
    }
}
