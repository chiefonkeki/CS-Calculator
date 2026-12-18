using CSculator.Services;
using CSculator.Services.Library;
using CSculator.Services.Parsing;
using CSculator.Services.Sets;
using CSculator.Services.Discrete;
using CSculator.Services.NumTheory;
using CSculator.Services.Logic;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// Calculator services. They are stateless, so one instance can be shared.
builder.Services.AddSingleton<ITokenizer, Tokenizer>();
builder.Services.AddSingleton<IMathLibrary, StandardMathLibrary>();
builder.Services.AddSingleton<ICalculator, Calculator>();
builder.Services.AddSingleton<ISetCalculator, SetCalculator>();
builder.Services.AddSingleton<IDiscreteCalculator, DiscreteCalculator>();
builder.Services.AddSingleton<INumTheoryCalculator, NumTheoryCalculator>();
builder.Services.AddSingleton<ILogicCalculator, LogicCalculator>();
builder.Services.AddSingleton<ITruthTableCalculator, TruthTableCalculator>();
builder.Services.AddSingleton<IBooleanCalculator, BooleanCalculator>();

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

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Calculator}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();