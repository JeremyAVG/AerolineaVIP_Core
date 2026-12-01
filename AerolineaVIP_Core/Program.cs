using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using MongoDB.Driver;
using AerolineaVIP_Core.Data;
using AerolineaVIP_Core.Models;
using AerolineaVIP_Core.Services;

var builder = WebApplication.CreateBuilder(args);

// =====================
// 1. SQL Server: solo Identity (usuarios, roles y login)
// La cadena real esta en user-secrets; appsettings.json solo trae un ejemplo.
// =====================
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// =====================
// 2. MongoDB: datos de la aerolinea
// Lee la seccion "MongoDb" de appsettings.json / user-secrets
// =====================
builder.Services.Configure<MongoDbSettings>(
    builder.Configuration.GetSection("MongoDb"));

builder.Services.AddSingleton<IMongoClient>(sp =>
{
    var settings = sp.GetRequiredService<IOptions<MongoDbSettings>>().Value;
    return new MongoClient(settings.ConnectionString);
});

builder.Services.AddSingleton(sp =>
{
    var settings = sp.GetRequiredService<IOptions<MongoDbSettings>>().Value;
    var client = sp.GetRequiredService<IMongoClient>();
    return client.GetDatabase(settings.DatabaseName);
});

builder.Services.AddSingleton<AerolineaMongoContext>();

// =====================
// 3. Identity con roles (SQL Server)
// =====================
builder.Services.AddDefaultIdentity<IdentityUser>(options =>
{
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = true;
    options.Password.RequiredLength = 8;
    options.SignIn.RequireConfirmedAccount = false;
    options.User.RequireUniqueEmail = true;
})
.AddRoles<IdentityRole>()
.AddEntityFrameworkStores<ApplicationDbContext>();

// =====================
// 3b. Login federado con Google (MOD-13, OAuth 2.0 / OpenID Connect)
// Solo se activa si hay ClientId y ClientSecret en user-secrets; si no, la app arranca igual
// y el boton de Google se muestra deshabilitado.
// =====================
var googleClientId = builder.Configuration["Authentication:Google:ClientId"];
var googleClientSecret = builder.Configuration["Authentication:Google:ClientSecret"];
if (!string.IsNullOrWhiteSpace(googleClientId) && !string.IsNullOrWhiteSpace(googleClientSecret))
{
    builder.Services.AddAuthentication().AddGoogle(opciones =>
    {
        opciones.ClientId = googleClientId;
        opciones.ClientSecret = googleClientSecret;
    });
}

// =====================
// 4. Servicios de la aplicacion (la logica va aqui, no en los controladores)
// =====================
builder.Services.AddScoped<IdentitySeeder>();
builder.Services.AddScoped<CuentaService>();
builder.Services.AddScoped<RolesService>();
builder.Services.AddScoped<VuelosService>();
builder.Services.AddScoped<PasajerosService>();
builder.Services.AddScoped<DashboardService>();
builder.Services.AddScoped<InicioService>();
builder.Services.AddScoped<AdministracionService>();
builder.Services.AddScoped<ReservasService>();
// Pantalla 4: correo simulado para recuperar el acceso (no hay SMTP en el entorno académico)
builder.Services.AddTransient<Microsoft.AspNetCore.Identity.UI.Services.IEmailSender, CorreoSimuladoService>();

builder.Services.AddControllersWithViews(options =>
    options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true);

var app = builder.Build();

// Migraciones de Identity y siembra de roles/usuarios (todo async)
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var context = services.GetRequiredService<ApplicationDbContext>();
        await context.Database.MigrateAsync();
        await services.GetRequiredService<IdentitySeeder>().SembrarAsync();
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "Error al migrar o sembrar la base de datos de Identity.");
    }
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages()
   .WithStaticAssets();

app.Run();
