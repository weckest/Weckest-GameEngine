using Microsoft.EntityFrameworkCore;
using Weckest.Game;

public class GameDbContext : DbContext
{
    public DbSet<RoomEvent> RoomEvents { get; set; }
    public DbSet<Parameter> Parameters { get; set; }
    public DbSet<Output> Outputs { get; set; }
    public DbSet<Weckest.Game.System> Systems { get; set; }
    public DbSet<Weckest.Game.Action> Actions { get; set; }
    public DbSet<InputActionContext> InputActionContexts { get; set; }
    public GameDbContext(DbContextOptions options) : base(options)
    {
    }

    protected override void OnModelCreating(
        ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
    }
}