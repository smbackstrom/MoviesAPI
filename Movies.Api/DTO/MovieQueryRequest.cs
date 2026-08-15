using System.ComponentModel.DataAnnotations;

namespace Movies.Api.DTO
{
    public class MovieQueryRequest
    {
        public bool IncludeInactive { get; set; }
        [Range(1, int.MaxValue)]
        public int Page { get; set; } = 1;
        [Range(1, int.MaxValue)]
        public int PageSize { get; set; } = 10;

        public string? Title { get; set; }

        public string? Rating { get; set; }
        [Range(1888, 3000)]
        public int? ReleaseYear { get; set; }

        public MovieSortBy SortBy { get; set; } = MovieSortBy.MovieID;

        public bool Descending { get; set; }
    }

    public enum MovieSortBy
    {
        MovieID,
        Title,
        Rating,
        ReleaseYear
    }
}
