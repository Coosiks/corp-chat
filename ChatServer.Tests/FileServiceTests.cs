// ChatServer.Tests/FileServiceTests.cs
using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using ChatServer.Data;
using ChatServer.Models;
using ChatServer.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit;

namespace ChatServer.Tests;

public class FileServiceTests : IDisposable
{
    private readonly string _tempPath;
    private readonly ApplicationDbContext _context;
    private readonly FileService _fileService;

    public FileServiceTests()
    {
        // 1. БД в памяти
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb_" + Guid.NewGuid().ToString())
            .Options;
        _context = new ApplicationDbContext(options);

        // 2. Временная папка
        _tempPath = Path.Combine(Path.GetTempPath(), "ChatServerTests_" + Guid.NewGuid().ToString());
        Directory.CreateDirectory(_tempPath);

        // 3. Мок окружения
        var mockEnv = new Mock<IWebHostEnvironment>();
        mockEnv.Setup(e => e.WebRootPath).Returns(_tempPath);

        // 4. Сервис
        _fileService = new FileService(mockEnv.Object, _context);
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
        if (Directory.Exists(_tempPath))
        {
            Directory.Delete(_tempPath, true);
        }
    }

    private Mock<IFormFile> CreateMockFile(string fileName, byte[] content, string contentType = "application/octet-stream")
    {
        var mockFile = new Mock<IFormFile>();
        mockFile.Setup(f => f.FileName).Returns(fileName);
        mockFile.Setup(f => f.Length).Returns(content.Length);
        mockFile.Setup(f => f.ContentType).Returns(contentType);
        mockFile.Setup(f => f.OpenReadStream()).Returns(new MemoryStream(content));

        mockFile.Setup(f => f.CopyToAsync(It.IsAny<Stream>(), It.IsAny<CancellationToken>()))
            .Returns<Stream, CancellationToken>((stream, token) =>
            {
                stream.Write(content, 0, content.Length);
                return Task.CompletedTask;
            });

        return mockFile;
    }

    [Fact]
    public async Task SaveFileAsync_WithValidTextFile_ReturnsSuccess()
    {
        var content = Encoding.UTF8.GetBytes("Тестовый текст");
        var file = CreateMockFile("document.txt", content, "text/plain");

        var result = await _fileService.SaveFileAsync(file.Object, 1, "testUser");

        Assert.True(result.Success);
        Assert.NotNull(result.FileMessage);
        Assert.Equal("document.txt", result.FileMessage!.FileName);
    }

    [Fact]
    public async Task SaveFileAsync_WithValidImage_ReturnsSuccess()
    {
        var content = new byte[] { 0x89, 0x50, 0x4E, 0x47 }; // PNG header
        var file = CreateMockFile("photo.png", content, "image/png");

        var result = await _fileService.SaveFileAsync(file.Object, 1, "testUser");

        Assert.True(result.Success);
        Assert.NotNull(result.FileMessage);
    }

