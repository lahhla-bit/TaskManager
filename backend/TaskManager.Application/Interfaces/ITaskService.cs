using System;
using System.Threading.Tasks;
using TaskManager.Application.DTOs;

namespace TaskManager.Application.Interfaces
{
    public interface ITaskService
    {
        Task<PagedResult<TaskDto>> GetAllAsync(int page, int pageSize, Guid currentUserId, int? status = null);
        Task<TaskDto> GetByIdAsync(Guid id, Guid currentUserId);
        Task<TaskDto> CreateAsync(CreateTaskDto dto, Guid createdByUserId);
        Task<TaskDto> UpdateAsync(Guid id, UpdateTaskDto dto, Guid currentUserId);
        Task<TaskDto> UpdateStatusAsync(Guid id, UpdateTaskStatusDto dto, Guid currentUserId);
        Task<bool> DeleteAsync(Guid id, Guid currentUserId);
    }
}
