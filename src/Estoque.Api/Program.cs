using Estoque.Api.Dados;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddScoped<Estoque.Api.Servicos.ServicoDeEstoque>();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<Estoque.Api.Erros.ConflitoHandler>();
builder.Services.AddOpenApi();
builder.Services.AddDbContext<EstoqueContext>(opcoes =>
    opcoes.UseSqlServer(builder.Configuration.GetConnectionString("Estoque")));

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(opcoes => opcoes.SwaggerEndpoint("/openapi/v1.json", "Estoque API v1"));
}

app.UseDefaultFiles();
app.UseStaticFiles();
app.MapControllers();

app.Run();
