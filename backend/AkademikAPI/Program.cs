using Microsoft.EntityFrameworkCore;
using AkademikAPI.Data;
using Scalar.AspNetCore;
using AkademikAPI.Models;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);

// Konfiguracja bazy danych PostgreSQL
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
var dataSourceBuilder = new NpgsqlDataSourceBuilder(connectionString);
dataSourceBuilder.MapEnum<UserRole>("user_role");
dataSourceBuilder.MapEnum<RoomPrefix>("room_prefix");
dataSourceBuilder.MapEnum<ReportStatus>("report_status");
var dataSource = dataSourceBuilder.Build();

builder.Services.AddDbContext<AkademikDbContext>(options =>
    options.UseNpgsql(dataSource, npgsqlOptions => {
        npgsqlOptions.MapEnum<UserRole>("user_role");
        npgsqlOptions.MapEnum<RoomPrefix>("room_prefix");
        npgsqlOptions.MapEnum<ReportStatus>("report_status");
    }));

// Konfiguracja CORS pod aplikację frontendową w React (Vite)
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowReact", policy =>
    {
        policy.WithOrigins("http://localhost:5173")
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

builder.Services.AddControllers();
builder.Services.AddOpenApi();

var app = builder.Build();

app.UseCors("AllowReact");

// Inicjalizacja bazy: upewnienie się, że tabele zawierają wymagane kolumny aplikacyjne
using (var scope = app.Services.CreateScope())
{
    try
    {
        var db = scope.ServiceProvider.GetRequiredService<AkademikDbContext>();
        db.Database.ExecuteSqlRaw(
            "ALTER TABLE IF EXISTS equipment_reservation ADD COLUMN IF NOT EXISTS start_time TIME, ADD COLUMN IF NOT EXISTS end_time TIME;"
        );
        db.Database.ExecuteSqlRaw(
            @"ALTER TABLE IF EXISTS fault_report
              ADD COLUMN IF NOT EXISTS title VARCHAR(200),
              ADD COLUMN IF NOT EXISTS location_type VARCHAR(30),
              ADD COLUMN IF NOT EXISTS location VARCHAR(200),
              ADD COLUMN IF NOT EXISTS photo_content_type VARCHAR(100),
              ADD COLUMN IF NOT EXISTS staff_note TEXT;"
        );
    }
    catch
    {
        // Ignorujemy błąd, jeśli baza nie jest jeszcze w pełni podłączona
    }
}

// Dokumentacja OpenAPI / Scalar w trybie deweloperskim
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(options => options.WithOpenApiRoutePattern("/openapi/v1.json"));
}

app.UseHttpsRedirection();
app.MapControllers();
app.Run();
