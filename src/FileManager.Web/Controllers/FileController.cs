using Microsoft.AspNetCore.Mvc;
using FileManager.Service;
using FileManager.Model.Models;

namespace FileManager.Web.Controllers
{
    [ApiController]
    [Route("api/files")]
    public class FileController : ControllerBase
    {
        private readonly FileService _fileService;

        public FileController(FileService fileService)
        {
            _fileService = fileService;
        }

        [HttpPost("upload/start")]
        public async Task<ActionResult<FileUploadResponseModel>> StartUpload([FromBody] FileUploadRequestModel request,
            CancellationToken cancellationToken)
        {
            var result = await _fileService.FileUploadAsync(request, cancellationToken);
            return Ok(result);
        }
        [HttpGet("{fileId}/download")]
        public async Task<ActionResult<FileDownloadResponseModel>> GetDownloadUrl(string fileId,
            CancellationToken cancellationToken)
        {
            var result = await _fileService.GetDownloadUrlAsync(fileId, cancellationToken);
            if (result is null) return NotFound();
            return Ok(result);
        }
    }
}
