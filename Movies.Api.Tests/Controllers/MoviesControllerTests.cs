using Microsoft.AspNetCore.Mvc;
using Moq;
using Movies.Api.Controller;
using Movies.Api.DTO;
using Movies.Api.Models;
using Movies.Api.Repository;

namespace Movies.Api.Tests.Controllers
{
    public class MoviesControllerTests
    {
        [Fact]
        public async Task GetMovie_WhenMovieDoesNotExist_ReturnsNotFound()
        {
            // Arrange
            Mock<IMovieRepository> repositoryMock = new();

            repositoryMock
                .Setup(repository => repository.GetByIdAsync(
                    999,
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync((Movie?)null);

            MoviesController controller =
                new MoviesController(repositoryMock.Object);

            // Act
            ActionResult<MovieResponse> result =
                await controller.GetMovie(
                    999,
                    CancellationToken.None);

            // Assert
            Assert.IsType<NotFoundResult>(result.Result);
        }

        [Fact]
        public async Task GetMovie_WhenMovieExists_ReturnsOk()
        {
            // Arrange
            Movie movie = new Movie
            {
                MovieID = 5,
                MovieTitle = "The Goonies",
                MovieRating = "PG",
                ReleaseYear = 1985,
                IsActive = true,
                RowVersion = [1, 2, 3]
            };

            Mock<IMovieRepository> repositoryMock = new();

            repositoryMock
                .Setup(repository => repository.GetByIdAsync(
                    5,
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(movie);

            MoviesController controller =
                new MoviesController(repositoryMock.Object);

            // Act
            ActionResult<MovieResponse> result =
                await controller.GetMovie(
                    5,
                    CancellationToken.None);

            // Assert
            OkObjectResult okResult =
                Assert.IsType<OkObjectResult>(result.Result);

            MovieResponse response =
                Assert.IsType<MovieResponse>(okResult.Value);

            Assert.Equal(5, response.MovieID);
            Assert.Equal("The Goonies", response.MovieTitle);
            Assert.Equal("PG", response.MovieRating);
            Assert.Equal(1985, response.ReleaseYear);
            Assert.Equal(movie.RowVersion, response.RowVersion);
        }
        
        [Fact]
        public async Task PostMovie_WhenValid_ReturnsCreated()
        {
            // Arrange
            CreateMovieRequest request = new CreateMovieRequest
            {
                MovieTitle = "Jaws",
                MovieRating = "PG",
                ReleaseYear = 1975
            };

            Movie createdMovie = new Movie
            {
                MovieID = 25,
                MovieTitle = "Jaws",
                MovieRating = "PG",
                ReleaseYear = 1975,
                IsActive = true,
                RowVersion = [1, 2, 3]
            };

            Mock<IMovieRepository> repositoryMock = new();

            repositoryMock
                .Setup(repository => repository.CreateAsync(
                    It.IsAny<Movie>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(createdMovie);

            MoviesController controller =
                new MoviesController(repositoryMock.Object);

            // Act
            ActionResult<MovieResponse> result =
                await controller.PostMovie(
                    request,
                    CancellationToken.None);

            // Assert
            CreatedAtActionResult createdResult =
                Assert.IsType<CreatedAtActionResult>(result.Result);

            MovieResponse response =
                Assert.IsType<MovieResponse>(createdResult.Value);

            Assert.Equal(25, response.MovieID);
            Assert.Equal("Jaws", response.MovieTitle);
            Assert.Equal("PG", response.MovieRating);
            Assert.Equal(1975, response.ReleaseYear);

            repositoryMock.Verify(repository =>
                repository.CreateAsync(
                    It.Is<Movie>(movie =>
                        movie.MovieTitle == "Jaws" &&
                        movie.MovieRating == "PG" &&
                        movie.ReleaseYear == 1975 &&
                        movie.IsActive),
                    It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task PutMovie_WhenMovieExists_ReturnsNoContent()
        {
            // Arrange
            UpdateMovieRequest request = new UpdateMovieRequest
            {
                MovieTitle = "The Goonies",
                MovieRating = "PG",
                ReleaseYear = 1985,
                RowVersion = [1, 2, 3]
            };

            Mock<IMovieRepository> repositoryMock = new();

            repositoryMock
                .Setup(repository => repository.UpdateAsync(
                    It.IsAny<Movie>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            MoviesController controller =
                new MoviesController(repositoryMock.Object);

            // Act
            IActionResult result = await controller.PutMovie(
                5,
                request,
                CancellationToken.None);

            // Assert
            Assert.IsType<NoContentResult>(result);

            repositoryMock.Verify(repository =>
                repository.UpdateAsync(
                    It.Is<Movie>(movie =>
                        movie.MovieID == 5 &&
                        movie.MovieTitle == "The Goonies" &&
                        movie.MovieRating == "PG" &&
                        movie.ReleaseYear == 1985 &&
                        movie.RowVersion.SequenceEqual(request.RowVersion)),
                    It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task PutMovie_WhenMovieDoesNotExist_ReturnsNotFound()
        {
            // Arrange
            UpdateMovieRequest request = new UpdateMovieRequest
            {
                MovieTitle = "Missing Movie",
                MovieRating = "PG",
                ReleaseYear = 2000,
                RowVersion = [1, 2, 3]
            };

            Mock<IMovieRepository> repositoryMock = new();

            repositoryMock
                .Setup(repository => repository.UpdateAsync(
                    It.IsAny<Movie>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);

            MoviesController controller =
                new MoviesController(repositoryMock.Object);

            // Act
            IActionResult result = await controller.PutMovie(
                999,
                request,
                CancellationToken.None);

            // Assert
            Assert.IsType<NotFoundResult>(result);
        }

        [Fact]
        public async Task DeleteMovie_WhenMovieExists_ReturnsNoContent()
        {
            // Arrange
            Mock<IMovieRepository> repositoryMock = new();

            repositoryMock
                .Setup(repository => repository.SoftDeleteAsync(
                    5,
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            MoviesController controller =
                new MoviesController(repositoryMock.Object);

            // Act
            IActionResult result = await controller.DeleteMovie(
                5,
                CancellationToken.None);

            // Assert
            Assert.IsType<NoContentResult>(result);

            repositoryMock.Verify(repository =>
                repository.SoftDeleteAsync(
                    5,
                    It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task DeleteMovie_WhenMovieDoesNotExist_ReturnsNotFound()
        {
            // Arrange
            Mock<IMovieRepository> repositoryMock = new();

            repositoryMock
                .Setup(repository => repository.SoftDeleteAsync(
                    999,
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);

            MoviesController controller =
                new MoviesController(repositoryMock.Object);

            // Act
            IActionResult result = await controller.DeleteMovie(
                999,
                CancellationToken.None);

            // Assert
            Assert.IsType<NotFoundResult>(result);
        }

        [Fact]
        public async Task ReactivateMovie_WhenMovieExists_ReturnsNoContent()
        {
            // Arrange
            Mock<IMovieRepository> repositoryMock = new();

            repositoryMock
                .Setup(repository => repository.ReactivateAsync(
                    5,
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            MoviesController controller =
                new MoviesController(repositoryMock.Object);

            // Act
            IActionResult result = await controller.ReactivateMovie(
                5,
                CancellationToken.None);

            // Assert
            Assert.IsType<NoContentResult>(result);

            repositoryMock.Verify(repository =>
                repository.ReactivateAsync(
                    5,
                    It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task ReactivateMovie_WhenMovieDoesNotExist_ReturnsNotFound()
        {
            // Arrange
            Mock<IMovieRepository> repositoryMock = new();

            repositoryMock
                .Setup(repository => repository.ReactivateAsync(
                    999,
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);

            MoviesController controller =
                new MoviesController(repositoryMock.Object);

            // Act
            IActionResult result = await controller.ReactivateMovie(
                999,
                CancellationToken.None);

            // Assert
            Assert.IsType<NotFoundResult>(result);
        }

        [Fact]
        public async Task GetMovies_ReturnsPagedMovieResponse()
        {
            // Arrange
            MovieQueryRequest request = new MovieQueryRequest
            {
                Page = 2,
                PageSize = 2,
                Rating = "PG",
                SortBy = MovieSortBy.Title,
                Descending = false
            };

            PagedResult<Movie> pagedResult = new PagedResult<Movie>
            {
                Items =
                [
                    new Movie
            {
                MovieID = 3,
                MovieTitle = "Back to the Future",
                MovieRating = "PG",
                ReleaseYear = 1985,
                IsActive = true,
                RowVersion = [1, 2, 3]
            },
            new Movie
            {
                MovieID = 5,
                MovieTitle = "The Goonies",
                MovieRating = "PG",
                ReleaseYear = 1985,
                IsActive = true,
                RowVersion = [4, 5, 6]
            }
                ],
                Page = 2,
                PageSize = 2,
                TotalCount = 5
            };

            Mock<IMovieRepository> repositoryMock = new();

            repositoryMock
            .Setup(repository => repository.GetPagedAsync(
                request,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(pagedResult);

            MoviesController controller =
                new MoviesController(repositoryMock.Object);

            // Act
            ActionResult<PagedResponse<MovieResponse>> result =
                await controller.GetMovies(
                    request,
                    CancellationToken.None);

            // Assert
            OkObjectResult okResult =
                Assert.IsType<OkObjectResult>(result.Result);

            PagedResponse<MovieResponse> response =
                Assert.IsType<PagedResponse<MovieResponse>>(okResult.Value);

            Assert.Equal(2, response.Page);
            Assert.Equal(2, response.PageSize);
            Assert.Equal(5, response.TotalCount);
            Assert.Equal(3, response.TotalPages);
            Assert.True(response.HasPreviousPage);
            Assert.True(response.HasNextPage);

            Assert.Equal(2, response.Items.Count);

            Assert.Equal(
                "Back to the Future",
                response.Items[0].MovieTitle);

            Assert.Equal(
                "The Goonies",
                response.Items[1].MovieTitle);

            repositoryMock.Verify(repository =>
                repository.GetPagedAsync(
                    It.Is<MovieQueryRequest>(query =>
                        query.Page == 2 &&
                        query.PageSize == 2 &&
                        query.Rating == "PG" &&
                        query.SortBy == MovieSortBy.Title &&
                        !query.Descending),
                    It.IsAny<CancellationToken>()),
                Times.Once);
        }

    }
}
