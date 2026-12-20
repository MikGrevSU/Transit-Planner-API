using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TransitPlanner.API.Exceptions;
using TransitPlanner.API.Models;

namespace TransitPlanner.API.Middleware;

public class ErrorMiddleware(RequestDelegate next, ILogger<ErrorMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            logger.LogDebug("Клиент прервал запрос.");
        }
        catch (Exception exception) when (!context.Response.HasStarted)
        {
            var error = exception switch
            {
                ApiException known => known,
                _ when IsDatabaseUnavailable(exception) =>
                    new ApiException(503, "База данных временно недоступна. Повторите запрос позже."),
                DbUpdateConcurrencyException => ApiException.Conflict("Запись уже изменена или удалена."),
                DbUpdateException { InnerException: PostgresException pg } update => MapDatabaseError(update, pg),
                BadHttpRequestException => ApiException.Invalid("Проверьте формат запроса."),
                _ => InternalError()
            };

            if (error.Status >= 500)
                logger.LogError(exception, "Ошибка при обработке запроса {Path}", context.Request.Path);

            await WriteProblemAsync(context, error.Status, error.Message);
        }
    }

    private static ApiException InternalError() => new(500, "Не удалось выполнить запрос. Повторите позже.");

    private static bool IsDatabaseUnavailable(Exception exception)
    {
        for (Exception? cause = exception; cause != null; cause = cause.InnerException)
        {
            if (cause is PostgresException pg)
                return pg.SqlState.StartsWith("08") || pg.SqlState is "57P01" or "57P02" or "57P03" or "53300";
            if (cause is NpgsqlException { IsTransient: true })
                return true;
        }
        return false;
    }

    private static ApiException MapDatabaseError(DbUpdateException update, PostgresException pg)
    {
        return pg.SqlState switch
        {
            PostgresErrorCodes.UniqueViolation => ApiException.Conflict(pg.ConstraintName switch
            {
                "IX_TransportRoutes_Number_Direction" => "Маршрут с таким номером и направлением уже есть.",
                "IX_Schedules_RouteId_DepartureTime" => "На это время уже есть отправление по маршруту.",
                _ => "Эта позиция на маршруте уже занята."
            }),
            PostgresErrorCodes.ForeignKeyViolation when update.Entries.Any(e => e.Entity is Stop) =>
                ApiException.Conflict("Остановка используется на маршруте. Сначала удалите её из маршрутов."),
            PostgresErrorCodes.ForeignKeyViolation => ApiException.Conflict("Связанная запись была изменена или удалена."),
            PostgresErrorCodes.CheckViolation => ApiException.Invalid("Нарушены ограничения на значения полей."),
            _ => InternalError()
        };
    }

    public static Task WriteProblemAsync(HttpContext context, int status, string detail)
    {
        var title = status switch
        {
            400 => "Некорректные данные",
            401 => "Требуется ключ администратора",
            404 => "Объект не найден",
            405 => "Метод не поддерживается",
            409 => "Конфликт данных",
            415 => "Неподдерживаемый формат данных",
            500 => "Внутренняя ошибка сервера",
            503 => "Сервис временно недоступен",
            _ => "Ошибка запроса"
        };
        context.Response.StatusCode = status;
        ProblemDetails problem = status == 400
            ? new ValidationProblemDetails(new Dictionary<string, string[]> { ["request"] = [detail] })
            : new ProblemDetails();
        problem.Status = status;
        problem.Title = title;
        problem.Detail = detail;
        return context.Response.WriteAsJsonAsync<object>(problem, options: null,
            contentType: "application/problem+json", cancellationToken: context.RequestAborted);
    }

    public static IActionResult ValidationError(ActionContext context)
    {
        var errors = context.ModelState.Where(pair => pair.Value?.Errors.Count > 0)
            .ToDictionary(pair => pair.Key, pair => pair.Value!.Errors.Select(e =>
                e.Exception == null && !string.IsNullOrEmpty(e.ErrorMessage)
                    && pair.Key != "input" && !pair.Key.StartsWith('$')
                    ? e.ErrorMessage
                    : "Проверьте тип и формат значения или наличие обязательных полей.").ToArray());

        var problem = new ValidationProblemDetails(errors)
        {
            Status = 400,
            Title = "Некорректные данные",
            Detail = "Исправьте указанные поля запроса."
        };
        return new BadRequestObjectResult(problem) { ContentTypes = { "application/problem+json" } };
    }
}
