using AntiBoss.Service.Services;
using AntiBoss.Shared.Interfaces;
using AntiBoss.Shared.Models;
using FluentAssertions;
using Moq;
using Xunit;

namespace AntiBoss.Tests;

public class CommandExecutorTests
{
    private readonly Mock<IConfigurationService> _mockConfigurationService;
    private readonly CommandExecutor _commandExecutor;

    public CommandExecutorTests()
    {
        _mockConfigurationService = new Mock<IConfigurationService>();
        _commandExecutor = new CommandExecutor(_mockConfigurationService.Object);
        
        SetupDefaultConfiguration();
    }

    private void SetupDefaultConfiguration()
    {
        var config = new AppConfiguration
        {
            VerifyHash = false,
            AllowedPaths = "C:\\Windows\\System32;C:\\ProgramData\\AntiBoss\\scripts"
        };
        
        _mockConfigurationService.Setup(x => x.LoadConfigurationAsync())
            .ReturnsAsync(config);
    }

    [Fact]
    public async Task ExecuteCommandAsync_WithValidCommand_ShouldReturnSuccess()
    {
        // Arrange
        var zoneType = ZoneType.TR;
        var command = "echo test";

        // Act
        var result = await _commandExecutor.ExecuteCommandAsync(zoneType, command);

        // Assert
        result.Should().NotBeNull();
        result.Success.Should().BeTrue();
        result.ProcessId.Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task ExecuteCommandAsync_WithEmptyCommand_ShouldReturnError()
    {
        // Arrange
        var zoneType = ZoneType.TR;
        var command = "";

        // Act
        var result = await _commandExecutor.ExecuteCommandAsync(zoneType, command);

        // Assert
        result.Should().NotBeNull();
        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Be("Command is empty");
    }

    [Fact]
    public void IsCommandAllowed_WithSystemCommand_ShouldReturnTrue()
    {
        // Arrange
        var command = "taskkill /IM notepad.exe /F";

        // Act
        var result = _commandExecutor.IsCommandAllowed(command);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void IsCommandAllowed_WithDisallowedCommand_ShouldReturnFalse()
    {
        // Arrange
        var command = "C:\\SomeRandomPath\\malicious.exe";

        // Act
        var result = _commandExecutor.IsCommandAllowed(command);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task GetFileHashAsync_WithExistingFile_ShouldReturnHash()
    {
        // Arrange
        var tempFile = Path.GetTempFileName();
        File.WriteAllText(tempFile, "test content");

        try
        {
            // Act
            var hash = await _commandExecutor.GetFileHashAsync(tempFile);

            // Assert
            hash.Should().NotBeNullOrEmpty();
            hash.Should().HaveLength(64); // SHA256 hex length
        }
        finally
        {
            File.Delete(tempFile);
        }
    }

    [Fact]
    public async Task GetFileHashAsync_WithNonExistentFile_ShouldReturnEmpty()
    {
        // Arrange
        var nonExistentFile = "C:\\NonExistentFile.txt";

        // Act
        var hash = await _commandExecutor.GetFileHashAsync(nonExistentFile);

        // Assert
        hash.Should().BeEmpty();
    }
}
