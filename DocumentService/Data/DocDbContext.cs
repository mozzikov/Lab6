using DocumentService.Models;
using Microsoft.EntityFrameworkCore;

namespace DocumentService.Data;

public class DocDbContext : DbContext
{
    public DocDbContext(DbContextOptions<DocDbContext> options) : base(options) { }
    public DbSet<Document> Documents { get; set; } = null!;
    public DbSet<DocumentStorage> Storages { get; set; } = null!;
}
