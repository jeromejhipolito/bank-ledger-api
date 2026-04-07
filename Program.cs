using Microsoft.EntityFrameworkCore;
using BankLedger.Data;
using BankLedger.Services;

var builder = WebApplication.CreateBuilder(args);

// === SERVICE REGISTRATION (like Laravel's AppServiceProvider::register) ===

// Register DbContext with SQL Server connection
// In Laravel: this is your DB_CONNECTION + DB_HOST + DB_DATABASE in .env
builder.Services.AddDbContext<LedgerDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Register AccountService in DI container
// In Laravel: $this->app->bind(AccountService::class)
// "Scoped" = one instance per HTTP request (like Laravel's singleton per request)
builder.Services.AddScoped<AccountService>();

builder.Services.AddControllers();
builder.Services.AddOpenApi();

// CORS — allow Next.js frontend to call this API
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins("http://localhost:3000")
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

var app = builder.Build();

// === MIDDLEWARE PIPELINE (like Laravel's app/Http/Kernel.php) ===
// Order matters! Just like Laravel middleware priority

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors();                  // Like: CORS middleware
app.UseAuthorization();         // Like: auth middleware
app.MapControllers();           // Like: Route::apiResource auto-discovery

// Auto-create database on startup (dev only)
// Like: php artisan migrate on every boot
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<LedgerDbContext>();
    db.Database.EnsureCreated();
}

app.Run();
