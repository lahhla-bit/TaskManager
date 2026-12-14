using System;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using TaskManager.Application.DTOs;
using TaskManager.IntegrationTests.Infrastructure;
using Xunit;

namespace TaskManager.IntegrationTests.Tasks
{
    [Xunit.Collection("IntegrationTests")]
    public class TasksIntegrationTests
    {
        private readonly TaskManagerFactory _factory;

        public TasksIntegrationTests(TaskManagerFactory factory) => _factory = factory;

        [Fact]
        public async Task GetAll_Autenticado_Retorna200ComResultadoPaginado()
        {
            var client = _factory.CreateClient();
            var auth = await TestHelpers.RegisterAsync(client, $"list_{Guid.NewGuid():N}");
            client.WithAuth(auth.Token);

            var response = await client.GetAsync("/api/tasks");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var body = await response.ReadJsonAsync<PagedResult<TaskDto>>();
            Assert.NotNull(body.Items);
            Assert.True(body.Page >= 1);
            Assert.True(body.PageSize >= 1);
        }

        [Fact]
        public async Task GetAll_FiltrandoPorStatus_RetornaSomenteTasksComAqueleStatus()
        {
            var client = _factory.CreateClient();
            var auth = await TestHelpers.RegisterAsync(client, $"filter_{Guid.NewGuid():N}");
            client.WithAuth(auth.Token);

            await client.PostJsonAsync("/api/tasks", new { Title = "Novo A", Description = "" });
            await client.PostJsonAsync("/api/tasks", new { Title = "Novo B", Description = "" });
            var inProgressTask = await (await client.PostJsonAsync("/api/tasks", new { Title = "Em Andamento", Description = "" }))
                .ReadJsonAsync<TaskDto>();

            await client.PatchJsonAsync($"/api/tasks/{inProgressTask.Id}/status", new { Status = 1 });

            var response = await client.GetAsync("/api/tasks?status=1");
            var body = await response.ReadJsonAsync<PagedResult<TaskDto>>();

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.All(body.Items, t => Assert.Equal(1, t.StatusValue));
            Assert.Contains(body.Items, t => t.Id == inProgressTask.Id);
        }

        [Fact]
        public async Task GetAll_ComCacheVazioEVariosAutores_RetornaOsNomesDosAutores()
        {
            var client = _factory.CreateClient();
            var usernames = Enumerable.Range(0, 3).Select(_ => $"autor_{Guid.NewGuid():N}").ToList();
            foreach (var username in usernames)
            {
                client.WithAuth((await TestHelpers.RegisterAsync(client, username)).Token);
                await client.PostJsonAsync("/api/tasks", new { Title = "Task", Description = "" });
            }
            await _factory.ClearCacheAsync();

            var response = await client.GetAsync("/api/tasks");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var body = await response.ReadJsonAsync<PagedResult<TaskDto>>();
            Assert.Superset(usernames.ToHashSet(), body.Items.Select(t => t.CreatedByUsername).ToHashSet());
        }

        [Fact]
        public async Task CreateTask_Autenticado_Retorna201ComCreatedByUsername()
        {
            var client = _factory.CreateClient();
            var username = $"creator_{Guid.NewGuid():N}";
            var auth = await TestHelpers.RegisterAsync(client, username);
            client.WithAuth(auth.Token);

            var response = await client.PostJsonAsync("/api/tasks", new
            {
                Title = "Minha primeira task",
                Description = "Descricao"
            });

            Assert.Equal(HttpStatusCode.Created, response.StatusCode);

            var body = await response.ReadJsonAsync<TaskDto>();
            Assert.NotEqual(Guid.Empty, body.Id);
            Assert.Equal("Minha primeira task", body.Title);
            Assert.Equal(username, body.CreatedByUsername);
            Assert.Equal(0, body.StatusValue);
        }

        [Fact]
        public async Task GetById_TaskExistente_Retorna200()
        {
            var client = _factory.CreateClient();
            var auth = await TestHelpers.RegisterAsync(client, $"getid_{Guid.NewGuid():N}");
            client.WithAuth(auth.Token);

            var created = await (await client.PostJsonAsync("/api/tasks", new { Title = "Task para buscar", Description = "" }))
                .ReadJsonAsync<TaskDto>();

            var response = await client.GetAsync($"/api/tasks/{created.Id}");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var body = await response.ReadJsonAsync<TaskDto>();
            Assert.Equal(created.Id, body.Id);
            Assert.Equal("Task para buscar", body.Title);
        }

