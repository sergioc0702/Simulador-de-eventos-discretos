namespace Simulador.Application;

public enum ProjectFormatError { InvalidJson, UnsupportedVersion, InvalidProject }

public sealed class ProjectFormatException(string message, ProjectFormatError error,
    string? jsonPath = null, Exception? innerException = null) : Exception(message, innerException)
{
    public ProjectFormatError Error { get; } = error;
    public string? JsonPath { get; } = jsonPath;
}
