using Microsoft.Extensions.Caching.Memory;
using System;
using System.Threading.Tasks;

namespace RequestsManagement.Infrastructure.Services
{
    public interface ICacheService
    {
        T Get<T>(string key);
        void Set<T>(string key, T value, TimeSpan? expiration = null);
        void Remove(string key);
    }

    public class CacheService : ICacheService
    {
        private readonly IMemoryCache _cache;

        public CacheService(IMemoryCache cache)
        {
            _cache = cache;
        }

        public T Get<T>(string key)
        {
            _cache.TryGetValue(key, out T cachedItem);
            return cachedItem;
        }

        // שמירה נקייה עם הגדרת תפוגה מוחלטת
        public void Set<T>(string key, T value, TimeSpan? expiration = null)
        {
            var cacheOptions = new MemoryCacheEntryOptions()
                .SetAbsoluteExpiration(expiration ?? TimeSpan.FromMinutes(10));

            _cache.Set(key, value, cacheOptions);
        }

        // מחיקה אקטיבית (Invalidation)
        public void Remove(string key)
        {
            _cache.Remove(key);
        }
    }
}
