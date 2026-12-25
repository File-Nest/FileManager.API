namespace FileManager.Model.Models
{
    public class FileUploadResponseModel
    {
        public string FileId { get; set; }
        public string UploadUrl { get; set; }
        public DateTime ExpiresAtUtc { get; set; }
    }
}
