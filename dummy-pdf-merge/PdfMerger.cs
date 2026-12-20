using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using PdfSharp.Drawing;
using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;

namespace PDFMerge;

public class PdfMerger
{
    public event EventHandler<ProgressChangedEventArgs>? ProgressChanged;

    internal static int ReadPageCount(string path)
    {
        using var source = PdfReader.Open(path, PdfDocumentOpenMode.Import);
        if (source.PageCount == 0)
            throw new InvalidDataException("This PDF has no pages.");
        return source.PageCount;
    }

    public async Task<bool> MergePdfsAsync(List<FileItem> files, string outputPath)
    {
        try
        {
            if (!files.Any())
                throw new ArgumentException("No files to merge");

            var destination = Path.GetFullPath(outputPath);
            if (files.Any(file => Path.GetFullPath(file.FilePath).Equals(destination, StringComparison.OrdinalIgnoreCase)))
                throw new InvalidOperationException("Choose an output file different from the input files.");

            using var mergedPdf = new PdfDocument();
            var totalFiles = files.Count;

            for (int i = 0; i < totalFiles; i++)
            {
                var file = files[i];

                try
                {
                    if (file.IsPdf)
                    {
                        AddPdfPages(mergedPdf, file);
                    }
                    else
                    {
                        ConvertImageToPdfAndAdd(mergedPdf, file.FilePath);
                    }

                    ProgressChanged?.Invoke(this, new ProgressChangedEventArgs((i + 1) * 100 / totalFiles, $"Processing: {file.FileName}"));
                }
                catch (Exception ex)
                {
                    throw new InvalidOperationException($"Error processing file {file.FileName}: {ex.Message}", ex);
                }
            }

            await Task.Run(() => SaveOutput(mergedPdf, destination));
            ProgressChanged?.Invoke(this, new ProgressChangedEventArgs(100, "Merge completed successfully!"));

            return true;
        }
        catch (Exception ex)
        {
            ProgressChanged?.Invoke(this, new ProgressChangedEventArgs(0, $"Error: {ex.Message}"));
            throw;
        }
    }

    private static void SaveOutput(PdfDocument document, string destination)
    {
        // Replace the directory entry instead of writing through a link to an input.
        var temporary = Path.Combine(Path.GetDirectoryName(destination)!, Path.GetRandomFileName());
        var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None);
        try
        {
            using (stream)
                document.Save(stream);
            File.Move(temporary, destination, overwrite: true);
        }
        finally
        {
            File.Delete(temporary);
        }
    }

    private static void AddPdfPages(PdfDocument targetPdf, FileItem file)
    {
        using var source = PdfReader.Open(file.FilePath, PdfDocumentOpenMode.Import);
        if (file.PageError != null)
            throw new InvalidDataException(file.PageError);
        if (file.PageCount > 0 && file.PageCount != source.PageCount)
            throw new InvalidDataException("The page count changed. Remove and re-add the PDF.");

        var pages = file.UseCustomPages
            ? file.Selection?.Pages ?? throw new InvalidDataException("Invalid page selection.")
            : Enumerable.Range(1, source.PageCount);
        foreach (var number in pages)
            targetPdf.AddPage(source.Pages[number - 1]);
    }

    private void ConvertImageToPdfAndAdd(PdfDocument targetPdf, string imagePath)
    {
        try
        {
            using (var xImage = XImage.FromFile(imagePath))
            {
                var page = targetPdf.AddPage();
                page.Width = XUnit.FromPoint(xImage.PointWidth);
                page.Height = XUnit.FromPoint(xImage.PointHeight);

                using (var gfx = XGraphics.FromPdfPage(page))
                {
                    gfx.DrawImage(xImage, 0, 0, page.Width.Point, page.Height.Point);
                }
            }
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Failed to convert image {imagePath} to PDF: {ex.Message}", ex);
        }
    }
}

public class ProgressChangedEventArgs : EventArgs
{
    public int ProgressPercentage { get; }
    public string Message { get; }

    public ProgressChangedEventArgs(int percentage, string message)
    {
        ProgressPercentage = percentage;
        Message = message;
    }
}