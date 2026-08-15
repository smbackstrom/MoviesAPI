using Microsoft.EntityFrameworkCore;
using Movies.Api.Models;

namespace Movies.Api.Data
{
    public class MoviesDbContext : DbContext
    {
        public MoviesDbContext(DbContextOptions<MoviesDbContext> options)
            : base(options)
        {
        }

        public DbSet<Movie> Movies { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Movie>(entity =>
            {
                entity.ToTable("tblMovie");

                entity.HasKey(movie => movie.MovieID);

                entity.Property(movie => movie.MovieID)
                    .ValueGeneratedOnAdd();

                entity.Property(movie => movie.MovieTitle)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(movie => movie.MovieRating)
                    .HasMaxLength(5);

                entity.Property(movie => movie.ReleaseYear);

                entity.Property(movie => movie.IsActive);

                entity.Property(movie => movie.RowVersion)
                    .IsRowVersion();
            });
        }
    }
}
