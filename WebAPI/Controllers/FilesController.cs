using Application.Dtos;
using Application.ServiceInterfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace WebAPI.Controllers
{
    [Authorize]
    [ApiController]
    [Route("[controller]/[action]")]
    public class FilesController : Controller
    {
        private static readonly Dictionary<string, string> AllowedFolderMap = new(StringComparer.OrdinalIgnoreCase)
        {
            ["img\\users"] = "img\\users",
            ["img/users"] = "img\\users",
            ["users"] = "img\\users",
            ["media"] = "Media",
            ["banner"] = "Banner",
            ["document"] = "Documents",
            ["documents"] = "Documents",
            ["generalupload"] = "Bidder\\img\\UploadedFiles\\GeneralUpload"
        };

        private readonly IFileService _fileService;
        public FilesController(IFileService fileService)
        {
            _fileService = fileService;
        }

        private static bool TryResolveAllowedFolder(string? rawPath, out string mappedFolder)
        {
            mappedFolder = string.Empty;
            if (string.IsNullOrWhiteSpace(rawPath)) return false;
            var normalized = rawPath.Trim().Trim('\\', '/');
            return AllowedFolderMap.TryGetValue(normalized, out mappedFolder!);
        }

        //Method accepting MultipartFormData with IFormFile
        // POST: Files/UploadFile
        [HttpPost]
        public async Task<IActionResult> UploadFile()
        {
            if (Request.Form.Files.Count <= 0)
                return BadRequest(new { Message = "No file uploaded." });

            var FormFile = Request.Form.Files[0];
            if (FormFile == null || FormFile.Length <= 0 || !_fileService.CheckFileSize(FormFile) || !_fileService.CheckValidFile(FormFile))
                return BadRequest(new { Message = "Invalid or disallowed file." });

            if (!TryResolveAllowedFolder(Request.Form["FilePath"].ToString(), out var mappedFolder))
                return BadRequest(new { Message = "Invalid upload folder." });

            var ChangeDimensions = bool.TryParse(Request.Form["ChangeDimensions"], out var cd) && cd;
            var safeOldName = Path.GetFileName(Request.Form["FileOldName"].ToString());

            var FileUploadDto = new FileUploadDTO
            {
                UploadedFile = FormFile,
                FilePath = "\\" + mappedFolder,
                FileOldName = safeOldName,
                ChangeName = true,
                ReturnValue = Request.Form["ReturnValue"].ToString(),
                ChangeDimensions = ChangeDimensions,
                Width = ChangeDimensions && int.TryParse(Request.Form["Width"], out var w) ? w : 0,
                Height = ChangeDimensions && int.TryParse(Request.Form["Height"], out var h) ? h : 0
            };

            if (!string.IsNullOrEmpty(safeOldName) && !string.Equals(safeOldName, "default_user100.png", StringComparison.OrdinalIgnoreCase))
            {
                _fileService.DeleteFile($"{FileUploadDto.FilePath}\\{safeOldName}");
            }

            var NameOrPath = await _fileService.SaveFileAsync(FileUploadDto).ConfigureAwait(false);
            if (string.IsNullOrEmpty(NameOrPath))
                return BadRequest(new { Message = "Failed to save file." });

            return Ok(NameOrPath);
        }

        //Method accepting MultipartFormData with IFormFile
        // POST: Files/UploadFiles
        [HttpPost]
        public async Task<IActionResult> UploadFiles()
        {
            if (Request.Form.Files.Count <= 0)
                return BadRequest(new { Message = "No files uploaded." });

            if (!TryResolveAllowedFolder(Request.Form["FilePath"].ToString(), out var mappedFolder))
                return BadRequest(new { Message = "Invalid upload folder." });

            var NameOrPathList = new List<string>();
            var ChangeDimensions = bool.TryParse(Request.Form["ChangeDimensions"], out var cd) && cd;
            var safeOldName = Path.GetFileName(Request.Form["FileOldName"].ToString());

            foreach (var FormFile in Request.Form.Files)
            {
                if (FormFile == null || FormFile.Length <= 0 || !_fileService.CheckFileSize(FormFile) || !_fileService.CheckValidFile(FormFile))
                    continue;

                var FileUploadDto = new FileUploadDTO
                {
                    UploadedFile = FormFile,
                    FilePath = "\\" + mappedFolder,
                    FileOldName = safeOldName,
                    ChangeName = true,
                    ReturnValue = Request.Form["ReturnValue"].ToString(),
                    ChangeDimensions = ChangeDimensions,
                    Width = ChangeDimensions && int.TryParse(Request.Form["Width"], out var w) ? w : 0,
                    Height = ChangeDimensions && int.TryParse(Request.Form["Height"], out var h) ? h : 0
                };

                var NameOrPath = await _fileService.SaveFileAsync(FileUploadDto).ConfigureAwait(false);
                if (!string.IsNullOrEmpty(NameOrPath))
                    NameOrPathList.Add(NameOrPath);
            }

            return Ok(NameOrPathList);
        }

        // POST: Files/DeleteFile
        [HttpPost]
        public IActionResult DeleteFile([FromBody] FileUploadDTO model)
        {
            if (model == null || string.IsNullOrWhiteSpace(model.FilePath))
                return BadRequest(new { Message = "Invalid file path." });

            var normalized = model.FilePath.Trim().Trim('\\', '/').Replace('/', '\\');
            var lastSlash = normalized.LastIndexOf('\\');
            if (lastSlash <= 0)
                return BadRequest(new { Message = "Invalid file path." });

            var folderPart = normalized.Substring(0, lastSlash);
            var fileNamePart = Path.GetFileName(normalized.Substring(lastSlash + 1));

            if (!TryResolveAllowedFolder(folderPart, out var mappedFolder) ||
                string.IsNullOrWhiteSpace(fileNamePart) ||
                string.Equals(fileNamePart, "default_user100.png", StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest(new { Message = "Invalid or protected file path." });
            }

            var deleted = _fileService.DeleteFile($"\\{mappedFolder}\\{fileNamePart}");
            return Ok(deleted);
        }
    }
}
