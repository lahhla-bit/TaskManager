using System;

namespace TaskManager.Application.Exceptions
{
    /// <summary>O usuário está autenticado, mas não tem permissão para a operação (HTTP 403).</summary>
    public class ForbiddenAccessException : Exception
    {
        public ForbiddenAccessException(string message) : base(message) { }
    }
}
