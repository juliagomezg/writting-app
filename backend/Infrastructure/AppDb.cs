using Microsoft.EntityFrameworkCore;
using writing_app.Backend.Models;

namespace writing_app.Backend.Infrastructure;

public class AppDb : DbContext
{
    public AppDb(DbContextOptions<AppDb> options) : base(options) { }

    public DbSet<Project> Projects => Set<Project>();
    public DbSet<Note> Notes => Set<Note>();
    public DbSet<Character> Characters => Set<Character>();
    public DbSet<WritingReference> References => Set<WritingReference>();
    public DbSet<AudioNote> AudioNotes => Set<AudioNote>();
    public DbSet<Chapter> Chapters => Set<Chapter>();

    protected override void ConfigureConventions(ModelConfigurationBuilder b)
    {
        b.Properties<Guid>()
         .HaveConversion<Microsoft.EntityFrameworkCore.Storage.ValueConversion.GuidToStringConverter>();
    }
}
