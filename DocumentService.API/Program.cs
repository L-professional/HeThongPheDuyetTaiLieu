using System.Text.Json.Serialization;
using DocumentService.API.Data;
using DocumentService.API.Endpoints;
using DocumentService.API.Options;
using DocumentService.API.Services;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;
using Shared.Contracts.Events;

var builder = WebApplication.CreateBuilder(args);

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOpenApi(options =>
{
    options.AddSchemaTransformer((schema, context, _) =>
    {
        var type = Nullable.GetUnderlyingType(context.JsonTypeInfo.Type) ?? context.JsonTypeInfo.Type;
        if (type.IsEnum)
        {
            schema.Type = "string";
            schema.Format = null;
            schema.Enum = Enum.GetNames(type)
                .Select(name => (IOpenApiAny)new OpenApiString(name))
                .ToList();
        }
        return Task.CompletedTask;
    });
});

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is not configured.");

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(connectionString, npgsqlOptions =>
    {
        npgsqlOptions.EnableRetryOnFailure(
            maxRetryCount: 5,
            maxRetryDelay: TimeSpan.FromSeconds(10),
            errorCodesToAdd: null);
    }));

var rabbitMqOptions = builder.Configuration.GetSection(RabbitMqOptions.SectionName).Get<RabbitMqOptions>()
    ?? throw new InvalidOperationException("Configuration section 'RabbitMQ' is missing.");

if (string.IsNullOrWhiteSpace(rabbitMqOptions.Host)
    || string.IsNullOrWhiteSpace(rabbitMqOptions.VirtualHost)
    || string.IsNullOrWhiteSpace(rabbitMqOptions.Username)
    || string.IsNullOrWhiteSpace(rabbitMqOptions.Password))
{
    throw new InvalidOperationException(
        "RabbitMQ configuration (Host, VirtualHost, Username, Password) must be provided.");
}

builder.Services.AddMassTransit(x =>
{
    x.SetKebabCaseEndpointNameFormatter();

    x.UsingRabbitMq((context, cfg) =>
    {
        cfg.Host(rabbitMqOptions.Host, rabbitMqOptions.Port, rabbitMqOptions.VirtualHost, h =>
        {
            h.Username(rabbitMqOptions.Username);
            h.Password(rabbitMqOptions.Password);
        });

        cfg.Publish<DocumentSubmittedEvent>(p => p.Durable = true);
        cfg.Publish<DocumentApprovedEvent>(p => p.Durable = true);
        cfg.Publish<DocumentRejectedEvent>(p => p.Durable = true);

        cfg.ConfigurePublish(p => p.UseExecute(sendContext =>
        {
            sendContext.Durable = true;
        }));

        cfg.UseMessageRetry(r => r.Incremental(3, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(2)));
        cfg.ConfigureEndpoints(context);
    });
});

builder.Services.AddScoped<IDocumentService, DocumentService.API.Services.DocumentService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapGet("/swagger", () => Results.Redirect("/swagger/index.html"))
        .ExcludeFromDescription();
    app.MapGet("/swagger/index.html", () => Results.Content("""
        <!DOCTYPE html>
        <html lang="en">
        <head>
          <meta charset="UTF-8" />
          <meta name="viewport" content="width=device-width, initial-scale=1.0" />
          <title>DocumentService API - Swagger UI</title>
          <link rel="stylesheet" href="https://unpkg.com/swagger-ui-dist@5/swagger-ui.css" />
        </head>
        <body>
          <div id="swagger-ui"></div>
          <script src="https://unpkg.com/swagger-ui-dist@5/swagger-ui-bundle.js"></script>
          <script>
            window.onload = () => {
              window.ui = SwaggerUIBundle({
                url: '/openapi/v1.json',
                dom_id: '#swagger-ui',
                deepLinking: true
              });
            };
          </script>
        </body>
        </html>
        """, "text/html"))
        .ExcludeFromDescription();
}

app.UseHttpsRedirection();

app.MapDocumentEndpoints();

app.Run();
