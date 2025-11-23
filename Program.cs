using CartService.Services;
using StackExchange.Redis;

var builder = WebApplication.CreateBuilder(args);

// Récupérer la connection string
var redisConnectionString = builder.Configuration.GetConnectionString("Redis") ?? "localhost:6379";

// 1. Redis Cache pour la distribution (optionnel)
builder.Services.AddStackExchangeRedisCache(options =>
{
    options.Configuration = redisConnectionString;
    options.InstanceName = "CartService_";
});

// 2. MULTIPLEXER - Parser correctement la connection string Azure
builder.Services.AddSingleton<IConnectionMultiplexer>(sp =>
{
    try
    {
        // Utiliser ConfigurationOptions.Parse pour parser la connection string complète
        var configOptions = ConfigurationOptions.Parse(redisConnectionString);
        configOptions.AbortOnConnectFail = false;
        configOptions.ConnectRetry = 10;
        configOptions.ReconnectRetryPolicy = new ExponentialRetry(1000);

        return ConnectionMultiplexer.Connect(configOptions);
    }
    catch (Exception ex)
    {
        var logger = sp.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "Erreur de connexion à Redis: {ConnectionString}", redisConnectionString);
        throw;
    }
});

// 3. Service + API
builder.Services.AddScoped<RedisCartService>();
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Enlever HTTPS redirect si pas de certificat configuré
// app.UseHttpsRedirection();

app.UseAuthorization();
app.MapControllers();

app.Run();