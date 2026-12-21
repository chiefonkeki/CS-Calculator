using CSculator.Services;
using CSculator.Services.Discrete;
using CSculator.Services.Library;
using CSculator.Services.Logic;
using CSculator.Services.NumTheory;
using CSculator.Services.Parsing;
using CSculator.Services.Programmer;
using CSculator.Services.Sets;
using CSculator.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// Scientific engine.
builder.Services.AddSingleton<ITokenizer, Tokenizer>();
builder.Services.AddSingleton<IMathLibrary, StandardMathLibrary>();
builder.Services.AddSingleton<ICalculator, Calculator>();

// Sets. SetMemory must be registered before SetCalculator, which depends on it.
builder.Services.AddSingleton<SetMemory>();
builder.Services.AddSingleton<ISetCalculator, SetCalculator>();

// Base modes (binary, octal, decimal, hexadecimal).
builder.Services.AddSingleton<IProgrammerCalculator, ProgrammerCalculator>();

// Discrete, number theory, logic, and truth table.
builder.Services.AddSingleton<IDiscreteCalculator, DiscreteCalculator>();
builder.Services.AddSingleton<INumTheoryCalculator, NumTheoryCalculator>();
builder.Services.AddSingleton<ILogicCalculator, LogicCalculator>();
builder.Services.AddSingleton<ITruthTableCalculator, TruthTableCalculator>();
builder.Services.AddSingleton<ILogicCircuitService, LogicCircuitService>();

// History (database and client identity).
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddIdentity<IdentityUser, IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IClientIdProvider, ClientIdProvider>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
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

app.Run();