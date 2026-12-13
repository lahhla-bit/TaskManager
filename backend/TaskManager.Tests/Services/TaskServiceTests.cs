using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Moq;
using TaskManager.Application.DTOs;
using TaskManager.Application.Exceptions;
using TaskManager.Application.Interfaces;
using TaskManager.Application.Services;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;
using Xunit;

namespace TaskManager.Tests.Services
{
    public class TaskServiceTests
    {
        private static readonly Guid UserId = Guid.NewGuid();

        private readonly Mock<ITaskRepository> _repositoryMock;
        private readonly Mock<IUserCacheService> _userCacheMock;
        private readonly Mock<ILogger<TaskService>> _loggerMock;
        private readonly TaskService _service;

        public TaskServiceTests()
        {
            _repositoryMock = new Mock<ITaskRepository>();
            _userCacheMock = new Mock<IUserCacheService>();
            _loggerMock = new Mock<ILogger<TaskService>>();
            _service = new TaskService(_repositoryMock.Object, _userCacheMock.Object, _loggerMock.Object);
        }

        // GetAll

        [Fact]
        public async Task GetAllAsync_ShouldReturnPagedResult()
        {
            var tasks = new List<TaskItem>
            {
                CreateTaskItem("Task 1", "Desc 1"),
                CreateTaskItem("Task 2", "Desc 2")
            };

            _repositoryMock
                .Setup(r => r.GetAllAsync(1, 10, null))
                .ReturnsAsync((tasks, 2));

            var result = await _service.GetAllAsync(1, 10, UserId);

            Assert.Equal(2, result.TotalCount);
            Assert.Equal(2, result.Items.Count());
            Assert.Equal(1, result.Page);
            Assert.Equal(10, result.PageSize);
        }

        [Fact]
        public async Task GetAllAsync_WithStatusFilter_ShouldPassFilterToRepository()
        {
            var tasks = new List<TaskItem> { CreateTaskItem("Task 1") };

            _repositoryMock
                .Setup(r => r.GetAllAsync(1, 10, TaskItemStatus.InProgress))
                .ReturnsAsync((tasks, 1));

            var result = await _service.GetAllAsync(1, 10, UserId, (int)TaskItemStatus.InProgress);

            Assert.Equal(1, result.TotalCount);
            _repositoryMock.Verify(r => r.GetAllAsync(1, 10, TaskItemStatus.InProgress), Times.Once);
        }

        [Fact]
        public async Task GetAllAsync_ShouldNotResolveAuthorsOneByOne()
        {
            var tasks = new List<TaskItem>
            {
                new TaskItem("Task A", null, Guid.NewGuid()),
                new TaskItem("Task B", null, Guid.NewGuid())
            };
            _repositoryMock.Setup(r => r.GetAllAsync(1, 10, null)).ReturnsAsync((tasks, 2));

            await _service.GetAllAsync(1, 10, UserId);

            _userCacheMock.Verify(c => c.GetUsernameByIdAsync(It.IsAny<Guid>()), Times.Never);
        }

        // GetById

        [Fact]
        public async Task GetByIdAsync_WhenTaskExists_ShouldReturnDto()
        {
            var task = CreateTaskItem("My Task", "Description");
            _repositoryMock.Setup(r => r.GetByIdAsync(task.Id)).ReturnsAsync(task);

            var result = await _service.GetByIdAsync(task.Id, UserId);

            Assert.NotNull(result);
            Assert.Equal(task.Id, result.Id);
            Assert.Equal("My Task", result.Title);
        }

        [Fact]
        public async Task GetByIdAsync_WhenTaskNotFound_ShouldReturnNull()
        {
            _repositoryMock.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((TaskItem?)null);

            var result = await _service.GetByIdAsync(Guid.NewGuid(), UserId);

            Assert.Null(result);
        }

        // Create

