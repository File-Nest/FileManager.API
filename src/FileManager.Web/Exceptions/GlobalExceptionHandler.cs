using Amazon.S3;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;

namespace FileManager.Web.Exceptions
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
            _logger.LogError(
                exception,
                "An error occurred while processing your request: {ErrorMessage}",
                exception.Message);

            var statusCode = exception switch
            {
                MongoAuthenticationException =>
                    StatusCodes.Status503ServiceUnavailable,

                MongoConnectionException =>
                    StatusCodes.Status503ServiceUnavailable,

                MongoWriteException mongoException
                    when mongoException.WriteError?.Category
                        == ServerErrorCategory.DuplicateKey =>
                    StatusCodes.Status409Conflict,

                MongoException =>
                    StatusCodes.Status500InternalServerError,

                AmazonS3Exception =>
                    StatusCodes.Status502BadGateway,

                _ => StatusCodes.Status500InternalServerError
            };

            var response = new ProblemDetails
            {
                Title = "An error occurred while processing your request.",
                Status = statusCode
            };

            httpContext.Response.StatusCode = statusCode;

            await httpContext.Response.WriteAsJsonAsync(
                response,
                cancellationToken);

            return true;
        }
    }
}