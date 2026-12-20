using System;
using System.ComponentModel;
using System.IO;
using System.Linq;

namespace PDFMerge;

public class FileItem : INotifyPropertyChanged
{
    private bool _useCustomPages;
    private string _pageRange = "";
    private string? _readError;

    public event PropertyChangedEventHandler? PropertyChanged;
    public bool IsPdf => FilePath.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase);
    public int PageCount { get; private set; }
    public bool CanSelectPages => IsPdf && PageCount > 0;
    public string? PageError { get; private set; }
    internal PageSelection? Selection { get; private set; }
    public int SelectedCount => UseCustomPages ? Selection?.Count ?? 0 : PageCount;
    public string PageSummary => PageCount == 0
        ? _readError == null ? "Reading pages..." : ""
        : $"{SelectedCount} of {PageCount} selected";

    public bool UseAllPages
    {
        get => !UseCustomPages;
        set => UseCustomPages = !value;
    }

    public bool UseCustomPages
    {
        get => _useCustomPages;
        set
        {
            if (_useCustomPages == value) return;
            _useCustomPages = value;
            UpdateSelection();
        }
    }

    public string PageRange
    {
        get => _pageRange;
        set
        {
            if (_pageRange == value) return;
            _pageRange = value;
            UpdateSelection();
        }
    }

    internal void SetPageCount(int count, string? error = null)
    {
        PageCount = count;
        _readError = error;
        UpdateSelection();
    }

    private void UpdateSelection()
    {
        var error = _readError;
        Selection = CanSelectPages && UseCustomPages
            ? PageSelection.Parse(PageRange, PageCount, out error)
            : null;
        PageError = error;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null));
    }

    public string FilePath { get; set; }
    public string FileName { get; set; }
    public string FileType { get; set; }
    public string SizeDisplay { get; set; }
    public long FileSize { get; set; }

    public FileItem(string filePath)
    {
        FilePath = filePath;
        PageCount = IsPdf ? 0 : 1;
        var fileInfo = new FileInfo(filePath);
        FileName = fileInfo.Name;
        FileSize = fileInfo.Length;
        SizeDisplay = FormatFileSize(FileSize);
        FileType = DetermineFileType(filePath);
    }

    private static string DetermineFileType(string filePath)
    {
        var extension = Path.GetExtension(filePath).ToLower();
        return extension switch
        {
            ".pdf" => "PDF Document",
            ".png" => "PNG Image",
            ".jpg" or ".jpeg" => "JPEG Image",
            ".bmp" => "Bitmap Image",
            ".gif" => "GIF Image",
            ".tiff" or ".tif" => "TIFF Image",
            _ => "Unknown File"
        };
    }

    private static string FormatFileSize(long bytes)
    {
        const long mb = 1024 * 1024;
        const long kb = 1024;

        if (bytes >= mb)
            return $"{bytes / (double)mb:F2} MB";
        if (bytes >= kb)
            return $"{bytes / (double)kb:F2} KB";
        return $"{bytes} B";
    }

    public static bool IsValidFile(string filePath)
    {
        var validExtensions = new[] { ".pdf", ".png", ".jpg", ".jpeg", ".bmp", ".gif", ".tiff", ".tif" };
        var extension = Path.GetExtension(filePath).ToLower();
        return validExtensions.Contains(extension);
    }
}