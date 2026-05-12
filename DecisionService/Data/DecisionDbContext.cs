using DecisionService.Models;
using Microsoft.EntityFrameworkCore;

namespace DecisionService.Data;

public class DecisionDbContext : DbContext
{
    public DecisionDbContext(DbContextOptions<DecisionDbContext> options) : base(options) { }
    public DbSet<Decision> Decisions { get; set; } = null!;
    public DbSet<DecisionRule> Rules { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<DecisionRule>().HasData(
            new DecisionRule { Id = 1, Name = "ОграничениеЭтажности",
                Description = "Жилое: макс. 30 этажей (СП 54.13330), Коммерческое: макс. 20 этажей, Промышленное: макс. 5 этажей (СП 56.13330)" },
            new DecisionRule { Id = 2, Name = "ОграничениеПлощади",
                Description = "Жилое: макс. 40 000 м², Коммерческое: макс. 80 000 м², Промышленное: макс. 150 000 м²" },
            new DecisionRule { Id = 3, Name = "ПлотностьЗастройки",
                Description = "Площадь на один этаж не должна превышать: Жилое — 3 000 м², Коммерческое — 5 000 м², Промышленное — 30 000 м²" },
            new DecisionRule { Id = 4, Name = "МинимальнаяПлощадь",
                Description = "Минимальная площадь объекта: Жилое — 150 м², Коммерческое — 50 м², Промышленное — 200 м²" },
            new DecisionRule { Id = 5, Name = "АнализРисков",
                Description = "ИИ-оценка совокупного риска: учитывается соотношение этажности к площади, тип застройки и комплексный скоринг (эмуляция нейросетевой модели)" }
        );
    }
}
