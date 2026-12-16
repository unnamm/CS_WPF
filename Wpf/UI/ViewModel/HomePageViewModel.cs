using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Microsoft.Win32;
using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Windows.Graphics.Imaging;

namespace UI.ViewModel
{
    public partial class HomePageViewModel : ObservableObject
    {
        [ObservableProperty] public partial BitmapSource? Image { get; set; }

        readonly ILogger _logger;
        readonly Vision.Ocr _ocr = new(Vision.Ocr.KoKR);

        public HomePageViewModel(ILogger<HomePageViewModel> logger)
        {
            _logger = logger;
        }

        [RelayCommand]
        async Task SelectImage()
        {
            using var _ = _logger.BeginScope("SelectImage");
            try
            {
                var dialog = new OpenFileDialog
                {
                    Filter = "Image Files|*.jpg;*.jpeg;*.png;*.bmp;*.gif"
                };

                if (dialog.ShowDialog() != true)
                    return;

                var stopwatch = Stopwatch.StartNew();
                Image = LoadWithExifRotation(dialog.FileName);
                _logger.LogInformation("load image: {stopwatch}", stopwatch);
                stopwatch.Restart();

                using var softwareBitmap = ToSoftwareBitmap(Image);
                _logger.LogInformation("convert image: {stopwatch}", stopwatch);
                stopwatch.Restart();

                var result = await _ocr.GetOcrAsync(softwareBitmap);
                stopwatch.Stop();
                _logger.LogInformation("ocr: {time}\n{lines}", stopwatch, result.Text);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.Message);
            }
        }

        static BitmapSource LoadWithExifRotation(string path)
        {
            using var stream = File.OpenRead(path);
            var decoder = System.Windows.Media.Imaging.BitmapDecoder.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
            var frame = decoder.Frames[0];

            var angle = 0;
            if (frame.Metadata is BitmapMetadata metadata && metadata.ContainsQuery("System.Photo.Orientation"))
            {
                var orientation = (ushort)(metadata.GetQuery("System.Photo.Orientation"));
                angle = orientation switch
                {
                    6 => 90,
                    3 => 180,
                    8 => 270,
                    _ => 0
                };
            }

            BitmapSource bitmap = angle == 0 ? frame : new TransformedBitmap(frame, new RotateTransform(angle));
            bitmap.Freeze();
            return bitmap;
        }

        static SoftwareBitmap ToSoftwareBitmap(BitmapSource bitmap)
        {
            if (bitmap.Format != PixelFormats.Pbgra32)
                bitmap = new FormatConvertedBitmap(bitmap, PixelFormats.Pbgra32, null, 0);

            var width = bitmap.PixelWidth;
            var height = bitmap.PixelHeight;
            var stride = width * 4;

            var pixels = new byte[stride * height];
            bitmap.CopyPixels(pixels, stride, 0);

            return SoftwareBitmap.CreateCopyFromBuffer(pixels.AsBuffer(), BitmapPixelFormat.Bgra8, width, height, BitmapAlphaMode.Premultiplied);
        }
    }
}
