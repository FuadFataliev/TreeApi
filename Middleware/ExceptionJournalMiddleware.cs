using System.Net;
using System.Text;
using System.Text.Json;
using TreeApi.Data;
using TreeApi.Entities;
using TreeApi.Exceptions;

namespace TreeApi.Middleware;

public class ExceptionJournalMiddleware
{
    private readonly RequestDelegate _next;
    public ExceptionJournalMiddleware(RequestDelegate next) => _next = next;

    public async Task Invoke(HttpContext ctx, AppDbContext db, ILogger<ExceptionJournalMiddleware> logger)
    {
        ctx.Request.EnableBuffering();
        try
        {
            await _next(ctx);
        }
        catch (Exception ex)
        {
            try
            {
                var eventId = DateTime.UtcNow.Ticks;
                var createdAt = DateTime.UtcNow;

                string body = await ReadBodyAsync(ctx.Request);
                var data = new
                {
                    method = ctx.Request.Method,
                    path = ctx.Request.Path + ctx.Request.QueryString,
                    headers = ctx.Request.Headers.ToDictionary(k => k.Key, v => v.Value.ToString()),
                    query = ctx.Request.Query.ToDictionary(k => k.Key, v => v.Value.ToString()),
                    body,
                    exception = new
                    {
                        type = ex.GetType().Name,
                        message = ex.Message,
                        stackTrace = ex.StackTrace
                    }
                };
                string text = JsonSerializer.Serialize(data);

                db.Journals.Add(new Journal
                {
                    EventId = eventId,
                    CreatedAt = createdAt,
                    Text = text,
                    Method = ctx.Request.Method,
                    Path = ctx.Request.Path
                });
                await db.SaveChangesAsync();

                ctx.Response.StatusCode = StatusCodes.Status500InternalServerError;
                ctx.Response.ContentType = "application/json";

                object payload = ex is SecureException
                    ? new { type = ex.GetType().Name, id = eventId.ToString(), data = new { message = ex.Message } }
                    : new { type = "Exception", id = eventId.ToString(), data = new { message = $"Internal server error ID = {eventId}" } };

                await ctx.Response.WriteAsync(JsonSerializer.Serialize(payload));
            }
            catch (Exception newEx)
            {
                logger.LogError(newEx, "Error handling exception: {message}", newEx.Message);

                ctx.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
            }
        }
    }

    private static async Task<string> ReadBodyAsync(HttpRequest request)
    {
        request.Body.Position = 0;
        using var reader = new StreamReader(request.Body, Encoding.UTF8, leaveOpen: true);
        var body = await reader.ReadToEndAsync();
        request.Body.Position = 0;
        return body;
    }
}
