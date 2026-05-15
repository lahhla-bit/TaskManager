using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;

namespace TaskManager.Domain.Interfaces
{
    public interface ITaskRepository
    {
        Task<(IEnumerable<TaskItem> Items, int TotalCount)> GetAllAsync(
            int page, int pageSize, TaskItemStatus? status = null);

        Task<TaskItem> GetByIdAsync(Guid id);
        Task<TaskItem> CreateAsync(TaskItem task);
        Task<TaskItem> UpdateAsync(TaskItem task);
        Task DeleteAsync(Guid id);
    }
}
