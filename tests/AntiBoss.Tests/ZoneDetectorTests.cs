using AntiBoss.Agent.Services;
using AntiBoss.Shared.Interfaces;
using AntiBoss.Shared.Models;
using FluentAssertions;
using Xunit;

namespace AntiBoss.Tests;

public class ZoneDetectorTests
{
    private readonly ZoneDetector _zoneDetector;
    private readonly AppConfiguration _config;

    public ZoneDetectorTests()
    {
        _zoneDetector = new ZoneDetector();
        _config = new AppConfiguration
        {
            ZoneSizePct = 5,
            MultiMonitorMode = "primary"
        };
        _zoneDetector.Initialize(_config);
    }

    [Fact]
    public void DetectZone_WhenCursorInTopLeft_ShouldReturnTL()
    {
        // Arrange
        var position = new CursorPosition { X = 10, Y = 10 };

        // Act
        var result = _zoneDetector.DetectZone(position);

        // Assert
        result.Should().Be(ZoneType.TL);
    }

    [Fact]
    public void DetectZone_WhenCursorInTopRight_ShouldReturnTR()
    {
        // Arrange
        var screenWidth = System.Windows.Forms.Screen.PrimaryScreen.Bounds.Width;
        var position = new CursorPosition { X = screenWidth - 10, Y = 10 };

        // Act
        var result = _zoneDetector.DetectZone(position);

        // Assert
        result.Should().Be(ZoneType.TR);
    }

    [Fact]
    public void DetectZone_WhenCursorInCenter_ShouldReturnNull()
    {
        // Arrange
        var screenWidth = System.Windows.Forms.Screen.PrimaryScreen.Bounds.Width;
        var screenHeight = System.Windows.Forms.Screen.PrimaryScreen.Bounds.Height;
        var position = new CursorPosition 
        { 
            X = screenWidth / 2, 
            Y = screenHeight / 2 
        };

        // Act
        var result = _zoneDetector.DetectZone(position);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void IsInZone_WhenCursorInZone_ShouldReturnTrue()
    {
        // Arrange
        var position = new CursorPosition { X = 10, Y = 10 };

        // Act
        var result = _zoneDetector.IsInZone(position, ZoneType.TL);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void IsInZone_WhenCursorOutsideZone_ShouldReturnFalse()
    {
        // Arrange
        var screenWidth = System.Windows.Forms.Screen.PrimaryScreen.Bounds.Width;
        var screenHeight = System.Windows.Forms.Screen.PrimaryScreen.Bounds.Height;
        var position = new CursorPosition 
        { 
            X = screenWidth / 2, 
            Y = screenHeight / 2 
        };

        // Act
        var result = _zoneDetector.IsInZone(position, ZoneType.TL);

        // Assert
        result.Should().BeFalse();
    }
}
