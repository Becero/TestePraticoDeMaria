using System;

namespace DeMaria.OsManager.Infra
{
    public class DomainValidationException : Exception
    {
        public DomainValidationException(string message) : base(message)
        {
        }
    }

    public class ConcurrencyConflictException : Exception
    {
        public ConcurrencyConflictException(string message) : base(message)
        {
        }
    }

    public class FriendlyDatabaseException : Exception
    {
        public FriendlyDatabaseException(string message, Exception innerException) : base(message, innerException)
        {
        }
    }
}
