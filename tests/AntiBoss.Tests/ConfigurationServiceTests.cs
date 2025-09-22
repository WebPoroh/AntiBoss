using AntiBoss.Agent.Services;
using AntiBoss.Shared.Interfaces;
using AntiBoss.Shared.Models;
using FluentAssertions;
using Moq;
using Xunit;

namespace AntiBoss.Tests;

public class ConfigurationServiceTests
{
    private readonly string _tempConfigPath;
    private readonly ConfigurationService _configurationService;
    private readonly Mock<IConfigurationService> _mockConfigurationService;

    public ConfigurationServiceTests()
    {
        _tempConfigPath = Path.Combine(Path.GetTempPath(), "test_config.ini");
        _configurationService = new ConfigurationService();
        _mockConfigurationService = new Mock<IConfigurationService>();
    }

    [Fact]
    public async Task LoadConfigurationAsync_WithValidIniFile_ShouldParseCorrectly()
    {
        // Arrange
        var iniContent = @"
[General]
hold_ms = 1000
cooldown_ms = 5000
zone_size_pct = 10
multiMonitorMode = all
verify_hash = true
auth_token = test_token

[Zone:TR]
enabled = true
command = test_command
run_as = service
hold_ms = 500
cooldown_ms = 2000
";

        await File.WriteAllTextAsync(_tempConfigPath, iniContent);

        // Act
        var config = await _configurationService.LoadConfigurationAsync();

        // Assert
        config.Should().NotBeNull();
        config.HoldMs.Should().Be(1000);
        config.CooldownMs.Should().Be(5000);
        config.ZoneSizePct.Should().Be(10);
        config.MultiMonitorMode.Should().Be("all");
        config.VerifyHash.Should().BeTrue();
        config.AuthToken.Should().Be("test_token");

        var trZone = config.Zones["TR"];
        trZone.Should().NotBeNull();
        trZone.Enabled.Should().BeTrue();
        trZone.Command.Should().Be("test_command");
        trZone.RunAs.Should().Be("service");
        trZone.HoldMs.Should().Be(500);
        trZone.CooldownMs.Should().Be(2000);
    }

    [Fact]
    public async Task LoadConfigurationAsync_WithNonExistentFile_ShouldCreateDefault()
    {
        // Arrange
        if (File.Exists(_tempConfigPath))
            File.Delete(_tempConfigPath);

        // Act
        var config = await _configurationService.LoadConfigurationAsync();

        // Assert
        config.Should().NotBeNull();
        config.HoldMs.Should().Be(600);
        config.CooldownMs.Should().Be(3000);
        config.ZoneSizePct.Should().Be(5);
        
        // Проверяем, что создался файл конфигурации
        File.Exists(_tempConfigPath).Should().BeTrue();
    }

    [Fact]
    public void IsZoneEnabled_WithEnabledZone_ShouldReturnTrue()
    {
        // Arrange
        var config = new AppConfiguration();
        config.Zones["TR"] = new ZoneConfiguration { Enabled = true };
        _mockConfigurationService.Setup(x => x.LoadConfigurationAsync()).ReturnsAsync(config);

        // Act
        var result = _mockConfigurationService.Object.IsZoneEnabled(ZoneType.TR);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void IsZoneEnabled_WithDisabledZone_ShouldReturnFalse()
    {
        // Arrange
        var config = new AppConfiguration();
        config.Zones["TR"] = new ZoneConfiguration { Enabled = false };
        _mockConfigurationService.Setup(x => x.LoadConfigurationAsync()).ReturnsAsync(config);

        // Act
        var result = _mockConfigurationService.Object.IsZoneEnabled(ZoneType.TR);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void GetZoneCommand_WithConfiguredZone_ShouldReturnCommand()
    {
        // Arrange
        var config = new AppConfiguration();
        config.Zones["TR"] = new ZoneConfiguration { Command = "test_command" };
        _mockConfigurationService.Setup(x => x.LoadConfigurationAsync()).ReturnsAsync(config);

        // Act
        var result = _mockConfigurationService.Object.GetZoneCommand(ZoneType.TR);

        // Assert
        result.Should().Be("test_command");
    }

    [Fact]
    public void GetZoneCommand_WithUnconfiguredZone_ShouldReturnNull()
    {
        // Arrange
        var config = new AppConfiguration();
        _mockConfigurationService.Setup(x => x.LoadConfigurationAsync()).ReturnsAsync(config);

        // Act
        var result = _mockConfigurationService.Object.GetZoneCommand(ZoneType.TL);

        // Assert
        result.Should().BeNull();
    }

    public void Dispose()
    {
        if (File.Exists(_tempConfigPath))
            File.Delete(_tempConfigPath);
    }
}
