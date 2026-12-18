using Estoque.Api.Dados;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddDbContext<EstoqueContext>(opcoes =>
    opcoes.UseSqlServer(builder.Configuration.GetConnectionString("Estoque")));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(opcoes => opcoes.SwaggerEndpoint("/openapi/v1.json", "Estoque API v1"));
}

app.MapControllers();

app.Run();
