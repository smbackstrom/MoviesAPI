using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Movies.Api.Data;
using Movies.Api.DTO;
using Movies.Api.Models;
using Movies.Api.Tests.Integration;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;


namespace Movies.Api.Tests
{
    [Collection("DatabaseTests")]
    public class MoviesApiIntegrationTests
     : IClassFixture<CustomWebApplicationFactory>
    {
        private readonly HttpClient _client;
        private readonly CustomWebApplicationFactory _factory;

        public MoviesApiIntegrationTests(
            CustomWebApplicationFactory factory)
        {
            _factory = factory;
            _client = factory.CreateClient();
        }

        private async Task ClearDatabaseAsync()
        {
            using IServiceScope scope =
                _factory.Services.CreateScope();

            MoviesDbContext context =
                scope.ServiceProvider
                    .GetRequiredService<MoviesDbContext>();

            await TestDatabaseCleaner.ClearMoviesAsync(context);
        }
        private async Task AuthenticateAsync()
        {
            LoginRequest loginRequest = new()
            {
                Username = "demo",
                Password = "Movies123!"
            };

            HttpResponseMessage response =
                await _client.PostAsJsonAsync(
                    "/api/auth/login",
                    loginRequest);

            response.EnsureSuccessStatusCode();

            LoginResponse? loginResponse =
                await response.Content
                    .ReadFromJsonAsync<LoginResponse>();

            Assert.NotNull(loginResponse);
            Assert.NotEmpty(loginResponse.AccessToken);

            _client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer",
                    loginResponse.AccessToken);
        }


        [Fact]
        public async Task GetMovie_WhenMovieDoesNotExist_Returns404()
        {
            // Arrange
            await AuthenticateAsync();
            await ClearDatabaseAsync();

            // Act
            HttpResponseMessage response =
                await _client.GetAsync("/api/movies/999999");

            // Assert
            Assert.Equal(
                HttpStatusCode.NotFound,
                response.StatusCode);
        }

        [Fact]
        public async Task PostMovie_WhenValid_ReturnsCreatedAndSavesMovie()
        {
            // Arrange
            await AuthenticateAsync();
            await ClearDatabaseAsync();

            CreateMovieRequest request = new()
            {
                MovieTitle = "Jaws",
                MovieRating = "PG",
                ReleaseYear = 1975
            };

            // Act
            HttpResponseMessage response =
                await _client.PostAsJsonAsync(
                    "/api/movies",
                    request);

            // Assert - HTTP response
            Assert.Equal(
                HttpStatusCode.Created,
                response.StatusCode);

            MovieResponse? movie =
                await response.Content
                    .ReadFromJsonAsync<MovieResponse>();

            Assert.NotNull(movie);

            Assert.Equal(1, movie.MovieID);
            Assert.Equal("Jaws", movie.MovieTitle);
            Assert.Equal("PG", movie.MovieRating.Trim());
            Assert.Equal(1975, movie.ReleaseYear);
            Assert.NotEmpty(movie.RowVersion);

            // Assert - actual database
            using IServiceScope scope =
                _factory.Services.CreateScope();

            MoviesDbContext context =
                scope.ServiceProvider
                    .GetRequiredService<MoviesDbContext>();

            Movie? databaseMovie =
                await context.Movies
                    .AsNoTracking()
                    .FirstOrDefaultAsync(
                        m => m.MovieID == movie.MovieID);

            Assert.NotNull(databaseMovie);
            Assert.Equal("Jaws", databaseMovie.MovieTitle);
            Assert.Equal("PG", databaseMovie.MovieRating.Trim());
            Assert.Equal(1975, databaseMovie.ReleaseYear);
            Assert.True(databaseMovie.IsActive);
            Assert.Equal($"/api/Movies/{movie.MovieID}", response.Headers.Location.AbsolutePath);
        }

        [Fact]
        public async Task PostMovie_WhenTitleIsMissing_ReturnsBadRequest()
        {
            // Arrange
            await AuthenticateAsync();
            await ClearDatabaseAsync();

            var request = new
            {
                MovieRating = "PG",
                ReleaseYear = 1975
            };

            // Act
            HttpResponseMessage response =
                await _client.PostAsJsonAsync(
                    "/api/movies",
                    request);

            // Assert
            Assert.Equal(
                HttpStatusCode.BadRequest,
                response.StatusCode);
        }

