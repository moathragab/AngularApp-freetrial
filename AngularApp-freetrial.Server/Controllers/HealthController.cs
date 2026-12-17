using AngularApp_freetrial.Server.Data;
using Dapper;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;

namespace AngularApp_freetrial.Server.Controllers;

[ApiController]
[Route("api/[controller]")]
public class HealthController(
    AppDbContext dbContext,
    IDistributedCache cache,
    ILogger<HealthController> logger,
    IHostEnvironment environment) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        string dbStatus;
        string redisStatus;
        string? dbError = null;
        string? redisError = null;

        try
        {
            var connection = dbContext.Database.GetDbConnection();
            var result = await connection.ExecuteScalarAsync<int>(
                new CommandDefinition("SELECT 1", cancellationToken: cancellationToken));
            dbStatus = result == 1 ? "Connected" : "UnexpectedResult";
        }
        catch (Exception ex)
        {
            dbStatus = "Disconnected";
            dbError = environment.IsDevelopment() ? ex.Message : "Database unavailable";
            logger.LogError(ex, "PostgreSQL health check failed");
        }

        try
        {
            const string cacheKey = "health:ping";
            var payload = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString();

            await cache.SetStringAsync(
                cacheKey,
                payload,
                new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(30)
                },
                cancellationToken);

            var readBack = await cache.GetStringAsync(cacheKey, cancellationToken);
            redisStatus = readBack == payload ? "Connected" : "Mismatch";
        }
        catch (Exception ex)
        {
            redisStatus = "Disconnected";
            redisError = environment.IsDevelopment() ? ex.Message : "Redis unavailable";
            logger.LogError(ex, "Redis health check failed");
        }

        var isHealthy = dbStatus == "Connected" && redisStatus == "Connected";

        logger.LogInformation(
            "Infrastructure health check: Status={Status}, Database={Database}, Redis={Redis}",
            isHealthy ? "Healthy" : "Degraded",
            dbStatus,
            redisStatus);

        var response = new
        {
            status = isHealthy ? "Healthy" : "Degraded",
            database = dbStatus,
            redis = redisStatus,
            dbError,
            redisError,
            timestampUtc = DateTimeOffset.UtcNow
        };

        return isHealthy ? Ok(response) : StatusCode(StatusCodes.Status503ServiceUnavailable, response);
    }
}
