using System.Diagnostics;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Primitives;
using Microsoft.AspNetCore.Http.Features;

namespace Api.Middleware;

public class RequestResponseLoggingMiddleware
{
    private readonly RequestDelegate _next;

    public RequestResponseLoggingMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task Invoke(HttpContext context)
    {
        var sw = Stopwatch.StartNew();
        // Ensure buffering is enabled with a generous limit (10 MB)
        context.Request.EnableBuffering(bufferThreshold: 1024 * 30, bufferLimit: 1024 * 1024 * 10);

        var requestInfo = await BuildRequestInfo(context.Request);

        // Capture the response by swapping the body stream.
        var originalBody = context.Response.Body;
        var responseBuffer = new MemoryStream();
        context.Response.Body = responseBuffer;

        try
        {
            try
            {
                await _next(context);
                sw.Stop();
            }
            finally
            {
                // Read response body safely. A downstream exception (handled by the
                // developer-exception page middleware, etc.) may have already closed
                // or replaced context.Response.Body, so guard each step.
                string responseText = string.Empty;
                if (responseBuffer.CanSeek && responseBuffer.Length > 0)
                {
                    try
                    {
                        responseBuffer.Seek(0, SeekOrigin.Begin);
                        responseText = await new StreamReader(responseBuffer, Encoding.UTF8, leaveOpen: true).ReadToEndAsync();
                        responseBuffer.Seek(0, SeekOrigin.Begin);
                    }
                    catch (ObjectDisposedException) { /* stream was torn down mid-flight */ }
                }

                // Always restore the original body before logging so a logging failure
                // can't take down the actual response.
                context.Response.Body = originalBody;

                try
                {
                    PrintLog(requestInfo, context, responseText, sw.Elapsed);
                }
                catch
                {
                    // Logging must never fail the request.
                }

                // Copy the buffered response back to the real body. Guard against the
                // case where the original stream is already closed by downstream code.
                if (responseBuffer.CanSeek && responseBuffer.Length > 0)
                {
                    try
                    {
                        await responseBuffer.CopyToAsync(originalBody);
                    }
                    catch (ObjectDisposedException) { /* downstream already flushed */ }
                    catch (IOException) { /* connection aborted by client */ }
                }
            }
        }
        finally
        {
            responseBuffer.Dispose();
        }
    }

    private static async Task<string> BuildRequestInfo(HttpRequest request)
    {
        var sb = new StringBuilder();
        sb.AppendLine("info: Custom.RequestLogger[1]");
        sb.AppendLine("      Request:");
        sb.AppendLine($"      Protocol: {request.Protocol}");
        sb.AppendLine($"      Method: {request.Method}");
        sb.AppendLine($"      Scheme: {request.Scheme}");
        sb.AppendLine($"      PathBase: {request.PathBase}");
        sb.AppendLine($"      Path: {request.Path}");
        sb.AppendLine($"      Host: {request.Host}");
        sb.AppendLine($"      ClientCert: {request.HttpContext.Connection.ClientCertificate != null}");

        // Headers
        foreach (var header in request.Headers)
        {
            if (IsClientIpHeader(header.Key))
            {
                sb.AppendLine($"      {header.Key}: [Redacted]");
            }
            else
            {
                sb.AppendLine($"      {header.Key}: {IsSensitiveHeader(header.Key) ? "[Redacted]" : Sanitize(header.Value)}");
            }
        }

        // Request bodies and form fields are intentionally not logged: authentication
        // endpoints may carry passwords, tokens, or other sensitive user data.

        return sb.ToString();
    }

    private static void PrintLog(string requestInfo, HttpContext context, string responseText, TimeSpan elapsed)
    {
        var sb = new StringBuilder();
        sb.Append(requestInfo);
        sb.AppendLine("info: Custom.RequestLogger[2]");
        sb.AppendLine("      Response:");
        sb.AppendLine($"      StatusCode: {context.Response.StatusCode}");

        foreach (var header in context.Response.Headers)
        {
            sb.AppendLine($"      {header.Key}: {IsSensitiveHeader(header.Key) ? "[Redacted]" : Sanitize(header.Value)}");
        }

        if (!string.IsNullOrEmpty(responseText))
        {
            var body = responseText.Length > 300 ? responseText.Substring(0, 300) + "... [truncated]" : responseText;
            sb.AppendLine("      Body:");
            sb.AppendLine("      " + body.Replace("\n", "\n      "));
        }
        else
        {
            sb.AppendLine("      Body:");
            sb.AppendLine("      (empty)");
        }

        sb.AppendLine($"      Duration: {elapsed.TotalMilliseconds:n0} ms");

        Console.WriteLine(sb.ToString());
    }

    private static string Sanitize(StringValues value)
    {
        // Keep as-is but allow easy redaction extension in future
        return value.ToString();
    }

    private static bool IsSensitiveHeader(string key)
    {
        return key.Equals("Authorization", StringComparison.OrdinalIgnoreCase)
            || key.Equals("Cookie", StringComparison.OrdinalIgnoreCase)
            || key.Equals("Set-Cookie", StringComparison.OrdinalIgnoreCase)
            || key.Equals("Proxy-Authorization", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsClientIpHeader(string key)
    {
        return key.Equals("X-Forwarded-For", StringComparison.OrdinalIgnoreCase)
            || key.Equals("X-Real-IP", StringComparison.OrdinalIgnoreCase)
            || key.Equals("CF-Connecting-IP", StringComparison.OrdinalIgnoreCase)
            || key.Equals("Cf-Connecting-Ip", StringComparison.OrdinalIgnoreCase)
            || key.Equals("True-Client-IP", StringComparison.OrdinalIgnoreCase)
            || key.Equals("X-Client-IP", StringComparison.OrdinalIgnoreCase)
            || key.Equals("X-Cluster-Client-IP", StringComparison.OrdinalIgnoreCase);
    }
}
