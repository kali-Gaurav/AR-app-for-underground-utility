using GeospatialTesting.Configuration;

namespace GeospatialTesting.Core.Interfaces
{
    public interface IConfigurationService
    {
        ProjectSettings Settings { get; }
    }
}