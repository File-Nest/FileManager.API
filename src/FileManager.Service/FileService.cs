using Amazon.S3;
using Amazon.S3.Model;
using FileManager.Data.Entities;
using FileManager.Model.Models;
using Microsoft.Extensions.Configuration;
using MongoDB.Driver;

namespace FileManager.Service
{
    public class FileService
    {
        private static readonly TimeSpan UrlLifetime = TimeSpan.FromMinutes(15);

        private readonly IAmazonS3 _s3Client;
        private readonly IConfiguration _configuration;
        private readonly IMongoCollection<FileMetadata> _files;

        public FileService(IAmazonS3 s3Client, IConfiguration configuration, IMongoDatabase db)
        {
            _s3Client = s3Client;
            _configuration = configuration;
            _files = db.GetCollection<FileMetadata>("files");
        }

        public async Task<FileUploadResponseModel> FileUploadAsync(FileUploadRequestModel request,CancellationToken cancellationToken = default)
        {
            if (!Guid.TryParse(request.UserId, out var ownerUserId))
                throw new ArgumentException("UserId must be a valid GUID.", nameof(request));

            var bucketName = _configuration["CloudflareR2:BucketName"];
            var fileId = Guid.NewGuid();
            var storageKey = $"users/{ownerUserId:N}/{fileId:N}";
            var expiresAtUtc = DateTime.UtcNow.Add(UrlLifetime);
            var contentType = string.IsNullOrWhiteSpace(request.ContentType)
                ? "application/octet-stream"
                : request.ContentType;

            // 1. Save metadata as Pending before handing out the upload URL
            var metadata = new FileMetadata
            {
                FileId = fileId,
                OwnerUserId = ownerUserId,
                FileName = request.FileName,
                ContentType = contentType,
                SizeBytes = request.FileSize,
                StorageKey = storageKey,
                Status = FileStatus.Pending
            };
            await _files.InsertOneAsync(metadata, cancellationToken: cancellationToken);

            // 2. Presigned PUT URL for direct upload to R2
            var presignedRequest = new GetPreSignedUrlRequest
            {
                BucketName = bucketName,
                Key = storageKey,
                Verb = HttpVerb.PUT,
                ContentType = contentType,
                Expires = expiresAtUtc
            };

            var uploadUrl = await _s3Client.GetPreSignedURLAsync(presignedRequest);

            return new FileUploadResponseModel
            {
                FileId = fileId.ToString("N"),
                UploadUrl = uploadUrl,
                ExpiresAtUtc = expiresAtUtc
            };
        }

        public async Task<FileDownloadResponseModel?> GetDownloadUrlAsync(string fileId,
            CancellationToken cancellationToken = default)
        {
            if (!Guid.TryParse(fileId, out var id))
                return null;

            // 1. Load metadata
            var metadata = await _files
                .Find(f => f.FileId == id)
                .FirstOrDefaultAsync(cancellationToken);

            if (metadata is null
                || metadata.Status != FileStatus.Available
                || string.IsNullOrWhiteSpace(metadata.StorageKey))
            {
                return null;
            }

            var bucketName = _configuration["CloudflareR2:BucketName"];
            var expiresAtUtc = DateTime.UtcNow.Add(UrlLifetime);
            var fileName = metadata.FileName ?? metadata.FileId.ToString("N");

            // 2. Presigned GET URL using the stored StorageKey
            var presignedRequest = new GetPreSignedUrlRequest
            {
                BucketName = bucketName,
                Key = metadata.StorageKey,
                Verb = HttpVerb.GET,
                Expires = expiresAtUtc,
                ResponseHeaderOverrides = new ResponseHeaderOverrides
                {
                    ContentDisposition = $"attachment; filename=\"{fileName}\""
                }
            };

            var downloadUrl = await _s3Client.GetPreSignedURLAsync(presignedRequest);

            return new FileDownloadResponseModel
            {
                FileId = metadata.FileId.ToString("N"),
                FileName = fileName,
                ContentType = metadata.ContentType ?? "application/octet-stream",
                DownloadUrl = downloadUrl,
                ExpiresAtUtc = expiresAtUtc
            };
        }

        // Call this after the client finishes the PUT, so the file becomes downloadable
        public async Task<bool> ConfirmUploadAsync(
            string fileId,
            CancellationToken cancellationToken = default)
        {
            if (!Guid.TryParse(fileId, out var id))
                return false;

            var metadata = await _files
                .Find(f => f.FileId == id && f.Status == FileStatus.Pending)
                .FirstOrDefaultAsync(cancellationToken);

            if (metadata?.StorageKey is null)
                return false;

            // Verify the object really exists in R2 before marking it Available
            try
            {
                await _s3Client.GetObjectMetadataAsync(
                    _configuration["CloudflareR2:BucketName"],
                    metadata.StorageKey,
                    cancellationToken);
            }
            catch (AmazonS3Exception ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                return false;
            }

            var update = Builders<FileMetadata>.Update.Set(f => f.Status, FileStatus.Available);
            var result = await _files.UpdateOneAsync(f => f.FileId == id, update,
                cancellationToken: cancellationToken);

            return result.ModifiedCount > 0;
        }
    }
}