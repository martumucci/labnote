using System.Diagnostics;
using Labnote.Application.Common.Exceptions;
using Labnote.Domain.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace Labnote.Api.Common.ExceptionHandling;

/// <summary>
/// Turns exceptions into ProblemDetails responses. Application and domain exceptions carry messages
/// written for the caller; anything else is logged in full and answered with a generic 500.
/// </summary>
internal sealed class GlobalExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    private const string UnexpectedErrorDetail = "An unexpected error occurred. Please try again later.";

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var problemDetails = exception switch
        {
            RequestValidationException validation => new HttpValidationProblemDetails(validation.Errors)
            {
                Status = StatusCodes.Status400BadRequest,
            },
            DomainException => Problem(StatusCodes.Status400BadRequest, exception.Message),
            InvalidCredentialsException => Problem(StatusCodes.Status401Unauthorized, exception.Message),
            NotFoundException => Problem(StatusCodes.Status404NotFound, exception.Message),
            DuplicateUserException => Problem(StatusCodes.Status409Conflict, exception.Message),
            _ => Problem(StatusCodes.Status500InternalServerError, UnexpectedErrorDetail),
        };

        var request = httpContext.Request;

        // The same id the response carries as "traceId", so a reported error can be found in the log.
        var traceId = Activity.Current?.Id ?? httpContext.TraceIdentifier;

        if (problemDetails.Status == StatusCodes.Status500InternalServerError)
        {
            // The full exception goes to the log only; the response never includes it.
            logger.LogError(
                exception,
                "Unhandled exception for {Method} {Path} (trace {TraceId})",
                request.Method,
                request.Path,
                traceId);
        }
        else
        {
            logger.LogInformation(
                "{Method} {Path} rejected with {StatusCode}: {Reason} (trace {TraceId})",
                request.Method,
                request.Path,
                problemDetails.Status,
                exception.Message,
                traceId);
        }

        httpContext.Response.StatusCode = problemDetails.Status!.Value;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problemDetails,
        });
    }

    private static ProblemDetails Problem(int statusCode, string detail) =>
        new() { Status = statusCode, Detail = detail };
}
