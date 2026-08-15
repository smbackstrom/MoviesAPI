namespace Movies.Api.Models
{
    public class Movie
    {
        public int MovieID { get; set; }
        public string? MovieTitle { get; set; }
        public string? MovieRating { get; set; }
        public int ReleaseYear { get; set; }
        public bool IsActive { get; set; }
        public byte[] RowVersion { get; set; } = Array.Empty<byte>();
    }
}
