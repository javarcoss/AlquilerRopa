using AlquilerRopa.Components;
using AlquilerRopa.Data;
using AlquilerRopa.Models;
using AlquilerRopa.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Componentes Blazor
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddRazorPages();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddHttpContextAccessor();

// Autenticación
builder.Services
    .AddAuthentication(
        CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(opciones =>
    {
        opciones.LoginPath = "/login";
        opciones.AccessDeniedPath = "/login";
        opciones.ExpireTimeSpan = TimeSpan.FromHours(8);
        opciones.SlidingExpiration = true;
        opciones.Cookie.Name = "AlquilerRopa.Sesion";
    });

builder.Services.AddAuthorization();

// Conexión con MySQL
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
    throw new InvalidOperationException("Configura ConnectionStrings__DefaultConnection antes de iniciar la aplicación.");

builder.Services.AddDbContextFactory<ApplicationDbContext>(
    options =>
        options.UseMySql(
            connectionString,
            ServerVersion.AutoDetect(connectionString)
        )
);

// Almacenamiento en base de datos
builder.Services.AddScoped(
    typeof(DatabaseStore<>),
    typeof(DatabaseStore<>)
);

// Servicios de negocio
builder.Services.AddScoped<UsuarioService>();
builder.Services.AddScoped<CategoriaService>();
builder.Services.AddScoped<PrendaService>();
builder.Services.AddScoped<AlquilerService>();

var app = builder.Build();

// Crear usuario administrador y categorías iniciales
await SembradorInicial.EjecutarAsync(app.Services);

// Pipeline HTTP
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler(
        "/Error",
        createScopeForErrors: true
    );

    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();

app.UseAntiforgery();

app.MapRazorPages();

app.MapPost("/logout", async (HttpContext contexto) =>
{
    await contexto.SignOutAsync(
        CookieAuthenticationDefaults.AuthenticationScheme
    );

    return Results.Redirect("/login");
});

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
