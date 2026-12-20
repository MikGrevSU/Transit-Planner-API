using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
using TransitPlanner.API.Data;
using TransitPlanner.API.Interfaces.Repositories;
using TransitPlanner.API.Interfaces.Services;
using TransitPlanner.API.Middleware;
using TransitPlanner.API.Repositories;
using TransitPlanner.API.Services;
using TransitPlanner.API.Swagger;

var builder = WebApplication.CreateBuilder(args);
var services = builder.Services;
var connection = builder.Configuration.GetConnectionString("DefaultConnection");
services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connection));
services.AddScoped<IStopRepository, StopRepository>();
services.AddScoped<IStopService, StopService>();
services.AddScoped<IRouteRepository, RouteRepository>();
services.AddScoped<IRouteService, RouteService>();
services.AddScoped<IRouteStopRepository, RouteStopRepository>();
services.AddScoped<IRouteStopService, RouteStopService>();
services.AddScoped<IScheduleRepository, ScheduleRepository>();
services.AddScoped<IScheduleService, ScheduleService>();
services.AddScoped<IJourneyRepository, JourneyRepository>();
services.AddScoped<IJourneyPlannerService, JourneyPlannerService>();
services.AddSingleton(TimeProvider.System);
services.AddOptions<JourneyOptions>().BindConfiguration("JourneyPlanner")
    .Validate(o => o.AlmatyUtcOffset.TotalHours is >= -14 and <= 14 &&
        o.AlmatyUtcOffset.Ticks % TimeSpan.TicksPerMinute == 0, "Некорректное смещение времени Алматы.")
    .Validate(o => o.MinimumTransferMinutes is >= 0 and < 1440,
        "Минимальное время пересадки должно быть от 0 до 1439 минут.")
    .ValidateOnStart();

services.AddControllers(options =>
{
    options.OutputFormatters.RemoveType<Microsoft.AspNetCore.Mvc.Formatters.StringOutputFormatter>();
    options.ModelBindingMessageProvider.SetAttemptedValueIsInvalidAccessor(
        (_, field) => $"Проверьте значение поля {field}.");
    options.ModelBindingMessageProvider.SetNonPropertyAttemptedValueIsInvalidAccessor(
        _ => "Неверный формат параметра.");
    options.ModelBindingMessageProvider.SetValueIsInvalidAccessor(
        _ => "Недопустимое значение параметра.");
    options.ModelBindingMessageProvider.SetValueMustNotBeNullAccessor(
        _ => "Укажите значение параметра.");
    options.ModelBindingMessageProvider.SetMissingRequestBodyRequiredValueAccessor(
        () => "Передайте тело запроса в формате JSON.");
    options.ModelMetadataDetailsProviders.Add(new Microsoft.AspNetCore.Mvc.ModelBinding.Metadata.SystemTextJsonValidationMetadataProvider());
}).AddJsonOptions(options => options.AllowInputFormatterExceptionMessages = false)
.ConfigureApiBehaviorOptions(options =>
{
    options.InvalidModelStateResponseFactory = ErrorMiddleware.ValidationError;
    options.SuppressMapClientErrors = true;
});
services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Transit Planner API",
        Version = "v1",
        Description = "Планирование поездок по Алматы, остановки и расписание. Данные учебные. " +
                      "Чтение открыто. Для изменений нажмите Authorize и введите ключ администратора."
    });
    options.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, "TransitPlanner.API.xml"));
    options.AddSecurityDefinition("ApiKey", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.ApiKey,
        In = ParameterLocation.Header,
        Name = "X-API-Key",
        Description = "Введите ключ без префикса."
    });
    options.OperationFilter<ApiOperationFilter>();
});

var trusted = builder.Configuration.GetSection("Cors:TrustedOrigins").Get<string[]>() ?? [];
services.AddCors(options =>
{
    options.AddPolicy("PublicRead", policy => policy.AllowAnyOrigin().WithMethods("GET").AllowAnyHeader());
    options.AddPolicy("TrustedWrite", policy => policy.WithOrigins(trusted)
        .WithMethods("POST", "PUT", "PATCH", "DELETE")
        .WithHeaders("Content-Type", "X-API-Key").WithExposedHeaders("Location"));
});

var app = builder.Build();
if (args.Contains("--seed"))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await DemoSeeder.SeedAsync(db, app.Lifetime.ApplicationStopping);
    return;
}

app.UseMiddleware<ErrorMiddleware>();
app.UseStatusCodePages(status => ErrorMiddleware.WriteProblemAsync(status.HttpContext,
    status.HttpContext.Response.StatusCode, "Проверьте адрес, метод и формат запроса."));
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseSwagger();
app.UseSwaggerUI(options => options.SwaggerEndpoint("/swagger/v1/swagger.json", "Transit Planner API v1"));
app.UseRouting();

// Для предварительного запроса браузера учитываем метод будущей операции.
app.UseWhen(context => IsRead(context.Request), branch => branch.UseCors("PublicRead"));
app.UseWhen(context => !IsRead(context.Request), branch => branch.UseCors("TrustedWrite"));
app.UseMiddleware<ApiKeyMiddleware>();
app.MapControllers();
app.Run();

static bool IsRead(HttpRequest request) =>
    HttpMethods.IsGet(request.Method) ||
    (HttpMethods.IsOptions(request.Method) && request.Headers.AccessControlRequestMethod == "GET");
