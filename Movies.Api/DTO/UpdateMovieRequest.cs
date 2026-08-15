using System.ComponentModel.DataAnnotations;

namespace Movies.Api.DTO
{
    public class UpdateMovieRequest
    {
        [Required]
        [StringLength(50)]
        public string MovieTitle { get; set; } = string.Empty;
        [Required]
        [StringLength(5)]
        public string MovieRating { get; set; } = string.Empty;
        [Range(1888, 2100)]
        public int ReleaseYear { get; set; }

        [Required]
        public byte[] RowVersion { get; set; } = Array.Empty<byte>();
    }
}
