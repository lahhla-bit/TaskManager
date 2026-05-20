using System.ComponentModel.DataAnnotations;

namespace TaskManager.Application.DTOs
{
    /// <summary>Credenciais para autenticação.</summary>
    public class LoginDto
    {
        /// <summary>Nome de usuário da conta.</summary>
        /// <example>lais</example>
        [Required(ErrorMessage = "Username is required")]
        public string Username { get; set; } = string.Empty;

        /// <summary>Senha da conta.</summary>
        /// <example>minhasenha123</example>
        [Required(ErrorMessage = "Password is required")]
        public string Password { get; set; } = string.Empty;
    }

    /// <summary>Dados para criação de uma nova conta.</summary>
    public class RegisterDto
    {
        /// <summary>Nome de usuário desejado. Deve ser único na plataforma. Máximo de 100 caracteres.</summary>
        /// <example>lais</example>
        [Required(ErrorMessage = "Username is required")]
        [MaxLength(100, ErrorMessage = "Username cannot exceed 100 characters")]
        public string Username { get; set; } = string.Empty;

        /// <summary>Senha da conta. Mínimo de 6 caracteres.</summary>
        /// <example>minhasenha123</example>
        [Required(ErrorMessage = "Password is required")]
        [MinLength(6, ErrorMessage = "Password must be at least 6 characters")]
        public string Password { get; set; } = string.Empty;
    }

    /// <summary>Resposta retornada após login ou cadastro bem-sucedido.</summary>
    public class AuthResponseDto
    {
        /// <summary>
        /// Token JWT de acesso. Validade de 15 minutos.
        /// Informe no header: <c>Authorization: Bearer {token}</c>.
        /// </summary>
        /// <example>eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...</example>
        public string Token { get; set; } = string.Empty;

        /// <summary>
        /// Token opaco para renovar o JWT sem novo login.
        /// Expira após 15 minutos de inatividade ou 7 dias absolutos.
        /// Use em <c>POST /api/auth/refresh</c>.
        /// </summary>
        public string RefreshToken { get; set; } = string.Empty;

        /// <summary>Nome do usuário autenticado.</summary>
        /// <example>lais</example>
        public string Username { get; set; } = string.Empty;
    }

    /// <summary>Dados para renovar o token de acesso.</summary>
    public class RefreshTokenRequestDto
    {
        /// <summary>Refresh token obtido no login ou na última renovação.</summary>
        [Required(ErrorMessage = "RefreshToken is required")]
        public string RefreshToken { get; set; } = string.Empty;
    }
}
