using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Movies.Api.Data;
using Movies.Api.DTO;
using Movies.Api.Models;

namespace Movies.Api.Repository
{
    public class MovieRepository : IMovieRepository
    {
        private readonly MoviesDbContext _context;
        public MovieRepository(MoviesDbContext context)
        {
            _context = context;
        }
                

        public async Task<PagedResult<Movie>> GetPagedAsync(
            MovieQueryRequest request
            , CancellationToken cancellationToken = default)
        {
            IQueryable<Movie> query = _context.Movies
                .AsNoTracking();

            if (!request.IncludeInactive)
            {
                query = query.Where(movie => movie.IsActive);
            }

            if (!string.IsNullOrWhiteSpace(request.Title))
            {
                query = query.Where(movie =>
                    movie.MovieTitle.Contains(request.Title));
            }

            if (!string.IsNullOrWhiteSpace(request.Rating))
            {
                query = query.Where(movie =>
                    movie.MovieRating.Trim() == request.Rating);
            }

            if (request.ReleaseYear.HasValue)
            {
                query = query.Where(movie =>
                    movie.ReleaseYear == request.ReleaseYear.Value);
            }

            query = request.SortBy switch
            {
                MovieSortBy.Title => request.Descending
                    ? query.OrderByDescending(movie => movie.MovieTitle)
                    : query.OrderBy(movie => movie.MovieTitle),

                MovieSortBy.Rating => request.Descending
                    ? query.OrderByDescending(movie => movie.MovieRating)
                    : query.OrderBy(movie => movie.MovieRating),

                MovieSortBy.ReleaseYear => request.Descending
                    ? query.OrderByDescending(movie => movie.ReleaseYear)
                    : query.OrderBy(movie => movie.ReleaseYear),

                _ => request.Descending
                    ? query.OrderByDescending(movie => movie.MovieID)
                    : query.OrderBy(movie => movie.MovieID)
            };

            int totalCount = await query.CountAsync(cancellationToken);

            List<Movie> movies = await query
                .Skip((request.Page - 1) * request.PageSize)
                .Take(request.PageSize)
                .ToListAsync(cancellationToken);

            return new PagedResult<Movie>
            {
                Items = movies,
                TotalCount = totalCount,
                Page = request.Page,
                PageSize = request.PageSize
            };
        }

        public async Task<Movie?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            return await _context.Movies
                .AsNoTracking()
                .FirstOrDefaultAsync(movie => movie.MovieID == id, cancellationToken);
        }

        public async Task<Movie> CreateAsync(Movie movie, CancellationToken cancellationToken = default)
        {
            _context.Movies.Add(movie);

            await _context.SaveChangesAsync();

            return movie;
        }

        public async Task<bool> UpdateAsync(Movie movie, CancellationToken cancellationToken = default)
        {
            Movie? existingMovie = await _context.Movies
                .FirstOrDefaultAsync(m => m.MovieID == movie.MovieID, cancellationToken);

            if (existingMovie == null)
            {
                return false;
            }

            _context.Entry(existingMovie)
                .Property(m => m.RowVersion)
                .OriginalValue = movie.RowVersion;

            existingMovie.MovieTitle = movie.MovieTitle;
            existingMovie.MovieRating = movie.MovieRating;
            existingMovie.ReleaseYear = movie.ReleaseYear;

            await _context.SaveChangesAsync(cancellationToken);

            return true;
        }

        public async Task<bool> SoftDeleteAsync(int id, CancellationToken cancellationToken = default)
        {
            Movie? movie = await _context.Movies
        .FirstOrDefaultAsync(movie => movie.MovieID == id);

            if (movie == null)
            {
                return false;
            }

            movie.IsActive = false;

            await _context.SaveChangesAsync(cancellationToken);

            return true;
        }

        public async Task<bool> ReactivateAsync(int id, CancellationToken cancellationToken = default)
        {
            Movie? movie = await _context.Movies
        .FirstOrDefaultAsync(movie => movie.MovieID == id);

            if (movie == null)
            {
                return false;
            }

            movie.IsActive = true;

            await _context.SaveChangesAsync(cancellationToken);

            return true;
        }
    }
}
