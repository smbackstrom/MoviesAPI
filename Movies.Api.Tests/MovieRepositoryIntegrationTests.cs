using Microsoft.EntityFrameworkCore;
using Movies.Api.Data;
using Movies.Api.DTO;
using Movies.Api.Models;
using Movies.Api.Repository;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Movies.Api.Tests
{
    [Collection("DatabaseTests")]
    public class MovieRepositoryIntegrationTests : IDisposable
    {
        private readonly MoviesDbContext _context;
        private readonly MovieRepository _repository;

        public MovieRepositoryIntegrationTests()
        {
            DbContextOptions<MoviesDbContext> options =
                new DbContextOptionsBuilder<MoviesDbContext>()
                    .UseSqlServer(
                        "Server=SBCOMPUTER;Database=MoviesDB_Test;Trusted_Connection=True;TrustServerCertificate=True;")
                    .Options;

            _context = new MoviesDbContext(options);

            _repository = new MovieRepository(_context);
        }

        public void Dispose()
        {
            _context.Dispose();
        }

        [Fact]
        public async Task GetByIdAsync_WhenMovieExists_ReturnsMovie()
        {
            await TestDatabaseCleaner.ClearMoviesAsync(_context);

            // Arrange
            Movie movie = new Movie
            {
                MovieTitle = "Integration Test Movie",
                MovieRating = "PG   ",
                ReleaseYear = 2020,
                IsActive = true
            };

            _context.Movies.Add(movie);
            await _context.SaveChangesAsync();

            int movieId = movie.MovieID;

            // Act
            Movie? result = await _repository.GetByIdAsync(
                movieId,
                CancellationToken.None);

            // Assert
            Assert.NotNull(result);

            Assert.Equal(movieId, result.MovieID);
            Assert.Equal("Integration Test Movie", result.MovieTitle);
            Assert.Equal("PG   ", result.MovieRating);
            Assert.Equal(2020, result.ReleaseYear);
            Assert.True(result.IsActive);
            Assert.NotEmpty(result.RowVersion);
        }

        [Fact]
        public async Task GetByIdAsync_WhenMovieDoesNotExist_ReturnsNull()
        {
            await TestDatabaseCleaner.ClearMoviesAsync(_context);

            // Act
            Movie? result = await _repository.GetByIdAsync(
                int.MaxValue,
                CancellationToken.None);

            // Assert
            Assert.Null(result);
        }

        [Fact]
        public async Task CreateAsync_WhenMovieIsValid_CreatesMovie()
        {
            // Arrange
            await TestDatabaseCleaner.ClearMoviesAsync(_context);

            Movie movie = new Movie
            {
                MovieTitle = "Jaws",
                MovieRating = "PG   ",
                ReleaseYear = 1975,
                IsActive = true
            };

            // Act
            Movie result = await _repository.CreateAsync(
                movie,
                CancellationToken.None);

            // Assert
            Assert.Equal(1, result.MovieID);
            Assert.Equal("Jaws", result.MovieTitle);
            Assert.NotEmpty(result.RowVersion);

            Movie? databaseMovie = await _context.Movies
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    m => m.MovieID == result.MovieID);

            Assert.NotNull(databaseMovie);
            Assert.Equal("Jaws", databaseMovie.MovieTitle);
            Assert.Equal("PG   ", databaseMovie.MovieRating);
            Assert.Equal(1975, databaseMovie.ReleaseYear);
            Assert.True(databaseMovie.IsActive);
        }

        [Fact]
        public async Task UpdateAsync_WhenMovieExists_UpdatesMovie()
        {
            // Arrange
            await TestDatabaseCleaner.ClearMoviesAsync(_context);

            Movie movie = new Movie
            {
                MovieTitle = "The Goonies",
                MovieRating = "PG   ",
                ReleaseYear = 1985,
                IsActive = true
            };

            _context.Movies.Add(movie);
            await _context.SaveChangesAsync();

            byte[] originalRowVersion = movie.RowVersion.ToArray();

            Movie updatedMovie = new Movie
            {
                MovieID = movie.MovieID,
                MovieTitle = "The Goonies Updated",
                MovieRating = "PG-13",
                ReleaseYear = 1985,
                RowVersion = originalRowVersion
            };

            // Act
            bool result = await _repository.UpdateAsync(
                updatedMovie,
                CancellationToken.None);

            // Assert
            Assert.True(result);

            Movie? databaseMovie = await _context.Movies
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    m => m.MovieID == movie.MovieID);

            Assert.NotNull(databaseMovie);

            Assert.Equal(
                "The Goonies Updated",
                databaseMovie.MovieTitle);

            Assert.Equal("PG-13", databaseMovie.MovieRating);
            Assert.Equal(1985, databaseMovie.ReleaseYear);

            Assert.False(
                originalRowVersion.SequenceEqual(
                    databaseMovie.RowVersion));
        }

        [Fact]
        public async Task UpdateAsync_WhenRowVersionIsStale_ThrowsConcurrencyException()
        {
            // Arrange
            await TestDatabaseCleaner.ClearMoviesAsync(_context);

            Movie movie = new Movie
            {
                MovieTitle = "The Goonies",
                MovieRating = "PG   ",
                ReleaseYear = 1985,
                IsActive = true
            };

            _context.Movies.Add(movie);
            await _context.SaveChangesAsync();

            // This represents the RowVersion originally given to a client.
            byte[] staleRowVersion = movie.RowVersion.ToArray();

            // First update succeeds using the original RowVersion.
            Movie firstUpdate = new Movie
            {
                MovieID = movie.MovieID,
                MovieTitle = "The Goonies",
                MovieRating = "PG-13",
                ReleaseYear = 1985,
                RowVersion = staleRowVersion
            };

            bool updated = await _repository.UpdateAsync(
                firstUpdate,
                CancellationToken.None);

            Assert.True(updated);

            // Second client still has the old RowVersion.
            Movie staleUpdate = new Movie
            {
                MovieID = movie.MovieID,
                MovieTitle = "The Goonies Changed",
                MovieRating = "PG   ",
                ReleaseYear = 1985,
                RowVersion = staleRowVersion
            };

            // Act + Assert
            await Assert.ThrowsAsync<DbUpdateConcurrencyException>(
                () => _repository.UpdateAsync(
                    staleUpdate,
                    CancellationToken.None));
        }

        [Fact]
        public async Task SoftDeleteAsync_WhenMovieExists_SetsIsActiveFalse()
        {
            // Arrange
            await TestDatabaseCleaner.ClearMoviesAsync(_context);

            Movie movie = new Movie
            {
                MovieTitle = "Jaws",
                MovieRating = "PG   ",
                ReleaseYear = 1975,
                IsActive = true
            };

            _context.Movies.Add(movie);
            await _context.SaveChangesAsync();

            // Act
            bool result = await _repository.SoftDeleteAsync(
                movie.MovieID,
                CancellationToken.None);

            // Assert
            Assert.True(result);

            Movie? databaseMovie = await _context.Movies
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.MovieID == movie.MovieID);

            Assert.NotNull(databaseMovie);
            Assert.False(databaseMovie.IsActive);
        }

        [Fact]
        public async Task SoftDeleteAsync_WhenMovieDoesNotExist_ReturnsFalse()
        {
            // Arrange
            await TestDatabaseCleaner.ClearMoviesAsync(_context);

            // Act
            bool result = await _repository.SoftDeleteAsync(
                999,
                CancellationToken.None);

            // Assert
            Assert.False(result);
        }

        [Fact]
        public async Task ReactivateAsync_WhenMovieIsInactive_SetsIsActiveTrue()
        {
            // Arrange
            await TestDatabaseCleaner.ClearMoviesAsync(_context);

            Movie movie = new Movie
            {
                MovieTitle = "Jaws",
                MovieRating = "PG   ",
                ReleaseYear = 1975,
                IsActive = false
            };

            _context.Movies.Add(movie);
            await _context.SaveChangesAsync();

            // Act
            bool result = await _repository.ReactivateAsync(
                movie.MovieID,
                CancellationToken.None);

            // Assert
            Assert.True(result);

            Movie? databaseMovie = await _context.Movies
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.MovieID == movie.MovieID);

            Assert.NotNull(databaseMovie);
            Assert.True(databaseMovie.IsActive);
        }

        [Fact]
        public async Task ReactivateAsync_WhenMovieDoesNotExist_ReturnsFalse()
        {
            // Arrange
            await TestDatabaseCleaner.ClearMoviesAsync(_context);

            // Act
            bool result = await _repository.ReactivateAsync(
                999,
                CancellationToken.None);

            // Assert
            Assert.False(result);
        }

        [Fact]
        public async Task GetPagedAsync_ReturnsCorrectPage()
        {
            // Arrange
            await TestDatabaseCleaner.ClearMoviesAsync(_context);

            List<Movie> movies =
            [
                new() { MovieTitle = "Movie 1", MovieRating = "PG   ", ReleaseYear = 2001, IsActive = true },
                new() { MovieTitle = "Movie 2", MovieRating = "PG   ", ReleaseYear = 2002, IsActive = true },
                new() { MovieTitle = "Movie 3", MovieRating = "PG   ", ReleaseYear = 2003, IsActive = true },
                new() { MovieTitle = "Movie 4", MovieRating = "PG   ", ReleaseYear = 2004, IsActive = true },
                new() { MovieTitle = "Movie 5", MovieRating = "PG   ", ReleaseYear = 2005, IsActive = true }
                    ];

            _context.Movies.AddRange(movies);
            await _context.SaveChangesAsync();

            MovieQueryRequest request = new()
            {
                Page = 2,
                PageSize = 2,
                SortBy = MovieSortBy.MovieID
            };

            // Act
            PagedResult<Movie> result =
                await _repository.GetPagedAsync(
                    request,
                    CancellationToken.None);

            // Assert
            Assert.Equal(5, result.TotalCount);
            Assert.Equal(3, result.TotalPages);
            Assert.Equal(2, result.Page);
            Assert.Equal(2, result.PageSize);

            Assert.True(result.HasPreviousPage);
            Assert.True(result.HasNextPage);

            Assert.Equal(2, result.Items.Count);

            Assert.Equal("Movie 3", result.Items[0].MovieTitle);
            Assert.Equal("Movie 4", result.Items[1].MovieTitle);
        }

        [Fact]
        public async Task GetPagedAsync_WhenIncludeInactiveIsFalse_ReturnsOnlyActiveMovies()
        {
            // Arrange
            await TestDatabaseCleaner.ClearMoviesAsync(_context);

            _context.Movies.AddRange(
                new Movie
                {
                    MovieTitle = "Active Movie 1",
                    MovieRating = "PG   ",
                    ReleaseYear = 2001,
                    IsActive = true
                },
                new Movie
                {
                    MovieTitle = "Inactive Movie",
                    MovieRating = "PG   ",
                    ReleaseYear = 2002,
                    IsActive = false
                },
                new Movie
                {
                    MovieTitle = "Active Movie 2",
                    MovieRating = "PG   ",
                    ReleaseYear = 2003,
                    IsActive = true
                });

            await _context.SaveChangesAsync();

            MovieQueryRequest request = new()
            {
                IncludeInactive = false,
                Page = 1,
                PageSize = 10
            };

            // Act
            PagedResult<Movie> result =
                await _repository.GetPagedAsync(
                    request,
                    CancellationToken.None);

            // Assert
            Assert.Equal(2, result.TotalCount);
            Assert.Equal(2, result.Items.Count);

            Assert.All(
                result.Items,
                movie => Assert.True(movie.IsActive));
        }

        [Fact]
        public async Task GetPagedAsync_WhenIncludeInactiveIsTrue_ReturnsActiveAndInactiveMovies()
        {
            // Arrange
            await TestDatabaseCleaner.ClearMoviesAsync(_context);

            _context.Movies.AddRange(
                new Movie
                {
                    MovieTitle = "Active Movie",
                    MovieRating = "PG   ",
                    ReleaseYear = 2001,
                    IsActive = true
                },
                new Movie
                {
                    MovieTitle = "Inactive Movie",
                    MovieRating = "PG   ",
                    ReleaseYear = 2002,
                    IsActive = false
                });

            await _context.SaveChangesAsync();

            MovieQueryRequest request = new()
            {
                IncludeInactive = true,
                Page = 1,
                PageSize = 10
            };

            // Act
            PagedResult<Movie> result =
                await _repository.GetPagedAsync(
                    request,
                    CancellationToken.None);

            // Assert
            Assert.Equal(2, result.TotalCount);
            Assert.Equal(2, result.Items.Count);

            Assert.Contains(
                result.Items,
                movie => movie.IsActive);

            Assert.Contains(
                result.Items,
                movie => !movie.IsActive);
        }

        [Fact]
        public async Task GetPagedAsync_WhenTitleFilterProvided_ReturnsMatchingMovies()
        {
            await TestDatabaseCleaner.ClearMoviesAsync(_context);

            _context.Movies.AddRange(
                new Movie { MovieTitle = "The Goonies", MovieRating = "PG   ", ReleaseYear = 1985, IsActive = true },
                new Movie { MovieTitle = "Ghostbusters", MovieRating = "PG   ", ReleaseYear = 1984, IsActive = true });

            await _context.SaveChangesAsync();

            MovieQueryRequest request = new()
            {
                Title = "Goon",
                Page = 1,
                PageSize = 10
            };

            PagedResult<Movie> result =
                await _repository.GetPagedAsync(request, CancellationToken.None);

            Assert.Single(result.Items);
            Assert.Equal("The Goonies", result.Items[0].MovieTitle);
        }

        [Fact]
        public async Task GetPagedAsync_WhenRatingFilterProvided_ReturnsMatchingMovies()
        {
            await TestDatabaseCleaner.ClearMoviesAsync(_context);

            _context.Movies.AddRange(
                new Movie { MovieTitle = "Movie PG", MovieRating = "PG   ", ReleaseYear = 2000, IsActive = true },
                new Movie { MovieTitle = "Movie R", MovieRating = "R    ", ReleaseYear = 2001, IsActive = true });

            await _context.SaveChangesAsync();

            MovieQueryRequest request = new()
            {
                Rating = "PG",
                Page = 1,
                PageSize = 10
            };

            PagedResult<Movie> result =
                await _repository.GetPagedAsync(request, CancellationToken.None);

            Assert.Single(result.Items);
            Assert.Equal("Movie PG", result.Items[0].MovieTitle);
        }

        [Fact]
        public async Task GetPagedAsync_WhenReleaseYearProvided_ReturnsMatchingMovies()
        {
            await TestDatabaseCleaner.ClearMoviesAsync(_context);

            _context.Movies.AddRange(
                new Movie { MovieTitle = "Movie 1985", MovieRating = "PG   ", ReleaseYear = 1985, IsActive = true },
                new Movie { MovieTitle = "Movie 1990", MovieRating = "PG   ", ReleaseYear = 1990, IsActive = true });

            await _context.SaveChangesAsync();

            MovieQueryRequest request = new()
            {
                ReleaseYear = 1985,
                Page = 1,
                PageSize = 10
            };

            PagedResult<Movie> result =
                await _repository.GetPagedAsync(request, CancellationToken.None);

            Assert.Single(result.Items);
            Assert.Equal(1985, result.Items[0].ReleaseYear);
        }

        [Fact]
        public async Task GetPagedAsync_WhenSortingByTitleAscending_ReturnsCorrectOrder()
        {
            await TestDatabaseCleaner.ClearMoviesAsync(_context);

            _context.Movies.AddRange(
                new Movie { MovieTitle = "Zulu", MovieRating = "PG   ", ReleaseYear = 2000, IsActive = true },
                new Movie { MovieTitle = "Alpha", MovieRating = "PG   ", ReleaseYear = 2001, IsActive = true },
                new Movie { MovieTitle = "Middle", MovieRating = "PG   ", ReleaseYear = 2002, IsActive = true });

            await _context.SaveChangesAsync();

            MovieQueryRequest request = new()
            {
                SortBy = MovieSortBy.Title,
                Descending = false,
                Page = 1,
                PageSize = 10
            };

            PagedResult<Movie> result =
                await _repository.GetPagedAsync(request, CancellationToken.None);

            Assert.Equal("Alpha", result.Items[0].MovieTitle);
            Assert.Equal("Middle", result.Items[1].MovieTitle);
            Assert.Equal("Zulu", result.Items[2].MovieTitle);
        }
    }
}
