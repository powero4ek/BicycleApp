using System;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace VeloDrive.Services
{
    public static class ImageService
    {
        private const string PlaceholderFileName = "picture.png";

        public static string ImagesDirectory
        {
            get { return Path.Combine(AppContext.BaseDirectory, "Images"); }
        }

        /// <summary>Фото товара; если файла нет или он не указан — изображение-заглушка.</summary>
        public static ImageSource LoadProductImage(string fileName, int decodePixelWidth)
        {
            string path = Path.Combine(ImagesDirectory, PlaceholderFileName);

            if (!string.IsNullOrWhiteSpace(fileName))
            {
                string photoPath = Path.Combine(ImagesDirectory, fileName);

                if (File.Exists(photoPath))
                {
                    path = photoPath;
                }
            }

            return LoadImageFromPath(path, decodePixelWidth);
        }

        /// <summary>Копирует выбранный файл в папку Images под уникальным именем и возвращает это имя.</summary>
        public static string CopyToImagesDirectory(string sourcePath)
        {
            Directory.CreateDirectory(ImagesDirectory);

            string extension = Path.GetExtension(sourcePath);
            string fileName = Guid.NewGuid().ToString("N") + extension;
            File.Copy(sourcePath, Path.Combine(ImagesDirectory, fileName));

            return fileName;
        }

        /// <summary>Загружает изображение из файла; null, если файл не удалось открыть как изображение.</summary>
        public static ImageSource LoadImageFromPath(string path, int decodePixelWidth)
        {
            try
            {
                BitmapImage image = new BitmapImage();
                image.BeginInit();
                // OnLoad читает файл сразу и не блокирует его
                image.CacheOption = BitmapCacheOption.OnLoad;
                image.DecodePixelWidth = decodePixelWidth;
                image.UriSource = new Uri(path, UriKind.Absolute);
                image.EndInit();
                image.Freeze();
                return image;
            }
            catch (Exception)
            {
                return null;
            }
        }
    }
}
