using BarbeariaApp.Api.Auth;
using BarbeariaApp.Api.Hubs;
using BarbeariaApp.Infrastructure;
using BarbeariaApp.Infrastructure.Dados;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

// Segredos desta máquina, gravados pelo configurar.ps1. O arquivo fica fora do git.
if (builder.Environment.IsDevelopment())
    builder.Configuration.AddJsonFile("appsettings.segredos.local.json", optional: true);

var conexao = builder.Configuration.GetConnectionString("Padrao")
    ?? throw new InvalidOperationException(
        "Defina ConnectionStrings:Padrao (dotnet user-secrets ou variável ConnectionStrings__Padrao).");
var jwt = JwtOpcoes.Ler(builder.Configuration);

builder.Services.AddInfraestrutura(conexao);
builder.Services.AddSingleton(jwt);
builder.Services.AddSingleton<TokenService>();
// O Client ID é público; sem ele o botão do Google simplesmente não aparece.
var googleId = builder.Configuration["Google:ClientId"];
builder.Services.AddSingleton(new GoogleOpcoes(string.IsNullOrWhiteSpace(googleId) ? null : googleId));
builder.Services.AddSingleton<IValidadorGoogle, ValidadorGoogle>();
builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddSignalR();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.MapInboundClaims = false;
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = jwt.Emissor,
            ValidAudience = jwt.Publico,
            IssuerSigningKey = jwt.Chave,
            ClockSkew = TimeSpan.FromMinutes(1),
            NameClaimType = "name",
            RoleClaimType = "role"
        };
    });
builder.Services.AddAuthorization();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(o =>
{
    o.SwaggerDoc("v1", new OpenApiInfo { Title = "Barbearia API", Version = "v1" });
    o.AddSecurityDefinition("bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Cole o token devolvido pelo login."
    });
    o.AddSecurityRequirement(doc => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("bearer", doc)] = []
    });
});

var app = builder.Build();

await DadosIniciais.PrepararAsync(app.Services, app.Configuration);

app.UseExceptionHandler();
app.UseSwagger();
app.UseSwaggerUI();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHub<FilaHub>(FilaHub.Rota);

// O site em Blazor é servido pela própria API: mesma origem, sem CORS.
app.MapStaticAssets();
app.MapFallbackToFile("index.html");

app.Run();

public partial class Program;
