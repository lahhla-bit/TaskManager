using System;

namespace TaskManager.Domain.Entities
{
    public class TaskItem
    {
        public Guid Id { get; private set; }
        public string Title { get; private set; } = string.Empty;
        public string Description { get; private set; }
        public Enums.TaskItemStatus Status { get; private set; }
        public DateTime CreatedAt { get; private set; }
        public DateTime? UpdatedAt { get; private set; }
        public Guid? CreatedByUserId { get; private set; }
        public User CreatedBy { get; private set; }

        protected TaskItem() { }

        public TaskItem(string title, string description, Guid? createdByUserId = null)
        {
            Id = Guid.NewGuid();
            Title = title;
            Description = description;
            Status = Enums.TaskItemStatus.New;
            CreatedAt = DateTime.UtcNow;
            CreatedByUserId = createdByUserId;
        }

        /// <summary>
        /// Só o criador pode alterar ou excluir a tarefa. Tarefas sem criador (anteriores ao
        /// vínculo, ou cujo usuário foi removido) continuam abertas, senão ninguém poderia geri-las.
        /// </summary>
        public bool CanBeModifiedBy(Guid userId) =>
            CreatedByUserId == null || CreatedByUserId == userId;

        public void UpdateDetails(string title, string description)
        {
            Title = title;
            Description = description;
            UpdatedAt = DateTime.UtcNow;
        }

        public void ChangeStatus(Enums.TaskItemStatus status)
        {
            Status = status;
            UpdatedAt = DateTime.UtcNow;
        }
    }
}
