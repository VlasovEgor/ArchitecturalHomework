namespace ArchitecturalHomework.Services;

public class EmailService
{   
    private readonly ILogger<EmailService> _logger;

    public EmailService(ILogger<EmailService> logger)
    {
        _logger = logger;
    }
    
    public void Send()
    {
        _logger.LogInformation("Sending email");
    }
}