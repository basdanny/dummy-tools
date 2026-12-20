# PDF Merge Desktop App

A small app that allows to merge multiple PDF files and images into a single PDF document.

## Select PDF pages
Browse or drop files, then leave **All** selected or choose **Custom** for each PDF.
Enter page numbers starting at 1, separated by commas. Ranges include both endpoints.
For example, `2-4` extracts pages 2, 3 and 4 from a single PDF. `7, 2-4, 4`
includes pages 2, 3, 4 and 7 once each, in their original order.

The output count includes one page per image. Correct any invalid ranges or remove
unreadable PDFs before merging. Save the result to a different file from the inputs.

## Build (.NET)
Run from terminal,  
For debug:  
```powershell
dotnet build
```  
For release (publish):  
```powershell
dotnet publish -c Release -r win-x64 -o:out/
```  

or with additional flags...  
```powershell
dotnet publish -c Release -r win-x64 -p:PublishSingleFile=true --self-contained false -o:out/
```

#### Prerequisites
.NET 8.x