    [Fact]
    public async Task SaveFileAsync_WithZeroLengthFile_ReturnsError()
    {
        var file = CreateMockFile("empty.txt", Array.Empty<byte>(), "text/plain");

        var result = await _fileService.SaveFileAsync(file.Object, 1, "testUser");

        Assert.False(result.Success);
        Assert.Contains("пуст", result.Error, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task SaveFileAsync_WithOversizedFile_ReturnsError()
    {
        var content = new byte[11 * 1024 * 1024]; // 11 МБ
        var file = CreateMockFile("huge.txt", content, "text/plain");

        var result = await _fileService.SaveFileAsync(file.Object, 1, "testUser");

        Assert.False(result.Success);
        Assert.Contains("слишком большой", result.Error, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task SaveFileAsync_WithExeExtension_ReturnsError()
    {
        var content = new byte[] { 0x4D, 0x5A }; // EXE header
        var file = CreateMockFile("virus.exe", content, "application/octet-stream");

        var result = await _fileService.SaveFileAsync(file.Object, 1, "testUser");

        Assert.False(result.Success);
        Assert.Contains("Недопустимый", result.Error);
    }

    [Fact]
    public async Task SaveFileAsync_WithVoiceFile_SetsIsVoiceTrue()
    {
        var content = new byte[1024];
        var file = CreateMockFile("voice_123.webm", content, "audio/webm");

        var result = await _fileService.SaveFileAsync(file.Object, 1, "testUser", isVoice: true);

        Assert.True(result.Success);
        Assert.NotNull(result.FileMessage);
        Assert.True(result.FileMessage!.IsVoice);
        Assert.False(result.FileMessage.IsFile);
    }

    [Fact]
    public async Task SaveFileAsync_WithRegularFile_SetsIsFileTrue()
    {
        var content = Encoding.UTF8.GetBytes("Текст документа");
        var file = CreateMockFile("doc.txt", content, "text/plain");

        var result = await _fileService.SaveFileAsync(file.Object, 1, "testUser", isVoice: false);

        Assert.True(result.Success);
        Assert.NotNull(result.FileMessage);
        Assert.True(result.FileMessage!.IsFile);
        Assert.False(result.FileMessage.IsVoice);
    }

    [Fact]
    public async Task SaveFileAsync_GeneratesUniqueFileName()
    {
        var content = Encoding.UTF8.GetBytes("Одинаковый контент");
        var file1 = CreateMockFile("same.txt", content, "text/plain");
        var file2 = CreateMockFile("same.txt", content, "text/plain");

        var result1 = await _fileService.SaveFileAsync(file1.Object, 1, "testUser");
        var result2 = await _fileService.SaveFileAsync(file2.Object, 1, "testUser");

        Assert.True(result1.Success && result2.Success);
        Assert.NotEqual(result1.FileMessage!.FileUrl, result2.FileMessage!.FileUrl);
    }

    [Fact]
    public async Task SaveFileAsync_SavesFileToDisk()
    {
        // Arrange
        var content = Encoding.UTF8.GetBytes("Контент для проверки сохранения на диск");
        var file = CreateMockFile("save_test.txt", content, "text/plain");

        // Act
        var result = await _fileService.SaveFileAsync(file.Object, 1, "testUser");

        // Assert
        Assert.True(result.Success, $"Ошибка сохранения: {result.Error}");
        Assert.NotNull(result.FileMessage);

        var savedFileName = Path.GetFileName(result.FileMessage!.FileUrl!);
        var filePath = Path.Combine(_tempPath, "uploads", savedFileName);

        Assert.True(File.Exists(filePath), $"Файл не был создан по пути: {filePath}");

        // Доп. проверка: файл не должен быть пустым
        var fileInfo = new FileInfo(filePath);
        Assert.True(fileInfo.Length > 0, "Сохраненный файл имеет размер 0 байт");
    }

    [Fact]
    public async Task SaveFileAsync_WithMp3File_ReturnsSuccess()
    {
        var content = new byte[2048];
        var file = CreateMockFile("song.mp3", content, "audio/mpeg");

        var result = await _fileService.SaveFileAsync(file.Object, 1, "testUser");

        Assert.True(result.Success);
        Assert.Equal("song.mp3", result.FileMessage!.FileName);
    }

    [Fact]
    public async Task SaveFileAsync_WithDocxFile_ReturnsSuccess()
    {
        var content = new byte[1024];
        var file = CreateMockFile("report.docx", content, "application/vnd.openxmlformats-officedocument.wordprocessingml.document");

        var result = await _fileService.SaveFileAsync(file.Object, 1, "testUser");

        Assert.True(result.Success);
    }

    [Fact]
    public async Task SaveFileAsync_StoresMessageInDatabase()
    {
        var content = Encoding.UTF8.GetBytes("DB тест");
        var file = CreateMockFile("db_test.txt", content, "text/plain");
        var roomId = 42;
        var userId = "user_123";

        var result = await _fileService.SaveFileAsync(file.Object, roomId, userId);

        Assert.True(result.Success);
        var savedMessage = await _context.Messages.FirstOrDefaultAsync(m => m.Id == result.FileMessage!.Id);

        Assert.NotNull(savedMessage);
        Assert.Equal(roomId, savedMessage!.RoomId);
        Assert.Equal(userId, savedMessage.SenderId);
    }

    // === Тесты на блокировку опасных расширений ===
    [Theory]
    [InlineData("malware.bat")]
    [InlineData("script.php")]
    [InlineData("hack.exe")]
    public async Task SaveFileAsync_BlocksDangerousExtensions(string fileName)
    {
        var content = new byte[100];
        var file = CreateMockFile(fileName, content, "application/octet-stream");

        var result = await _fileService.SaveFileAsync(file.Object, 1, "testUser");

        Assert.False(result.Success);
        Assert.Contains("Недопустимый", result.Error);
    }

    [Fact]
    public async Task SaveFileAsync_HandlesMissingExtensionByContentType()
    {
        var content = new byte[500];
        var file = CreateMockFile("no_extension_file", content, "audio/webm");

        var result = await _fileService.SaveFileAsync(file.Object, 1, "testUser", isVoice: true);

        Assert.True(result.Success);
        Assert.EndsWith(".webm", result.FileMessage!.FileUrl);
    }

    [Fact]
    public async Task SaveFileAsync_HandlesNullFile()
    {
        var result = await _fileService.SaveFileAsync(null!, 1, "testUser");

        Assert.False(result.Success);
        Assert.Equal("Файл не выбран или пуст", result.Error);
    }

    [Fact]
    public async Task SaveFileAsync_WithPdfFile_ReturnsSuccess()
    {
        var content = Encoding.UTF8.GetBytes("%PDF-1.4 fake content");
        var file = CreateMockFile("report.pdf", content, "application/pdf");

        var result = await _fileService.SaveFileAsync(file.Object, 1, "testUser");

        Assert.True(result.Success);
    }

    [Fact]
    public async Task SaveFileAsync_WithZipFile_ReturnsSuccess()
    {
        var content = new byte[1024];
        var file = CreateMockFile("archive.zip", content, "application/zip");

        var result = await _fileService.SaveFileAsync(file.Object, 1, "testUser");

        Assert.True(result.Success);
    }

    [Fact]
    public async Task SaveFileAsync_WithJpegFile_ReturnsSuccess()
    {
        var content = new byte[] { 0xFF, 0xD8, 0xFF };
        var file = CreateMockFile("image.jpeg", content, "image/jpeg");

        var result = await _fileService.SaveFileAsync(file.Object, 1, "testUser");

        Assert.True(result.Success);
    }
}