        [Fact]
        public async Task PutMovie_WhenRowVersionIsStale_ReturnsConflict()
        {
            // Arrange
            await AuthenticateAsync();
            await ClearDatabaseAsync();

            Movie movie = new Movie
            {
                MovieTitle = "The Goonies",
                MovieRating = "PG   ",
                ReleaseYear = 1985,
                IsActive = true
            };

            using (IServiceScope scope = _factory.Services.CreateScope())
            {
                MoviesDbContext context =
                    scope.ServiceProvider.GetRequiredService<MoviesDbContext>();

                context.Movies.Add(movie);
                await context.SaveChangesAsync();
            }

            byte[] originalRowVersion = movie.RowVersion.ToArray();

            UpdateMovieRequest firstUpdate = new()
            {
                MovieTitle = "The Goonies",
                MovieRating = "PG-13",
                ReleaseYear = 1985,
                RowVersion = originalRowVersion
            };

            // Act - first update
            HttpResponseMessage firstResponse =
                await _client.PutAsJsonAsync(
                    $"/api/movies/{movie.MovieID}",
                    firstUpdate);

            // Assert - first update succeeds
            Assert.Equal(
                HttpStatusCode.NoContent,
                firstResponse.StatusCode);

            UpdateMovieRequest staleUpdate = new()
            {
                MovieTitle = "The Goonies Changed",
                MovieRating = "PG",
                ReleaseYear = 1985,
                RowVersion = originalRowVersion
            };

            // Act - second update using stale RowVersion
            HttpResponseMessage staleResponse =
                await _client.PutAsJsonAsync(
                    $"/api/movies/{movie.MovieID}",
                    staleUpdate);

            // Assert
            Assert.Equal(
                HttpStatusCode.Conflict,
                staleResponse.StatusCode);
            
            ProblemDetails? problem = await staleResponse.Content.ReadFromJsonAsync<ProblemDetails>();

            Assert.NotNull(problem);
            Assert.Equal(409, problem.Status);
            Assert.Equal("Concurrency conflict.", problem.Title);
        }

        [Fact]
        public async Task DeleteMovie_WhenMovieExists_ReturnsNoContentAndSetsIsActiveFalse()
        {
            // Arrange
            await AuthenticateAsync();
            await ClearDatabaseAsync();

            Movie movie = new Movie
            {
                MovieTitle = "Delete Test Movie",
                MovieRating = "PG   ",
                ReleaseYear = 2000,
                IsActive = true
            };

            using (IServiceScope scope = _factory.Services.CreateScope())
            {
                MoviesDbContext context =
                    scope.ServiceProvider.GetRequiredService<MoviesDbContext>();

                context.Movies.Add(movie);
                await context.SaveChangesAsync();
            }

            // Act
            HttpResponseMessage response =
                await _client.DeleteAsync($"/api/movies/{movie.MovieID}");

            // Assert
            Assert.Equal(
                HttpStatusCode.NoContent,
                response.StatusCode);

            using (IServiceScope scope = _factory.Services.CreateScope())
            {
                MoviesDbContext context =
                    scope.ServiceProvider.GetRequiredService<MoviesDbContext>();

                Movie? databaseMovie = await context.Movies
                    .AsNoTracking()
                    .FirstOrDefaultAsync(m => m.MovieID == movie.MovieID);

                Assert.NotNull(databaseMovie);
                Assert.False(databaseMovie.IsActive);
            }
        }

        [Fact]
        public async Task ReactivateMovie_WhenMovieIsInactive_ReturnsNoContentAndSetsIsActiveTrue()
        {
            // Arrange
            await AuthenticateAsync();
            await ClearDatabaseAsync();

            Movie movie = new Movie
            {
                MovieTitle = "Reactivate Test Movie",
                MovieRating = "PG   ",
                ReleaseYear = 2001,
                IsActive = false
            };

            using (IServiceScope scope = _factory.Services.CreateScope())
            {
                MoviesDbContext context =
                    scope.ServiceProvider.GetRequiredService<MoviesDbContext>();

                context.Movies.Add(movie);
                await context.SaveChangesAsync();
            }

            // Act
            HttpResponseMessage response =
                await _client.PatchAsync(
                    $"/api/movies/{movie.MovieID}/reactivate",
                    null);

            // Assert
            Assert.Equal(
                HttpStatusCode.NoContent,
                response.StatusCode);

            using (IServiceScope scope = _factory.Services.CreateScope())
            {
                MoviesDbContext context =
                    scope.ServiceProvider.GetRequiredService<MoviesDbContext>();

                Movie? databaseMovie = await context.Movies
                    .AsNoTracking()
                    .FirstOrDefaultAsync(m => m.MovieID == movie.MovieID);

                Assert.NotNull(databaseMovie);
                Assert.True(databaseMovie.IsActive);
            }
        }

