using Microsoft.AspNetCore.Http;
using System.Net;
using TypingTrainer.WebApi.Middlewares;

namespace TypingTrainer.Tests;

[TestClass]
public class RateLimitingMiddlewareTests
{
    [TestMethod]
    public async Task InvokeAsync_NonApiRequest_BypassesThrottlingEntirely()
    {
        bool nextInvoked = false;
        RequestDelegate next = ctx =>
        {
            nextInvoked = true;
            return Task.CompletedTask;
        };

        var middleware = new RateLimitingMiddleware(next, maxRequestsPerMinute: 2);

        for (int i = 0; i < 5; i++)
        {
            var context = new DefaultHttpContext();
            context.Request.Path = "/index.html";
            context.Connection.RemoteIpAddress = IPAddress.Parse("127.0.0.1");

            await middleware.InvokeAsync(context);
        }

        Assert.IsTrue(nextInvoked);
    }

    [TestMethod]
    public async Task InvokeAsync_ExceedingLimit_Returns429TooManyRequests()
    {
        int nextInvocationCount = 0;
        RequestDelegate next = ctx =>
        {
            nextInvocationCount++;
            return Task.CompletedTask;
        };

        var middleware = new RateLimitingMiddleware(next, maxRequestsPerMinute: 3);

        DefaultHttpContext? lastContext = null;

        for (int i = 0; i < 5; i++)
        {
            var context = new DefaultHttpContext();
            context.Request.Path = "/api/dictionaries";
            context.Connection.RemoteIpAddress = IPAddress.Parse("192.168.1.100");
            context.Response.Body = new MemoryStream();

            await middleware.InvokeAsync(context);
            lastContext = context;
        }

        Assert.AreEqual(3, nextInvocationCount);
        Assert.IsNotNull(lastContext);
        Assert.AreEqual(StatusCodes.Status429TooManyRequests, lastContext.Response.StatusCode);
        Assert.AreEqual("10", lastContext.Response.Headers.RetryAfter.ToString());
    }

    [TestMethod]
    public async Task InvokeAsync_AuthEndpoint_ThrottlesAtTenRequests()
    {
        int passedCount = 0;
        RequestDelegate next = ctx =>
        {
            Interlocked.Increment(ref passedCount);
            return Task.CompletedTask;
        };

        var middleware = new RateLimitingMiddleware(next, maxRequestsPerMinute: 100);

        DefaultHttpContext? lastContext = null;
        for (int i = 0; i < 15; i++)
        {
            var context = new DefaultHttpContext();
            context.Request.Path = "/api/auth/login";
            context.Connection.RemoteIpAddress = IPAddress.Parse("10.0.0.1");
            context.Response.Body = new MemoryStream();

            await middleware.InvokeAsync(context);
            lastContext = context;
        }

        Assert.AreEqual(10, passedCount);
        Assert.IsNotNull(lastContext);
        Assert.AreEqual(StatusCodes.Status429TooManyRequests, lastContext.Response.StatusCode);
    }

    [TestMethod]
    public async Task InvokeAsync_XForwardedForHeader_UsesRealClientIp()
    {
        int passedCount = 0;
        RequestDelegate next = ctx =>
        {
            Interlocked.Increment(ref passedCount);
            return Task.CompletedTask;
        };

        var middleware = new RateLimitingMiddleware(next, maxRequestsPerMinute: 2);

        // Same proxy IP (127.0.0.1), but different X-Forwarded-For clients
        for (int i = 0; i < 2; i++)
        {
            var ctx = new DefaultHttpContext();
            ctx.Request.Path = "/api/dictionaries";
            ctx.Connection.RemoteIpAddress = IPAddress.Parse("127.0.0.1");
            ctx.Request.Headers["X-Forwarded-For"] = "203.0.113.195, 127.0.0.1";
            ctx.Response.Body = new MemoryStream();
            await middleware.InvokeAsync(ctx);
        }

        // Another client through the same proxy
        var client2Ctx = new DefaultHttpContext();
        client2Ctx.Request.Path = "/api/dictionaries";
        client2Ctx.Connection.RemoteIpAddress = IPAddress.Parse("127.0.0.1");
        client2Ctx.Request.Headers["X-Forwarded-For"] = "198.51.100.44, 127.0.0.1";
        client2Ctx.Response.Body = new MemoryStream();
        await middleware.InvokeAsync(client2Ctx);

        // 2 requests for client 1 + 1 request for client 2 = 3 passed
        Assert.AreEqual(3, passedCount);
        Assert.AreEqual(StatusCodes.Status200OK, client2Ctx.Response.StatusCode);
    }

    [TestMethod]
    public async Task InvokeAsync_ConcurrentRequests_ThreadSafeAndConsistent()
    {
        int passedCount = 0;
        RequestDelegate next = ctx =>
        {
            Interlocked.Increment(ref passedCount);
            return Task.CompletedTask;
        };

        var middleware = new RateLimitingMiddleware(next, maxRequestsPerMinute: 20);

        var tasks = Enumerable.Range(0, 50).Select(async _ =>
        {
            var ctx = new DefaultHttpContext();
            ctx.Request.Path = "/api/dictionaries";
            ctx.Connection.RemoteIpAddress = IPAddress.Parse("172.16.0.5");
            ctx.Response.Body = new MemoryStream();
            await middleware.InvokeAsync(ctx);
        });

        await Task.WhenAll(tasks);

        Assert.AreEqual(20, passedCount);
    }
}
