using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using TaskManager.Application.DTOs;
using TaskManager.Application.Interfaces;
using TaskManager.Domain.Interfaces;

namespace TaskManager.API.Controllers
{
    /// <summary>
    /// Autenticação e cadastro de usuários.
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;
        private readonly IUserRepository _userRepository;
        private readonly ILogger<AuthController> _logger;

        public AuthController(
            IAuthService authService,
            IUserRepository userRepository,
            ILogger<AuthController> logger)
        {
            _authService = authService;
            _userRepository = userRepository;
            _logger = logger;
        }

        /// <summary>Autenticar usuário</summary>
        /// <remarks>
        /// Valida as credenciais informadas e retorna um token JWT com validade de 8 horas.
        /// Use o token retornado no header <c>Authorization: Bearer {token}</c> para acessar os demais endpoints.
        /// </remarks>
        /// <param name="dto">Credenciais de acesso</param>
        /// <response code="200">Login realizado com sucesso. Retorna o token JWT e o nome do usuário.</response>
        /// <response code="401">Senha incorreta.</response>
        /// <response code="404">Nenhum usuário encontrado com o nome informado.</response>
        [HttpPost("login")]
        [ProducesResponseType(typeof(AuthResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> Login([FromBody] LoginDto dto)
        {
            var exists = await _userRepository.ExistsAsync(dto.Username);
            if (!exists)
                return NotFound(new { error = "Usuário não encontrado" });

            var result = await _authService.LoginAsync(dto);

            if (result is null)
                return Unauthorized(new { error = "Senha incorreta" });

            return Ok(result);
        }

        /// <summary>Cadastrar novo usuário</summary>
        /// <remarks>
        /// Cria uma nova conta e já retorna o token JWT, permitindo uso imediato da API sem etapa extra de login.
        /// O nome de usuário deve ser único — nomes duplicados são rejeitados com <c>409 Conflict</c>.
        /// </remarks>
        /// <param name="dto">Dados para criação da conta</param>
        /// <response code="201">Conta criada com sucesso. Retorna o token JWT e o nome do usuário.</response>
        /// <response code="409">Já existe um usuário cadastrado com esse nome.</response>
        [HttpPost("register")]
        [ProducesResponseType(typeof(AuthResponseDto), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Register([FromBody] RegisterDto dto)
        {
            var exists = await _userRepository.ExistsAsync(dto.Username);
            if (exists)
                return Conflict(new { error = "Username already taken" });

            var result = await _authService.RegisterAsync(dto);
            return CreatedAtAction(nameof(Register), result);
        }
    }
}
