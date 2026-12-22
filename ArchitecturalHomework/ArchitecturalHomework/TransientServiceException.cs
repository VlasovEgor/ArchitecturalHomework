namespace ArchitecturalHomework;

public class TransientServiceException : Exception
{
    public TransientServiceException(string message) : base(message)
    {
    }
}