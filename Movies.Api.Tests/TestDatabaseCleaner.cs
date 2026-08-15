using Microsoft.EntityFrameworkCore;
using Movies.Api.Data;

namespace Movies.Api.Tests
{
    public static class TestDatabaseCleaner
    {
        public static async Task ClearMoviesAsync(MoviesDbContext context, CancellationToken cancellationToken = default)
        {
            context.Movies.RemoveRange(context.Movies);
            await context.SaveChangesAsync(cancellationToken);

            await context.Database.ExecuteSqlRawAsync("DBCC CHECKIDENT ('tblMovie', RESEED, 0)", cancellationToken);
        }
    }
}
