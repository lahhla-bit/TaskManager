using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using TaskManager.Application.DTOs;
using TaskManager.Application.Exceptions;
using TaskManager.Application.Interfaces;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;

namespace TaskManager.Application.Services
{
    public class TaskService : ITaskService
    {
        private readonly ITaskRepository _taskRepository;
        private readonly IUserCacheService _userCache;
        private readonly ILogger<TaskService> _logger;

        public TaskService(
            ITaskRepository taskRepository,
            IUserCacheService userCache,
            ILogger<TaskService> logger)
        {
            _taskRepository = taskRepository;
            _userCache = userCache;
            _logger = logger;
        }

        public async Task<PagedResult<TaskDto>> GetAllAsync(int page, int pageSize, Guid currentUserId, int? status = null)
        {
            _logger.LogInformation(
                "Fetching tasks - Page: {Page}, PageSize: {PageSize}, Status: {Status}",
                page, pageSize, status);

            TaskItemStatus? statusEnum = status.HasValue ? (TaskItemStatus)status.Value : (TaskItemStatus?)null;
            var (items, totalCount) = await _taskRepository.GetAllAsync(page, pageSize, statusEnum);

            // O autor já vem no JOIN do repositório: resolver um a um aqui faria N+1
            // e, em paralelo, usaria o mesmo DbContext de forma concorrente.
            var dtos = items.Select(t => MapToDto(t, t.CreatedBy?.Username, currentUserId)).ToList();

            return new PagedResult<TaskDto>
            {
                Items = dtos,
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize
            };
        }

        public async Task<TaskDto> GetByIdAsync(Guid id, Guid currentUserId)
        {
            _logger.LogInformation("Fetching task by id: {Id}", id);
            var task = await _taskRepository.GetByIdAsync(id);
            return task != null ? await MapToDtoAsync(task, currentUserId) : null;
        }

        public async Task<TaskDto> CreateAsync(CreateTaskDto dto, Guid createdByUserId)
        {
            _logger.LogInformation("Creating task: {Title}", dto.Title);
            var task = new TaskItem(dto.Title, dto.Description, createdByUserId);
            var created = await _taskRepository.CreateAsync(task);
            _logger.LogInformation("Task created with id: {Id}", created.Id);
            return await MapToDtoAsync(created, createdByUserId);
        }

        public async Task<TaskDto> UpdateAsync(Guid id, UpdateTaskDto dto, Guid currentUserId)
        {
            _logger.LogInformation("Updating task: {Id}", id);
            var task = await _taskRepository.GetByIdAsync(id);

            if (task is null)
            {
                _logger.LogWarning("Task not found for update: {Id}", id);
                return null;
            }

            EnsureCanModify(task, currentUserId);

            task.UpdateDetails(dto.Title, dto.Description);
            task.ChangeStatus((TaskItemStatus)dto.Status);

            var updated = await _taskRepository.UpdateAsync(task);
            return await MapToDtoAsync(updated, currentUserId);
        }

        public async Task<TaskDto> UpdateStatusAsync(Guid id, UpdateTaskStatusDto dto, Guid currentUserId)
        {
            _logger.LogInformation("Updating status of task {Id} to {Status}", id, dto.Status);
            var task = await _taskRepository.GetByIdAsync(id);

            if (task is null)
            {
                _logger.LogWarning("Task not found for status update: {Id}", id);
                return null;
            }

            EnsureCanModify(task, currentUserId);

            task.ChangeStatus((TaskItemStatus)dto.Status);
            var updated = await _taskRepository.UpdateAsync(task);
            return await MapToDtoAsync(updated, currentUserId);
        }

        public async Task<bool> DeleteAsync(Guid id, Guid currentUserId)
        {
            _logger.LogInformation("Deleting task: {Id}", id);
            var task = await _taskRepository.GetByIdAsync(id);

            if (task is null)
            {
                _logger.LogWarning("Task not found for deletion: {Id}", id);
                return false;
            }

            EnsureCanModify(task, currentUserId);

            await _taskRepository.DeleteAsync(id);
            return true;
        }

        private static void EnsureCanModify(TaskItem task, Guid currentUserId)
        {
            if (!task.CanBeModifiedBy(currentUserId))
                throw new ForbiddenAccessException("Apenas quem criou a tarefa pode alterá-la ou excluí-la");
        }

        private async Task<TaskDto> MapToDtoAsync(TaskItem task, Guid currentUserId)
        {
            string username = null;
            if (task.CreatedByUserId.HasValue)
                username = await _userCache.GetUsernameByIdAsync(task.CreatedByUserId.Value);

            return MapToDto(task, username, currentUserId);
        }

        private static TaskDto MapToDto(TaskItem task, string username, Guid currentUserId) =>
            new TaskDto
            {
                Id = task.Id,
                Title = task.Title,
                Description = task.Description,
                Status = task.Status.ToString(),
                StatusValue = (int)task.Status,
                CreatedAt = task.CreatedAt,
                UpdatedAt = task.UpdatedAt,
                CreatedByUsername = username,
                CanEdit = task.CanBeModifiedBy(currentUserId)
            };
    }
}