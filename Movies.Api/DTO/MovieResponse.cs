namespace Movies.Api.DTO
{
    public class MovieResponse
    {
        public int MovieID { get; set; }
        public string MovieTitle { get; set; } = string.Empty;
        public string MovieRating { get; set; } = string.Empty;
        public int ReleaseYear { get; set; }
        public byte[] RowVersion { get; set; } = Array.Empty<byte>();
    }
}
