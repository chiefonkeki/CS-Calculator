using CSculator.Models;
using Microsoft.EntityFrameworkCore;

namespace CSculator.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options)
{
    public DbSet<CalculationHistory> CalculationHistory => Set<CalculationHistory>();
}