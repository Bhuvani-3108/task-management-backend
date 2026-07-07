//using DigiTask.Application.Interfaces;
//using Microsoft.AspNetCore.Hosting;
//using Microsoft.AspNetCore.Http;

//namespace DigiTask.Infrastructure.Services
//{
//    public class FileService : IFileService
//    {
//        private readonly IWebHostEnvironment _env;

//        public FileService(IWebHostEnvironment env)
//        {
//            _env = env;
//        }

//        public async Task<string> UploadFileAsync(
//            IFormFile file,
//            string folderName)
//        {
//            var uploadPath = Path.Combine(
//                _env.WebRootPath,
//                "uploads",
//                folderName);

//            if (!Directory.Exists(uploadPath))
//            {
//                Directory.CreateDirectory(uploadPath);
//            }

//            var fileName = Guid.NewGuid() +
//                           Path.GetExtension(file.FileName);

//            var filePath = Path.Combine(uploadPath, fileName);

//            using (var stream = new FileStream(filePath, FileMode.Create))
//            {
//                await file.CopyToAsync(stream);
//            }

//            return $"uploads/{folderName}/{fileName}";
//        }

//        public async Task<IEnumerable<string>> UploadFilesAsync(
//            IEnumerable<IFormFile> files,
//            string folderName)
//        {
//            var uploadedFiles = new List<string>();

//            foreach (var file in files)
//            {
//                var path = await UploadFileAsync(
//                    file,
//                    folderName);

//                uploadedFiles.Add(path);
//            }

//            return uploadedFiles;
//        }
//    }
//}

using DigiTask.Application.Interfaces;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

namespace DigiTask.Infrastructure.Services
{
    public class FileService : IFileService
    {
        private readonly IWebHostEnvironment _env;

        public FileService(IWebHostEnvironment env)
        {
            _env = env;
        }

        public async Task<string> UploadFileAsync(
            IFormFile file,
            string folderName)
        {
            var uploadPath = Path.Combine(
                _env.WebRootPath,
                "uploads",
                folderName);

            if (!Directory.Exists(uploadPath))
            {
                Directory.CreateDirectory(uploadPath);
            }

            var fileName = Guid.NewGuid() +
                           Path.GetExtension(file.FileName);

            var filePath = Path.Combine(uploadPath, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            return $"uploads/{folderName}/{fileName}";
        }

        public async Task<IEnumerable<string>> UploadFilesAsync(
            IEnumerable<IFormFile> files,
            string folderName)
        {
            var uploadedFiles = new List<string>();

            foreach (var file in files)
            {
                uploadedFiles.Add(await UploadFileAsync(file, folderName));
            }

            return uploadedFiles;
        }

        public void DeleteFile(string relativePath)
        {
            if (string.IsNullOrWhiteSpace(relativePath))
                return;

            var filePath = Path.Combine(_env.WebRootPath, relativePath);

            if (File.Exists(filePath))
            {
                File.Delete(filePath);
            }
        }
    }
}