using System;
using System.Threading.Tasks;
using TaskManager.Application.DTOs;

namespace TaskManager.Application.Interfaces
{
    public interface ITaskService
    {
        Task<PagedResult<TaskDto>> GetAllAsync(int page, int pageSize, int? status = null);
        Task<TaskDto> GetByIdAsync(Guid id);
        Task<TaskDto> CreateAsync(CreateTaskDto dto, Guid createdByUserId);
        Task<TaskDto> UpdateAsync(Guid id, UpdateTaskDto dto);
        Task<TaskDto> UpdateStatusAsync(Guid id, UpdateTaskStatusDto dto);
        Task<bool> DeleteAsync(Guid id);
    }
}
