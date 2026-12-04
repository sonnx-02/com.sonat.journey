using System.Collections.Generic;
using Sonat.Core.Persistence;

namespace Sonat.Journey.EditorTests
{
    internal sealed class InMemoryStorageBackend : IStorageBackend
    {
        private readonly Dictionary<string, object> m_Values = new Dictionary<string, object>();

        public void Write<T>(string key, T value) => m_Values[key] = value;

        public bool TryRead<T>(string key, out T value)
        {
            if (m_Values.TryGetValue(key, out var raw) && raw is T typed)
            {
                value = typed;
                return true;
            }

            value = default;
            return false;
        }

        public T Read<T>(string key) => TryRead<T>(key, out var value) ? value : default;
        public bool Has(string key) => m_Values.ContainsKey(key);
        public void Delete(string key) => m_Values.Remove(key);
        public void Commit() { }
        public void Init() { }
        public void Dispose() { }
    }
}
