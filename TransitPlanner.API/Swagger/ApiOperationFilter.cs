using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace TransitPlanner.API.Swagger;

public class ApiOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        var action = context.MethodInfo.Name;
        var controller = context.ApiDescription.ActionDescriptor.RouteValues["controller"];
        if (context.ApiDescription.HttpMethod != "GET")
        {
            operation.Security =
            [
                new OpenApiSecurityRequirement
                {
                    [new OpenApiSecuritySchemeReference("ApiKey", context.Document)] = []
                }
            ];
            AddError(401, "Ключ администратора отсутствует, неверен или не настроен.");
            if (controller == "Admin")
                return;
            AddError(409, "Дубликат, конфликт связей или нарушение порядка удаления.");
        }

        AddError(400, "Неверный формат запроса или недопустимые значения полей.");
        if (action is "GetById" or "Update" or "Delete" or "Plan" or "Departures" or "GetRoutes" or "GetSchedule"
            || controller == "RouteStops" ||
            (controller == "Schedules" && action == "Create"))
            AddError(404, "Запись или связанный объект не найдены.");
        if (operation.RequestBody is OpenApiRequestBody body)
        {
            body.Required = true;
            body.Content!["application/json"].Example = controller switch
            {
                "Stops" => new JsonObject { ["name"] = "Учебная остановка", ["latitude"] = 43.24, ["longitude"] = 76.91 },
                "Routes" => new JsonObject { ["number"] = "101", ["name"] = "Учебный маршрут", ["direction"] = "К центру", ["isActive"] = true },
                "RouteStops" => new JsonObject { ["stopId"] = 1, ["stopOrder"] = 1, ["minutesFromStart"] = 0 },
                "Schedules" => new JsonObject { ["routeId"] = 1, ["departureTime"] = "07:15:00" },
                _ => null
            };
            AddError(415, "Передайте тело запроса как application/json.");
        }
        AddError(500, "Внутренняя ошибка сервера.");
        AddError(503, "База данных временно недоступна.");

        void AddError(int status, string description)
        {
            var type = status == 400 ? typeof(ValidationProblemDetails) : typeof(ProblemDetails);
            operation.Responses![status.ToString()] = new OpenApiResponse
            {
                Description = description,
                Content = new Dictionary<string, OpenApiMediaType>
                {
                    ["application/problem+json"] = new()
                    {
                        Schema = context.SchemaGenerator.GenerateSchema(type, context.SchemaRepository)
                    }
                }
            };
        }
    }
}
