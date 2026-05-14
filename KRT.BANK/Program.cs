using KRT.BANK.Application.Interfaces.Messaging;
using KRT.BANK.Application.Interfaces.Repositories;
using KRT.BANK.Application.Interfaces.Services;
using KRT.BANK.Application.Services;
using KRT.BANK.Infrastructure.Data;
using KRT.BANK.Infrastructure.Repositories;
using KRT.BANK.Infrastructure.Messaging;
using Microsoft.EntityFrameworkCore;
using KRT.BANK.Infrastructure.Messaging.Interface;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.Configure<RabbitMqSettings>(
    builder.Configuration.GetSection("RabbitMq"));
builder.Services.AddScoped<IAccountRepository, AccountRepository>();
builder.Services.AddScoped<IAccountService, AccountService>();
builder.Services.AddScoped<IRabbitMqPublisher, RabbitMqPublisher>();
builder.Services.AddScoped<IEventDispatcher, RabbitMqEventDispatcher>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
