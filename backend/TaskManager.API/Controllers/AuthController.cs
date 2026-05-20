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
        /// Valida as credenciais e retorna um par de tokens:
        /// - **token** (JWT): validade de 15 minutos. Use no header <c>Authorization: Bearer {token}</c>.
        /// - **refreshToken**: validade de 7 dias absolutos, mas expira após 15 minutos sem uso. Use em <c>POST /api/auth/refresh</c>.
        /// </remarks>
        /// <param name="dto">Credenciais de acesso</param>
        /// <response code="200">Login realizado. Retorna access token, refresh token e username.</response>
        /// <response code="401">Senha incorreta.</response>
        /// <response code="404">Usuário não encontrado.</response>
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
        /// Cria uma nova conta e retorna o par de tokens (access token + refresh token),
        /// permitindo uso imediato da API sem etapa extra de login.
        /// O nome de usuário deve ser único.
        /// </remarks>
        /// <param name="dto">Dados para criação da conta</param>
        /// <response code="201">Conta criada. Retorna access token, refresh token e username.</response>
        /// <response code="409">Já existe um usuário com esse nome.</response>
        [HttpPost("register")]
        [ProducesResponseType(typeof(AuthResponseDto), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Register([FromBody] RegisterDto dto)
        {
            var exists = await _userRepository.ExistsAsync(dto.Username);
            if (exists)
                return Conflict(new { error = "Usuário já existe" });

            var result = await _authService.RegisterAsync(dto);
            return CreatedAtAction(nameof(Register), result);
        }

        /// <summary>Renovar access token</summary>
        /// <remarks>
        /// Troca um refresh token válido por um novo par de tokens (rotação automática).
        /// O refresh token antigo é invalidado imediatamente — armazene sempre o novo.
        ///
        /// **Regras de expiração do refresh token:**
        /// - Expira após **15 minutos de inatividade** (sem chamar este endpoint).
        /// - Expira após **7 dias absolutos**, independente de uso.
        ///
        /// Chame este endpoint antes do access token expirar (a cada ~14 minutos se o usuário estiver ativo).
        /// </remarks>
        /// <param name="dto">Refresh token atual</param>
        /// <response code="200">Tokens renovados com sucesso.</response>
        /// <response code="401">Refresh token inválido, expirado ou revogado.</response>
        [HttpPost("refresh")]
        [ProducesResponseType(typeof(AuthResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> Refresh([FromBody] RefreshTokenRequestDto dto)
        {
            var result = await _authService.RefreshTokenAsync(dto.RefreshToken);

            if (result is null)
                return Unauthorized(new { error = "Refresh token inválido ou expirado" });

            return Ok(result);
        }

        /// <summary>Revogar refresh token (logout)</summary>
        /// <remarks>
        /// Invalida o refresh token informado. Use ao fazer logout para garantir que
        /// o token não possa ser reutilizado mesmo dentro do prazo de validade.
        /// </remarks>
        /// <param name="dto">Refresh token a ser revogado</param>
        /// <response code="204">Token revogado com sucesso.</response>
        /// <response code="400">Token não encontrado ou já revogado.</response>
        [HttpPost("revoke")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Revoke([FromBody] RefreshTokenRequestDto dto)
        {
            var revoked = await _authService.RevokeTokenAsync(dto.RefreshToken);

            if (!revoked)
                return BadRequest(new { error = "Token não encontrado ou já revogado" });

            return NoContent();
        }
    }
}
