
using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace TimeCapsuleLab.Services
{
    public class ChartExportService
    {
        public static void ExportToPng(
            Canvas canvas,
            string filePath)
        {
            if (canvas == null)
                throw new ArgumentNullException(nameof(canvas));

            double width = canvas.Width;
            double height = canvas.Height;

            if (width <= 0 || height <= 0)
                throw new ArgumentException(
                    "Invalid chart dimensions.");

            // Make sure layout is updated.
            canvas.Measure(new System.Windows.Size(width, height));
            canvas.Arrange(new System.Windows.Rect(0, 0, width, height));
            canvas.UpdateLayout();

            // Render the Canvas into a bitmap.
            RenderTargetBitmap bitmap = new RenderTargetBitmap(
                (int)width,
                (int)height,
                96,
                96,
                PixelFormats.Pbgra32
            );

            bitmap.Render(canvas);

            // Encode bitmap to PNG.
            PngBitmapEncoder encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));

            using FileStream stream = new FileStream(
                filePath,
                FileMode.Create,
                FileAccess.Write
            );

            encoder.Save(stream);
        }
    }
}
