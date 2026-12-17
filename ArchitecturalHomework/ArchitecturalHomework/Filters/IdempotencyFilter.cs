using ArchitecturalHomework.DTO;
using ArchitecturalHomework.Repositories;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace ArchitecturalHomework.Filters;

public class IdempotencyFilter : IAsyncResourceFilter
{   
    private readonly IIdempotencyStore _idempotencyStore;
    private static readonly SemaphoreSlim _semaphoreSlim = new(1, 1);
    
    public IdempotencyFilter(IIdempotencyStore idempotencyStore)
    {
        _idempotencyStore = idempotencyStore;
    }

    public async Task OnResourceExecutionAsync(ResourceExecutingContext context, ResourceExecutionDelegate next)
    {
        await _semaphoreSlim.WaitAsync(context.HttpContext.RequestAborted);
        try
        {
            if (context.HttpContext.Request.Headers.TryGetValue("Idempotency-Key", out var idempotencyKey) == false)
            {
                context.Result = new BadRequestObjectResult("Missing Idempotency-Key");
                return;
            }
        
            string key = idempotencyKey.ToString();

            if (string.IsNullOrWhiteSpace(key))
            {
                context.Result = new BadRequestObjectResult("Idempotency key cannot be empty");
                return;
            }

            string normalizedIdempotencyKey = key.ToLowerInvariant().Trim();

            if (_idempotencyStore.TryGetValueIdempotencyKey(normalizedIdempotencyKey, out OrderDto order))
            {   
                context.Result = new OkObjectResult(order);
                return;
            }
        
            context.HttpContext.Request.Headers["Idempotency-Key"] = normalizedIdempotencyKey;
            await next();
        }
        finally
        {
            _semaphoreSlim.Release();
        }
    }
}