        [Fact]
        public async Task GetById_TaskInexistente_Retorna404()
        {
            var client = _factory.CreateClient();
            var auth = await TestHelpers.RegisterAsync(client, $"notfound_{Guid.NewGuid():N}");
            client.WithAuth(auth.Token);

            var response = await client.GetAsync($"/api/tasks/{Guid.NewGuid()}");

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        [Fact]
        public async Task UpdateTask_DadosValidos_Retorna200ComCamposAtualizados()
        {
            var client = _factory.CreateClient();
            var auth = await TestHelpers.RegisterAsync(client, $"upd_{Guid.NewGuid():N}");
            client.WithAuth(auth.Token);

            var created = await (await client.PostJsonAsync("/api/tasks", new { Title = "Original", Description = "Desc original" }))
                .ReadJsonAsync<TaskDto>();

            var response = await client.PutJsonAsync($"/api/tasks/{created.Id}", new
            {
                Title = "Titulo atualizado",
                Description = "Desc atualizada",
                Status = 1
            });

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var body = await response.ReadJsonAsync<TaskDto>();
            Assert.Equal("Titulo atualizado", body.Title);
            Assert.Equal("Desc atualizada", body.Description);
            Assert.Equal(1, body.StatusValue);
            Assert.NotNull(body.UpdatedAt);
        }

        [Fact]
        public async Task UpdateStatus_StatusValido_Retorna200ComNovoStatus()
        {
            var client = _factory.CreateClient();
            var auth = await TestHelpers.RegisterAsync(client, $"patch_{Guid.NewGuid():N}");
            client.WithAuth(auth.Token);

            var created = await (await client.PostJsonAsync("/api/tasks", new { Title = "Task para status", Description = "" }))
                .ReadJsonAsync<TaskDto>();

            var response = await client.PatchJsonAsync($"/api/tasks/{created.Id}/status", new { Status = 2 });

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var body = await response.ReadJsonAsync<TaskDto>();
            Assert.Equal(2, body.StatusValue);
        }

        [Fact]
        public async Task DeleteTask_TaskExistente_Retorna204_EntaoGetRetorna404()
        {
            var client = _factory.CreateClient();
            var auth = await TestHelpers.RegisterAsync(client, $"del_{Guid.NewGuid():N}");
            client.WithAuth(auth.Token);

            var created = await (await client.PostJsonAsync("/api/tasks", new { Title = "Para deletar", Description = "" }))
                .ReadJsonAsync<TaskDto>();

            var deleteResponse = await client.DeleteAsync($"/api/tasks/{created.Id}");
            Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

            var getResponse = await client.GetAsync($"/api/tasks/{created.Id}");
            Assert.Equal(HttpStatusCode.NotFound, getResponse.StatusCode);
        }

        [Fact]
        public async Task TasksDeUsuarioA_SaoVisivelParaUsuarioB()
        {
            var clientA = _factory.CreateClient();
            var clientB = _factory.CreateClient();

            var authA = await TestHelpers.RegisterAsync(clientA, $"uA_{Guid.NewGuid():N}");
            var authB = await TestHelpers.RegisterAsync(clientB, $"uB_{Guid.NewGuid():N}");

            clientA.WithAuth(authA.Token);

            var createdByA = await (await clientA.PostJsonAsync("/api/tasks", new
            {
                Title = "Task criada por A",
                Description = ""
            })).ReadJsonAsync<TaskDto>();

            clientB.WithAuth(authB.Token);
            var listResponse = await clientB.GetAsync("/api/tasks");
            var pagedResult = await listResponse.ReadJsonAsync<PagedResult<TaskDto>>();

            Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
            var listada = Assert.Single(pagedResult.Items, t => t.Id == createdByA.Id);
            Assert.Equal(authA.Username, listada.CreatedByUsername);
        }

        [Fact]
        public async Task ModificarTaskDeOutroUsuario_Retorna403_EPreservaATask()
        {
            var clientA = _factory.CreateClient();
            var clientB = _factory.CreateClient();
            clientA.WithAuth((await TestHelpers.RegisterAsync(clientA, $"dono_{Guid.NewGuid():N}")).Token);
            clientB.WithAuth((await TestHelpers.RegisterAsync(clientB, $"outro_{Guid.NewGuid():N}")).Token);

            var task = await (await clientA.PostJsonAsync("/api/tasks", new { Title = "Do A", Description = "" }))
                .ReadJsonAsync<TaskDto>();
            Assert.True(task.CanEdit);

            var url = $"/api/tasks/{task.Id}";
            var put = await clientB.PutJsonAsync(url, new { Title = "Invadida", Description = "", Status = 2 });
            var patch = await clientB.PatchJsonAsync($"{url}/status", new { Status = 2 });
            var delete = await clientB.DeleteAsync(url);

            Assert.Equal(HttpStatusCode.Forbidden, put.StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, patch.StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, delete.StatusCode);

            var vistaPorB = await (await clientB.GetAsync(url)).ReadJsonAsync<TaskDto>();
            Assert.Equal("Do A", vistaPorB.Title);
            Assert.Equal(0, vistaPorB.StatusValue);
            Assert.False(vistaPorB.CanEdit);
        }

        [Fact]
        public async Task TaskCriadaPorUsuarioA_ExibeCreatedByUsernameCorreto_QuandoBuscadaPorUsuarioB()
        {
            var clientA = _factory.CreateClient();
            var clientB = _factory.CreateClient();

            var usernameA = $"authA_{Guid.NewGuid():N}";
            var authA = await TestHelpers.RegisterAsync(clientA, usernameA);
            var authB = await TestHelpers.RegisterAsync(clientB, $"authB_{Guid.NewGuid():N}");

            clientA.WithAuth(authA.Token);

            var createdByA = await (await clientA.PostJsonAsync("/api/tasks", new
            {
                Title = "Task com atribuicao",
                Description = ""
            })).ReadJsonAsync<TaskDto>();

            clientB.WithAuth(authB.Token);
            var getResponse = await clientB.GetAsync($"/api/tasks/{createdByA.Id}");
            var fetchedTask = await getResponse.ReadJsonAsync<TaskDto>();

            Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
            Assert.Equal(usernameA, fetchedTask.CreatedByUsername);
        }
    }
}
