namespace TaskProject.AppServices.Cache
{
    public interface ICacheService
    {
        Task<T> GetAsync<T>(string key) where T : class;
        Task SetAsync<T>(string key, T value, int ttlMinutes) where T : class;
        Task RemoveAsync(string key);
    }
}
