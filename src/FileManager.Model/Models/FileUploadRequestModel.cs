using System.ComponentModel.DataAnnotations;

namespace FileManager.Model.Models
{
    public class FileUploadRequestModel
    {
        [Required]
        public string UserId { get; set; }  
        [Required]
        public string FileName { get; set; }
        [Required]
        public string ContentType { get; set; } = "application/octet-stream";
        [Required]
        public long FileSize { get; set; }
    }
}
