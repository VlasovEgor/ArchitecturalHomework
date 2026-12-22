using ArchitecturalHomework.DTO;
using ArchitecturalHomework.Filters;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Moq;

namespace ArchitecturalHomework.Tests.Filters;

public class IdempotencyFilterTests
{
    private readonly Mock<IIdempotencyStore> _storeMock = new();
    private readonly Mock<ResourceExecutionDelegate> _nextMock = new();

    private readonly IdempotencyFilter _filter;
    private readonly ResourceExecutingContext _context;

    public IdempotencyFilterTests()
    {
        _filter = new IdempotencyFilter(_storeMock.Object);

        DefaultHttpContext httpContext = new DefaultHttpContext();

        ActionContext actionContext = new ActionContext(httpContext, new RouteData(), new ActionDescriptor());

        _context = new ResourceExecutingContext(actionContext, new List<IFilterMetadata>(), 
            new List<Microsoft.AspNetCore.Mvc.ModelBinding.IValueProviderFactory>());
    }
    
    [Fact]
    public async Task OnResourceExecutionAsync_WhenKeyMissing_ShouldReturnBadRequest()
    {
        await _filter.OnResourceExecutionAsync(_context, _nextMock.Object);
        
        Assert.IsType<BadRequestObjectResult>(_context.Result);

        _nextMock.Verify(next => next(), Times.Never());
    }
    
    [Fact]
    public async Task OnResourceExecutionAsync_WhenKeyEmpty_ShouldReturnBadRequest()
    {
        _context.HttpContext.Request.Headers["Idempotency-Key"] = "   ";
        
        await _filter.OnResourceExecutionAsync(_context, _nextMock.Object);
        
        Assert.IsType<BadRequestObjectResult>(_context.Result);

        _nextMock.Verify(next => next(), Times.Never());
    }
    
    [Fact]
    public async Task OnResourceExecutionAsync_WhenKeyExists_ShouldReturnCachedOrder()
    {
        string key = "test-key";

        _context.HttpContext.Request.Headers["Idempotency-Key"] = key;

        OrderDto order = new OrderDto(Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.UtcNow, OrderStatus.Pending);

        _storeMock.Setup(s => s.TryGetValueIdempotencyKey(key, out order)).Returns(true);
        
        await _filter.OnResourceExecutionAsync(_context, _nextMock.Object);
        
        OkObjectResult result = Assert.IsType<OkObjectResult>(_context.Result);

        Assert.Same(order, result.Value);

        _nextMock.Verify(next => next(), Times.Never());
    }
    
    [Fact]
    public async Task OnResourceExecutionAsync_WhenKeyIsNew_ShouldCallNext()
    {
        string key = "test-key";

        _context.HttpContext.Request.Headers["Idempotency-Key"] = key;

        OrderDto? order = null;

        _storeMock.Setup(s => 
            s.TryGetValueIdempotencyKey(key, out order)).Returns(false);

        var executedContext = new ResourceExecutedContext(_context, new List<IFilterMetadata>());

        _nextMock.Setup(next => next()).ReturnsAsync(executedContext);
        
        await _filter.OnResourceExecutionAsync(_context, _nextMock.Object);
        
        Assert.Null(_context.Result);

        _nextMock.Verify(next => next(), Times.Once());
    }
}