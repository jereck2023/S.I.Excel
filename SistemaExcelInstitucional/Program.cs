using Microsoft.EntityFrameworkCore;
using SistemaExcelInstitucional.Data;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorPages();

builder.Services.AddSession();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(options =>
{
    options.ValueCountLimit = int.MaxValue;
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthorization();

app.UseSession();

app.Use(async (context, next) =>
{
    var ruta = context.Request.Path.Value;

    // Permitir acceso al login y archivos estáticos
    if (ruta.StartsWith("/Login") || ruta.StartsWith("/css") || ruta.StartsWith("/js") || ruta.StartsWith("/lib"))
    {
        await next();
        return;
    }

    var usuario = context.Session.GetString("Usuario");

    if (usuario == null)
    {
        context.Response.Redirect("/Login/Login");
        return;
    }

    await next();
});


app.MapRazorPages();

app.Run();
