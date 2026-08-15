using Movies.Api.DTO;
using Movies.Api.Models;

namespace Movies.Api.Repository
{
    public interface IMovieRepository
    {
        Task<PagedResult<Movie>> GetPagedAsync(MovieQueryRequest request, CancellationToken cancellationToken = default);

        Task<Movie?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

        Task<Movie> CreateAsync(Movie movie, CancellationToken cancellationToken = default);

        Task<bool> UpdateAsync(Movie movie, CancellationToken cancellationToken = default);

        Task<bool> SoftDeleteAsync(int id, CancellationToken cancellationToken = default);

        Task<bool> ReactivateAsync(int id, CancellationToken cancellationToken = default);
    }
}
