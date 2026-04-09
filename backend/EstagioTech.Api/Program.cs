using EstagioTech.Api.Crawlers;
using EstagioTech.Api.Data;
using EstagioTech.Api.Services;
using EstagioTech.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Banco de dados
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

// Controllers
builder.Services.AddControllers();

// Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Services
builder.Services.AddScoped<IJobService, JobService>();
builder.Services.AddScoped<ICrawlerService, CrawlerService>();

// Crawlers
builder.Services.AddHttpClient<ProgramathorCrawler>();
builder.Services.AddScoped<ICrawlerProvider, ProgramathorCrawler>();
builder.Services.AddHttpClient<NubeCrawler>();
builder.Services.AddScoped<ICrawlerProvider, NubeCrawler>();

// CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy
            .AllowAnyOrigin()
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

var app = builder.Build();

// Cria banco se não existir
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
}

// Pipeline
app.UseSwagger();
app.UseSwaggerUI();

app.UseCors("AllowFrontend");

app.UseAuthorization();

app.MapControllers();

app.Run();