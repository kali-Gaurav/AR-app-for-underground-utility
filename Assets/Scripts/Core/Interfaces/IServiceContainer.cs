namespace GeospatialTesting.Core.Interfaces
{
    public interface IServiceContainer
    {
        void Register<T>(T service);
        T Get<T>();
    }
}