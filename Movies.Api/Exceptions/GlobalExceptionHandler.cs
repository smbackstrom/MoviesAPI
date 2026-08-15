using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Movies.Api.Exceptions
{
    public class GlobalExceptionHandler : IExceptionHandler
    {
        private readonly ILogger<GlobalExceptionHandler> _logger;

        public GlobalExceptionHandler(
            ILogger<GlobalExceptionHandler> logger)
        {
            _logger = logger;
        }

        public async ValueTask<bool> TryHandleAsync(
            HttpContext httpContext,
            Exception exception,
            CancellationToken cancellationToken)
        {
            if (exception is OperationCanceledException &&
                httpContext.RequestAborted.IsCancellationRequested)
            {
                _logger.LogInformation(
                    "Request was cancelled by the client.");

                return true;
            }

            if (exception is DbUpdateConcurrencyException)
            {
                _logger.LogWarning(
                    exception,
                    "A concurrency conflict occurred.");

                ProblemDetails concurrencyProblemDetails =
                    new ProblemDetails
                    {
                        Status = StatusCodes.Status409Conflict,
                        Title = "Concurrency conflict.",
                        Detail =
                            "The record was modified by another user. Refresh the data and try again."
                    };

                httpContext.Response.StatusCode =
                    StatusCodes.Status409Conflict;

                await httpContext.Response.WriteAsJsonAsync(
                    concurrencyProblemDetails,
                    cancellationToken);

                return true;
            }

            if (exception is DbUpdateException dbUpdateException &&
                dbUpdateException.InnerException is SqlException sqlException &&
                (sqlException.Number == 2601 ||
                 sqlException.Number == 2627))
            {
                _logger.LogWarning(
                    exception,
                    "A duplicate movie was attempted.");

                ProblemDetails duplicateProblemDetails =
                    new ProblemDetails
                    {
                        Status = StatusCodes.Status409Conflict,
                        Title = "Duplicate record.",
                        Detail =
                            "A movie with the same title and release year already exists."
                    };

                httpContext.Response.StatusCode =
                    StatusCodes.Status409Conflict;

                await httpContext.Response.WriteAsJsonAsync(
                    duplicateProblemDetails,
                    cancellationToken);

                return true;
            }

            _logger.LogError(
                exception,
                "An unhandled exception occurred.");

            ProblemDetails problemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = "An unexpected error occurred.",
                Detail =
                    "An error occurred while processing your request."
            };

            httpContext.Response.StatusCode =
                StatusCodes.Status500InternalServerError;

            await httpContext.Response.WriteAsJsonAsync(
                problemDetails,
                cancellationToken);

            return true;
        }
    }
}