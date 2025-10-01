using Ocelot.DependencyInjection;
using Ocelot.Middleware;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// Configura o Ocelot para ler o arquivo de rotas
builder.Configuration.AddJsonFile("ocelot.json", optional: false, reloadOnChange: true);

// Lê as configurações do JWT do appsettings.json
var jwtKey = builder.Configuration["Jwt:Key"];
var jwtIssuer = builder.Configuration["Jwt:Issuer"];
var jwtAudience = builder.Configuration["Jwt:Audience"];

// Valida se a chave JWT foi configurada, falhando rapidamente se não foi
if (string.IsNullOrEmpty(jwtKey))
{
    throw new InvalidOperationException("A chave JWT (Jwt:Key) não foi configurada no appsettings.json do ApiGateway");
}

// Configura a autenticação JWT para o Gateway validar o token antes de repassar a requisição
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer("Bearer", options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };
    });

// Adiciona os serviços do Ocelot
builder.Services.AddOcelot();

var app = builder.Build();

// Adiciona o middleware de autenticação ao pipeline
app.UseAuthentication();

// Adiciona o middleware do Ocelot ao pipeline
await app.UseOcelot();

app.Run();