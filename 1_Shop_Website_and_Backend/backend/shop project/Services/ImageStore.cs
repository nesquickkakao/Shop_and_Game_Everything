namespace shop_project.Services
{
    public interface IImageStore
    {
        /// <summary>Folder on disk that is served at /uploads.</summary>
        string Root { get; }
        Task<(string? FileName, string? ContentType, string? Error)> SaveProductImageAsync(IFormFile file);
        void Delete(string fileName);
    }

    /// <summary>
    /// Saves product pictures on disk. Safety rules: only real JPEG / PNG / GIF / WebP files are accepted (checked by
    /// their first bytes, not by the file name or the type the browser claims), at most 5 MB, and the stored name is
    /// random so an uploader can never choose a path or overwrite a file. SVG is refused on purpose (it can hold scripts).
    /// </summary>
    public class ImageStore : IImageStore
    {
        public const string UrlPrefix = "/uploads/products/";
        public const int MaxBytes = 5 * 1024 * 1024;
        public const int MaxImagesPerProduct = 8;

        private readonly string _products;
        public string Root { get; }

        public ImageStore(IConfiguration config, IHostEnvironment env)
        {
            string folder = config["Uploads:Folder"] ?? "uploads";
            Root = Path.IsPathRooted(folder) ? folder : Path.Combine(env.ContentRootPath, folder);
            _products = Path.Combine(Root, "products");
            Directory.CreateDirectory(_products);
        }

        public async Task<(string? FileName, string? ContentType, string? Error)> SaveProductImageAsync(IFormFile file)
        {
            if (file == null || file.Length == 0) return (null, null, "The file is empty.");
            if (file.Length > MaxBytes) return (null, null, $"The picture is too big (maximum {MaxBytes / 1024 / 1024} MB).");

            var head = new byte[16];
            int read;
            await using (var s = file.OpenReadStream()) read = await s.ReadAsync(head.AsMemory(0, head.Length));

            var (type, ext) = Detect(head, read);
            if (type == null)
                return (null, null, "Only JPEG, PNG, GIF or WebP pictures are allowed.");

            string name = Guid.NewGuid().ToString("N") + ext;
            await using (var input = file.OpenReadStream())
            await using (var output = File.Create(Path.Combine(_products, name)))
                await input.CopyToAsync(output);

            return (name, type, null);
        }

        public void Delete(string fileName)
        {
            if (fileName != Path.GetFileName(fileName)) return;
            try { File.Delete(Path.Combine(_products, fileName)); } catch (IOException) {  }
        }

        private static (string? Type, string Ext) Detect(byte[] h, int n)
        {
            if (n >= 3 && h[0] == 0xFF && h[1] == 0xD8 && h[2] == 0xFF) return ("image/jpeg", ".jpg");
            if (n >= 8 && h[0] == 0x89 && h[1] == 0x50 && h[2] == 0x4E && h[3] == 0x47 && h[4] == 0x0D && h[5] == 0x0A && h[6] == 0x1A && h[7] == 0x0A) return ("image/png", ".png");
            if (n >= 6 && h[0] == 'G' && h[1] == 'I' && h[2] == 'F' && h[3] == '8' && (h[4] == '7' || h[4] == '9') && h[5] == 'a') return ("image/gif", ".gif");
            if (n >= 12 && h[0] == 'R' && h[1] == 'I' && h[2] == 'F' && h[3] == 'F' && h[8] == 'W' && h[9] == 'E' && h[10] == 'B' && h[11] == 'P') return ("image/webp", ".webp");
            return (null, "");
        }
    }
}