        [Fact]
        public async Task GetMovies_WithPagination_ReturnsCorrectPagedResponse()
        {
            // Arrange
            await AuthenticateAsync();
            await ClearDatabaseAsync();

            List<Movie> movies =
            [
                new Movie
        {
            MovieTitle = "Movie 1",
            MovieRating = "PG   ",
            ReleaseYear = 2001,
            IsActive = true
        },
        new Movie
        {
            MovieTitle = "Movie 2",
            MovieRating = "PG   ",
            ReleaseYear = 2002,
            IsActive = true
        },
        new Movie
        {
            MovieTitle = "Movie 3",
            MovieRating = "PG   ",
            ReleaseYear = 2003,
            IsActive = true
        },
        new Movie
        {
            MovieTitle = "Movie 4",
            MovieRating = "PG   ",
            ReleaseYear = 2004,
            IsActive = true
        },
        new Movie
        {
            MovieTitle = "Movie 5",
            MovieRating = "PG   ",
            ReleaseYear = 2005,
            IsActive = true
        }
            ];

            using (IServiceScope scope = _factory.Services.CreateScope())
            {
                MoviesDbContext context =
                    scope.ServiceProvider.GetRequiredService<MoviesDbContext>();

                context.Movies.AddRange(movies);
                await context.SaveChangesAsync();
            }

            // Act
            HttpResponseMessage response =
                await _client.GetAsync(
                    "/api/movies?page=2&pageSize=2&sortBy=MovieID");

            // Assert
            Assert.Equal(
                HttpStatusCode.OK,
                response.StatusCode);

            PagedResponse<MovieResponse>? result =
                await response.Content
                    .ReadFromJsonAsync<PagedResponse<MovieResponse>>();

            Assert.NotNull(result);

            Assert.Equal(2, result.Page);
            Assert.Equal(2, result.PageSize);
            Assert.Equal(5, result.TotalCount);
            Assert.Equal(3, result.TotalPages);

            Assert.True(result.HasPreviousPage);
            Assert.True(result.HasNextPage);

            Assert.Equal(2, result.Items.Count);

            Assert.Equal("Movie 3", result.Items[0].MovieTitle);
            Assert.Equal("Movie 4", result.Items[1].MovieTitle);
        }

        [Fact]
        public async Task DeleteMovie_WhenMovieDoesNotExist_ReturnsNotFound()
        {
            // Arrange
            await AuthenticateAsync();
            await ClearDatabaseAsync();

            // Act
            HttpResponseMessage response =
                await _client.DeleteAsync("/api/movies/999");

            // Assert
            Assert.Equal(
                HttpStatusCode.NotFound,
                response.StatusCode);
        }

        [Fact]
        public async Task ReactivateMovie_WhenMovieDoesNotExist_ReturnsNotFound()
        {
            // Arrange
            await AuthenticateAsync();
            await ClearDatabaseAsync();

            // Act
            HttpResponseMessage response =
                await _client.PatchAsync(
                    "/api/movies/999/reactivate",
                    null);

            // Assert
            Assert.Equal(
                HttpStatusCode.NotFound,
                response.StatusCode);
        }

        [Fact]
        public async Task GetMovies_WhenPageIsZero_ReturnsBadRequest()
        {
            // Arrange
            await AuthenticateAsync();
            await ClearDatabaseAsync();

            // Act
            HttpResponseMessage response =
                await _client.GetAsync(
                    "/api/movies?page=0&pageSize=10");

            // Assert
            Assert.Equal(
                HttpStatusCode.BadRequest,
                response.StatusCode);
        }

        [Fact]
        public async Task GetMovies_WhenPageSizeIsZero_ReturnsBadRequest()
        {
            // Arrange
            await AuthenticateAsync();
            await ClearDatabaseAsync();

            // Act
            HttpResponseMessage response =
                await _client.GetAsync(
                    "/api/movies?page=1&pageSize=0");

            // Assert
            Assert.Equal(
                HttpStatusCode.BadRequest,
                response.StatusCode);
        }

        [Fact]
        public async Task GetMovies_WhenSortByIsInvalid_ReturnsBadRequest()
        {
            // Arrange
            await AuthenticateAsync();
            await ClearDatabaseAsync();

            // Act
            HttpResponseMessage response =
                await _client.GetAsync(
                    "/api/movies?sortBy=Banana");

            // Assert
            Assert.Equal(
                HttpStatusCode.BadRequest,
                response.StatusCode);
        }

        [Fact]
        public async Task GetMovies_WhenReleaseYearIsInvalid_ReturnsBadRequest()
        {
            // Arrange
            await AuthenticateAsync();
            await ClearDatabaseAsync();

            // Act
            HttpResponseMessage response =
                await _client.GetAsync(
                    "/api/movies?releaseYear=1700");

            // Assert
            Assert.Equal(
                HttpStatusCode.BadRequest,
                response.StatusCode);
        }

        [Fact]
        public async Task GetMovies_WithoutToken_ReturnsUnauthorized()
        {
            // Arrange
            _client.DefaultRequestHeaders.Authorization = null;

            // Act
            HttpResponseMessage response =
                await _client.GetAsync("/api/movies");

            // Assert
            Assert.Equal(
                HttpStatusCode.Unauthorized,
                response.StatusCode);
        }
    }
}
