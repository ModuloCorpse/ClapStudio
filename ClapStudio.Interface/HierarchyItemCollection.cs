using System.Collections;
using System.Diagnostics.CodeAnalysis;

namespace ClapStudio.Interface
{
    public class HierarchyItemCollection<THierarchyItem> : IEnumerable<KeyValuePair<string, THierarchyItem>> where THierarchyItem : HierarchyItem
    {
        private readonly Dictionary<string, THierarchyItem> m_Items = [];

        public THierarchyItem[] Items => [.. m_Items.Values];
        public IEnumerable<TItemType> ItemsAs<TItemType>() where TItemType : HierarchyItem => m_Items.Values.Cast<TItemType>();

        public bool Rename(string key, string newKey)
        {
            newKey = newKey.Trim();
            if (key == newKey)
                return true;
            if (newKey.Length == 0 || !m_Items.TryGetValue(key, out THierarchyItem? folder) || m_Items.ContainsKey(newKey))
                return false;
            m_Items.Remove(key);
            folder.SetName(newKey);
            m_Items[newKey] = folder;
            return true;
        }

        public bool Add(THierarchyItem item) => m_Items.TryAdd(item.Metadata.Name, item);
        public bool Remove(string key) => m_Items.Remove(key);
        public bool ContainsItem(Func<THierarchyItem, bool> predicate) => m_Items.Any(keyValuePair => predicate(keyValuePair.Value));
        public bool ContainsItem(string key) => m_Items.ContainsKey(key);
        public bool TryGetItem(string key, [NotNullWhen(true)] out THierarchyItem? value) => m_Items.TryGetValue(key, out value);
        public bool TryGetItemAs<TItemType>(string key, [NotNullWhen(true)] out TItemType? value)
        {
            if (m_Items.TryGetValue(key, out THierarchyItem? item) && item is TItemType ret)
            {
                value = ret;
                return true;
            }
            value = default;
            return false;
        }

        public IEnumerable<THierarchyItem> OrderByName() => m_Items.Values.OrderBy(item => item.Metadata.Name, StringComparer.CurrentCultureIgnoreCase);
        public IEnumerable<THierarchyItem> OrderByCreationDate() => m_Items.Values.OrderBy(item => item.Metadata.CreationDate);
        public IEnumerable<THierarchyItem> OrderByLastUpdatedDate() => m_Items.Values.OrderBy(item => item.Metadata.LastUpdatedDate);

        public IEnumerator<KeyValuePair<string, THierarchyItem>> GetEnumerator() => ((IEnumerable<KeyValuePair<string, THierarchyItem>>)m_Items).GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable)m_Items).GetEnumerator();
    }
}
