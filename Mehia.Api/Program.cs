using System.Text.Json.Serialization;
using Mehia.Api.Endpoints;
using Mehia.Api.Middleware;
using Mehia.Application.Services;
using Mehia.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("MehiaDatabase")
    ?? throw new InvalidOperationException("Falta la cadena de conexión 'MehiaDatabase'.");

builder.Services.AddDbContext<DB_MehiaDbContext>(options =>
    options.UseNpgsql(connectionString));

builder.Services.AddScoped<ICatalogService, CatalogService>();

builder.Services.AddValidation();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();

builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseHttpsRedirection();

app.MapCatalogEndpoints();

app.Run();
