using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Movies.Api.DTO;
using Movies.Api.Models;
using Movies.Api.Repository;

namespace Movies.Api.Controller
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class MoviesController : ControllerBase
    {
        private readonly IMovieRepository _repository;

        public MoviesController(IMovieRepository repository)
        {
            _repository = repository;
        }

        [HttpGet]
        [ProducesResponseType(typeof(PagedResponse<MovieResponse>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<PagedResponse<MovieResponse>>> GetMovies(
            [FromQuery] MovieQueryRequest request,
            CancellationToken cancellationToken)
        {            
            PagedResult<Movie> result = await _repository.GetPagedAsync(
                request,
                cancellationToken);

            IReadOnlyList<MovieResponse> movies = result.Items
                .Select(movie => new MovieResponse
                {
                    MovieID = movie.MovieID,
                    MovieTitle = movie.MovieTitle,
                    MovieRating = movie.MovieRating,
                    ReleaseYear = movie.ReleaseYear,
                    RowVersion = movie.RowVersion
                })
                .ToList();

            return Ok(new PagedResponse<MovieResponse>
            {
                Items = movies,
                Page = result.Page,
                PageSize = result.PageSize,
                TotalCount = result.TotalCount,
                TotalPages = result.TotalPages,
                HasPreviousPage = result.HasPreviousPage,
                HasNextPage = result.HasNextPage
            });
        }

        [HttpGet("{id}")]
        [ProducesResponseType(typeof(MovieResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<MovieResponse>> GetMovie(
            int id,
            CancellationToken cancellationToken)
        {
            Movie? movie = await _repository.GetByIdAsync(id, cancellationToken);
            if (movie == null)
            {
                return NotFound();
            }

            MovieResponse response = new MovieResponse
            {
                MovieID = movie.MovieID,
                MovieTitle = movie.MovieTitle,
                MovieRating = movie.MovieRating,
                ReleaseYear = movie.ReleaseYear,
                RowVersion = movie.RowVersion
            };

            return Ok(response);
        }

        [HttpPost]
        [ProducesResponseType(typeof(MovieResponse),StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<MovieResponse>> PostMovie(
            CreateMovieRequest request,
            CancellationToken cancellationToken)
        {
            Movie movie = new Movie
            {
                MovieTitle = request.MovieTitle,
                MovieRating = request.MovieRating,
                ReleaseYear = request.ReleaseYear,
                IsActive = true
            };

            Movie createdMovie = await _repository.CreateAsync(movie, cancellationToken);

            MovieResponse response = new MovieResponse
            {
                MovieID = createdMovie.MovieID,
                MovieTitle = createdMovie.MovieTitle,
                MovieRating = createdMovie.MovieRating,
                ReleaseYear = createdMovie.ReleaseYear,
                RowVersion = createdMovie.RowVersion
            };

            return CreatedAtAction(
                nameof(GetMovie),
                new { id = createdMovie.MovieID },
                response);
        }

        [HttpPut("{id}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> PutMovie(int id, UpdateMovieRequest request,
            CancellationToken cancellationToken)
        {
            Movie movie = new Movie
            {
                MovieID = id,
                MovieTitle = request.MovieTitle,
                MovieRating = request.MovieRating,
                ReleaseYear = request.ReleaseYear,
                RowVersion = request.RowVersion
            };

            bool updated = await _repository.UpdateAsync(movie, cancellationToken);

            if (!updated)
            {
                return NotFound();
            }

            return NoContent();
        }

        [HttpDelete("{id}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> DeleteMovie(int id, CancellationToken cancellationToken)
        {
            bool deleted = await _repository.SoftDeleteAsync(id, cancellationToken);

            if (!deleted)
            {
                return NotFound();
            }

            return NoContent();
        }

        [HttpPatch("{id}/reactivate")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> ReactivateMovie(int id, CancellationToken cancellationToken)
        {
            bool reactivated = await _repository.ReactivateAsync(id, cancellationToken);

            if (!reactivated)
            {
                return NotFound();
            }

            return NoContent();
        }
    }
}