        [Fact]
        public async Task CreateAsync_ShouldCreateAndReturnDto()
        {
            var dto = new CreateTaskDto { Title = "New Task", Description = "Some description" };
            var createdTask = new TaskItem(dto.Title, dto.Description);

            _repositoryMock
                .Setup(r => r.CreateAsync(It.IsAny<TaskItem>()))
                .ReturnsAsync(createdTask);

            var result = await _service.CreateAsync(dto, Guid.NewGuid());

            Assert.NotNull(result);
            Assert.Equal("New Task", result.Title);
            Assert.Equal("Some description", result.Description);
            Assert.Equal(TaskItemStatus.New.ToString(), result.Status);
            _repositoryMock.Verify(r => r.CreateAsync(It.IsAny<TaskItem>()), Times.Once);
        }

        [Fact]
        public async Task CreateAsync_ShouldSetStatusToNew()
        {
            var dto = new CreateTaskDto { Title = "Task" };
            var task = new TaskItem(dto.Title, null);

            _repositoryMock.Setup(r => r.CreateAsync(It.IsAny<TaskItem>())).ReturnsAsync(task);

            var result = await _service.CreateAsync(dto, Guid.NewGuid());

            Assert.Equal((int)TaskItemStatus.New, result.StatusValue);
        }

        // Update

        [Fact]
        public async Task UpdateAsync_WhenTaskExists_ShouldUpdateAndReturnDto()
        {
            var task = CreateTaskItem("Old Title", "Old Desc");
            var dto = new UpdateTaskDto
            {
                Title = "New Title",
                Description = "New Desc",
                Status = (int)TaskItemStatus.InProgress
            };

            _repositoryMock.Setup(r => r.GetByIdAsync(task.Id)).ReturnsAsync(task);
            _repositoryMock.Setup(r => r.UpdateAsync(It.IsAny<TaskItem>())).ReturnsAsync(task);

            var result = await _service.UpdateAsync(task.Id, dto, UserId);

            Assert.NotNull(result);
            _repositoryMock.Verify(r => r.UpdateAsync(It.IsAny<TaskItem>()), Times.Once);
        }

        [Fact]
        public async Task UpdateAsync_WhenTaskNotFound_ShouldReturnNull()
        {
            _repositoryMock.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((TaskItem?)null);

            var result = await _service.UpdateAsync(Guid.NewGuid(), new UpdateTaskDto
            {
                Title = "x",
                Status = 0
            }, UserId);

            Assert.Null(result);
            _repositoryMock.Verify(r => r.UpdateAsync(It.IsAny<TaskItem>()), Times.Never);
        }

        // UpdateStatus

        [Fact]
        public async Task UpdateStatusAsync_WhenTaskExists_ShouldChangeStatus()
        {
            var task = CreateTaskItem("Task");
            var dto = new UpdateTaskStatusDto { Status = (int)TaskItemStatus.Done };

            _repositoryMock.Setup(r => r.GetByIdAsync(task.Id)).ReturnsAsync(task);
            _repositoryMock.Setup(r => r.UpdateAsync(It.IsAny<TaskItem>())).ReturnsAsync(task);

            var result = await _service.UpdateStatusAsync(task.Id, dto, UserId);

            Assert.NotNull(result);
            _repositoryMock.Verify(r => r.UpdateAsync(It.IsAny<TaskItem>()), Times.Once);
        }

        [Fact]
        public async Task UpdateStatusAsync_WhenTaskNotFound_ShouldReturnNull()
        {
            _repositoryMock.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((TaskItem?)null);

            var result = await _service.UpdateStatusAsync(Guid.NewGuid(), new UpdateTaskStatusDto { Status = 1 }, UserId);

            Assert.Null(result);
        }

        // Delete

