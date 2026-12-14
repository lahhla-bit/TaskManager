using System;

namespace TaskManager.Domain.Exceptions
{
    public class DuplicateUsernameException : Exception
    {
        public DuplicateUsernameException(Exception innerException)
            : base("Usuário já existe", innerException) { }
    }
}
