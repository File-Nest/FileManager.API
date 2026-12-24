namespace FileManager.Model.Models
{
    public class FileDownloadResponseModel
    {
        public string FileId { get; set; }
        public string FileName { get; set; }
        public string ContentType { get; set; } = "application/octet-stream";
        public string DownloadUrl { get; set; }
        public DateTime ExpiresAtUtc { get; set; }
    }
}
