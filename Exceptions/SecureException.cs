namespace TreeApi.Exceptions;

public class SecureException(string message) : Exception(message)
{
}

public class BusinessException(string message) : SecureException(message)
{
}

public class FormatException(string message) : SecureException(message)
{
}