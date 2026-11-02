namespace TypingTrainer.Domain.Exceptions;

public class TypingTrainerException : Exception
{
    public TypingTrainerException(string message) : base(message) { }
    public TypingTrainerException(string message, Exception innerException) : base(message, innerException) { }
}

public class ValidationException : TypingTrainerException
{
    public ValidationException(string message) : base(message) { }
}

public class AuthenticationException : TypingTrainerException
{
    public AuthenticationException(string message) : base(message) { }
}

public class EntityNotFoundException : TypingTrainerException
{
    public EntityNotFoundException(string message) : base(message) { }
}

public class DatabaseAccessException : TypingTrainerException
{
    public DatabaseAccessException(string message, Exception innerException) : base(message, innerException) { }
}

