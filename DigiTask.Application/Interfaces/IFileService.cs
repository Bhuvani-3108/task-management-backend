using Microsoft.AspNetCore.Http;

namespace DigiTask.Application.Interfaces
{
    public interface IFileService
    {
        Task<string> UploadFileAsync(
            IFormFile file,
            string folderName);

        Task<IEnumerable<string>> UploadFilesAsync(
            IEnumerable<IFormFile> files,
            string folderName);

        void DeleteFile(string relativePath);

    }
}