        [Fact]
        public async Task DeleteAsync_WhenTaskExists_ShouldReturnTrue()
        {
            var task = CreateTaskItem("Task to delete");
            _repositoryMock.Setup(r => r.GetByIdAsync(task.Id)).ReturnsAsync(task);

            var result = await _service.DeleteAsync(task.Id, UserId);

            Assert.True(result);
            _repositoryMock.Verify(r => r.DeleteAsync(task.Id), Times.Once);
        }

        [Fact]
        public async Task DeleteAsync_WhenTaskNotFound_ShouldReturnFalse()
        {
            _repositoryMock.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((TaskItem?)null);

            var result = await _service.DeleteAsync(Guid.NewGuid(), UserId);

            Assert.False(result);
            _repositoryMock.Verify(r => r.DeleteAsync(It.IsAny<Guid>()), Times.Never);
        }

        [Fact]
        public async Task GetAllAsync_ShouldReturnCorrectPaginationMetadata()
        {
            var tasks = Enumerable.Range(1, 5).Select(i => CreateTaskItem($"Task {i}")).ToList();

            _repositoryMock
                .Setup(r => r.GetAllAsync(2, 5, null))
                .ReturnsAsync((tasks, 12));

            var result = await _service.GetAllAsync(2, 5, UserId);

            Assert.Equal(12, result.TotalCount);
            Assert.Equal(3, result.TotalPages);
            Assert.True(result.HasNextPage);
            Assert.True(result.HasPreviousPage);
        }

        [Fact]
        public async Task UpdateAsync_ShouldPassModifiedTaskToRepository()
        {
            var task = CreateTaskItem("Old Title", "Old Desc");
            TaskItem? capturedTask = null;

            _repositoryMock.Setup(r => r.GetByIdAsync(task.Id)).ReturnsAsync(task);
            _repositoryMock
                .Setup(r => r.UpdateAsync(It.IsAny<TaskItem>()))
                .Callback<TaskItem>(t => capturedTask = t)
                .ReturnsAsync(task);

            await _service.UpdateAsync(task.Id, new UpdateTaskDto
            {
                Title = "New Title",
                Description = "New Desc",
                Status = (int)TaskItemStatus.InProgress
            }, UserId);

            Assert.NotNull(capturedTask);
            Assert.Equal("New Title", capturedTask!.Title);
            Assert.Equal("New Desc", capturedTask.Description);
            Assert.Equal(TaskItemStatus.InProgress, capturedTask.Status);
        }

        // Autorização

        [Fact]
        public async Task Modificar_TarefaDeOutroUsuario_LancaForbiddenSemPersistir()
        {
            var task = new TaskItem("De outro", null, Guid.NewGuid());
            _repositoryMock.Setup(r => r.GetByIdAsync(task.Id)).ReturnsAsync(task);

            await Assert.ThrowsAsync<ForbiddenAccessException>(() =>
                _service.UpdateAsync(task.Id, new UpdateTaskDto { Title = "x" }, UserId));
            await Assert.ThrowsAsync<ForbiddenAccessException>(() =>
                _service.UpdateStatusAsync(task.Id, new UpdateTaskStatusDto { Status = 1 }, UserId));
            await Assert.ThrowsAsync<ForbiddenAccessException>(() =>
                _service.DeleteAsync(task.Id, UserId));

            Assert.Equal("De outro", task.Title);
            _repositoryMock.Verify(r => r.UpdateAsync(It.IsAny<TaskItem>()), Times.Never);
            _repositoryMock.Verify(r => r.DeleteAsync(It.IsAny<Guid>()), Times.Never);
        }

        [Fact]
        public async Task DeleteAsync_TarefaSemCriador_PermiteQualquerUsuario()
        {
            var task = new TaskItem("Legada", null);
            _repositoryMock.Setup(r => r.GetByIdAsync(task.Id)).ReturnsAsync(task);

            Assert.True(await _service.DeleteAsync(task.Id, UserId));
        }

        // Helpers

        private static TaskItem CreateTaskItem(string title, string? description = null)
            => new TaskItem(title, description, UserId);
    }
}
