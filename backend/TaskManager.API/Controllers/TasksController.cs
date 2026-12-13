using System;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using TaskManager.Application.DTOs;
using TaskManager.Application.Interfaces;

namespace TaskManager.API.Controllers
{
    /// <summary>
    /// Gerenciamento de tarefas do usuário autenticado.
    /// </summary>
    /// <remarks>
    /// Todos os endpoints desta seção exigem autenticação via token JWT.
    /// Obtenha o token em <c>/api/auth/login</c> e informe-o no botão <b>Authorize</b>.
    /// </remarks>
    [ApiController]
    [Authorize]
    [Route("api/[controller]")]
    public class TasksController : ControllerBase
    {
        private readonly ITaskService _taskService;
        private readonly ILogger<TasksController> _logger;

        public TasksController(ITaskService taskService, ILogger<TasksController> logger)
        {
            _taskService = taskService;
            _logger = logger;
        }

        private Guid CurrentUserId =>
            Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
                ? id
                : throw new UnauthorizedAccessException();

        /// <summary>Listar tarefas</summary>
        /// <remarks>
        /// Retorna as tarefas de todos os usuários de forma paginada. O campo <c>canEdit</c> indica quais o usuário autenticado pode alterar.
        /// Use o parâmetro <c>status</c> para filtrar por estado:
        ///
        /// Valor | Significado
        ///  0    = Novo
        ///  1    = Em Andamento
        ///  2    = Finalizado
        ///
        /// Omita <c>status</c> para retornar tarefas de todos os estados.
        /// </remarks>
        /// <param name="page">Número da página (mínimo: 1). Padrão: 1.</param>
        /// <param name="pageSize">Itens por página (entre 1 e 100). Padrão: 20.</param>
        /// <param name="status">Filtra pelo status da tarefa: 0 = Novo, 1 = Em Andamento, 2 = Finalizado. Omita para trazer todos.</param>
        /// <response code="200">Lista paginada de tarefas retornada com sucesso.</response>
        /// <response code="401">Token JWT ausente ou inválido.</response>
        [HttpGet]
        [ProducesResponseType(typeof(PagedResult<TaskDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> GetAll(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            [FromQuery] int? status = null)
        {
            if (page < 1) page = 1;
            if (pageSize < 1 || pageSize > 100) pageSize = 20;

            var result = await _taskService.GetAllAsync(page, pageSize, CurrentUserId, status);
            return Ok(result);
        }

        /// <summary>Buscar tarefa por ID</summary>
        /// <remarks>
        /// Retorna todos os dados de uma tarefa específica a partir do seu identificador único (UUID).
        /// </remarks>
        /// <param name="id">Identificador único da tarefa (UUID v4).</param>
        /// <response code="200">Tarefa encontrada e retornada com sucesso.</response>
        /// <response code="401">Token JWT ausente ou inválido.</response>
        /// <response code="404">Nenhuma tarefa encontrada com o ID informado.</response>
        [HttpGet("{id:guid}")]
        [ProducesResponseType(typeof(TaskDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetById([FromRoute] Guid id)
        {
            var task = await _taskService.GetByIdAsync(id, CurrentUserId);

            if (task == null)
                return NotFound(new { error = "Tarefa não encontrada" });

            return Ok(task);
        }

        /// <summary>Criar tarefa</summary>
        /// <remarks>
        /// Cria uma nova tarefa para o usuário autenticado.
        /// A tarefa é criada sempre com status <b>Novo (0)</b>.
        /// Para definir outro status na criação, use o endpoint de atualização logo em seguida.
        /// </remarks>
        /// <param name="dto">Dados da nova tarefa.</param>
        /// <response code="201">Tarefa criada com sucesso. O header <c>Location</c> aponta para o novo recurso.</response>
        /// <response code="400">Dados inválidos (ex.: título ausente ou acima de 200 caracteres).</response>
        /// <response code="401">Token JWT ausente ou inválido.</response>
        [HttpPost]
        [ProducesResponseType(typeof(TaskDto), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> Create([FromBody] CreateTaskDto dto)
        {
            var created = await _taskService.CreateAsync(dto, CurrentUserId);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }

        /// <summary>Atualizar tarefa</summary>
        /// <remarks>
        /// Substitui por completo o título, a descrição e o status de uma tarefa existente.
        /// Todos os campos do corpo são obrigatórios — para alterar apenas o status, prefira o endpoint <c>PATCH /{id}/status</c>.
        /// </remarks>
        /// <param name="id">Identificador único da tarefa (UUID v4).</param>
        /// <param name="dto">Novos dados da tarefa.</param>
        /// <response code="200">Tarefa atualizada com sucesso.</response>
        /// <response code="400">Dados inválidos (ex.: título ausente ou status fora do intervalo 0–2).</response>
        /// <response code="401">Token JWT ausente ou inválido.</response>
        /// <response code="403">A tarefa foi criada por outro usuário.</response>
        /// <response code="404">Nenhuma tarefa encontrada com o ID informado.</response>
        [HttpPut("{id:guid}")]
        [ProducesResponseType(typeof(TaskDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Update([FromRoute] Guid id, [FromBody] UpdateTaskDto dto)
        {
            var updated = await _taskService.UpdateAsync(id, dto, CurrentUserId);

            if (updated == null)
                return NotFound(new { error = "Tarefa não encontrada" });

            return Ok(updated);
        }

        /// <summary>Atualizar status da tarefa</summary>
        /// <remarks>
        /// Altera apenas o status de uma tarefa sem modificar título ou descrição.
        /// Este endpoint é utilizado internamente pelo quadro Kanban ao arrastar um card entre colunas.
        ///
        /// Valor | Significado
        ///  0    = Novo
        ///  1    = Em Andamento
        ///  2    = Finalizado
        /// </remarks>
        /// <param name="id">Identificador único da tarefa (UUID v4).</param>
        /// <param name="dto">Novo status da tarefa.</param>
        /// <response code="200">Status atualizado com sucesso.</response>
        /// <response code="400">Valor de status inválido (deve ser 0, 1 ou 2).</response>
        /// <response code="401">Token JWT ausente ou inválido.</response>
        /// <response code="403">A tarefa foi criada por outro usuário.</response>
        /// <response code="404">Nenhuma tarefa encontrada com o ID informado.</response>
        [HttpPatch("{id:guid}/status")]
        [ProducesResponseType(typeof(TaskDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> UpdateStatus([FromRoute] Guid id, [FromBody] UpdateTaskStatusDto dto)
        {
            var updated = await _taskService.UpdateStatusAsync(id, dto, CurrentUserId);

            if (updated == null)
                return NotFound(new { error = "Tarefa não encontrada" });

            return Ok(updated);
        }

        /// <summary>Excluir tarefa</summary>
        /// <remarks>
        /// Remove permanentemente a tarefa. Esta operação não pode ser desfeita.
        /// </remarks>
        /// <param name="id">Identificador único da tarefa (UUID v4).</param>
        /// <response code="204">Tarefa excluída com sucesso. Nenhum conteúdo retornado.</response>
        /// <response code="401">Token JWT ausente ou inválido.</response>
        /// <response code="403">A tarefa foi criada por outro usuário.</response>
        /// <response code="404">Nenhuma tarefa encontrada com o ID informado.</response>
        [HttpDelete("{id:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Delete([FromRoute] Guid id)
        {
            var deleted = await _taskService.DeleteAsync(id, CurrentUserId);

            if (!deleted)
                return NotFound(new { error = "Tarefa não encontrada" });

            return NoContent();
        }

        // [HttpGet("test-error")]
        // [AllowAnonymous]
        // public IActionResult TestError([FromQuery] string type = "generic")
        // {
        //     throw type switch
        //     {
        //         "argument"    => new ArgumentException("Parâmetro inválido simulado"),
        //         "notfound"    => new KeyNotFoundException("Recurso não encontrado simulado"),
        //         "conflict"    => new InvalidOperationException("Conflito de estado simulado"),
        //         "unauthorized"=> new UnauthorizedAccessException("Acesso negado simulado"),
        //         _             => new Exception("Erro interno simulado")
        //     };
        // }
    }
}
