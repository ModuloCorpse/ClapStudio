using System.Diagnostics.CodeAnalysis;

namespace ClapStudio.Interface
{
    public class HierarchyFolder(string name) : HierarchyItem(new HierarchyItemMetadata(name, string.Empty, DateTime.Now, HierarchyItemMetadata.EItemType.Folder))
    {
        private readonly HierarchyItemCollection<HierarchyFolder> m_Folders = [];
        private readonly HierarchyItemCollection<HierarchyItem> m_Items = [];

        public HierarchyItemCollection<HierarchyFolder> Folders => m_Folders;

        public bool TryGetFolder(string name, [NotNullWhen(true)] out HierarchyFolder? folder) => m_Folders.TryGetItem(name, out folder);

        public IEnumerable<TItemType> ItemsAs<TItemType>() where TItemType : HierarchyItem => m_Items.ItemsAs<TItemType>();
        public IEnumerable<HierarchyFolder> GetFolderOrderedByName() => m_Folders.OrderByName();
        public IEnumerable<HierarchyFolder> GetFolderOrderedByCreationDate() => m_Folders.OrderByCreationDate();
        public IEnumerable<HierarchyFolder> GetFolderOrderedByLastUpdatedDate() => m_Folders.OrderByLastUpdatedDate();
        public IEnumerable<HierarchyItem> GetItemsOrderedByName() => m_Items.OrderByName();
        public IEnumerable<HierarchyItem> GetItemsOrderedByCreationDate() => m_Items.OrderByCreationDate();
        public IEnumerable<HierarchyItem> GetItemsOrderedByLastUpdatedDate() => m_Items.OrderByLastUpdatedDate();
        public IEnumerable<TItemType> GetItemsOrderedByName<TItemType>() where TItemType : HierarchyItem => m_Items.OrderByName().Cast<TItemType>();
        public IEnumerable<TItemType> GetItemsOrderedByCreationDate<TItemType>() where TItemType : HierarchyItem => m_Items.OrderByCreationDate().Cast<TItemType>();
        public IEnumerable<TItemType> GetItemsOrderedByLastUpdatedDate<TItemType>() where TItemType : HierarchyItem => m_Items.OrderByLastUpdatedDate().Cast<TItemType>();
        public bool RenameFolder(string oldName, string newName) => m_Folders.Rename(oldName, newName);
        public bool RenameItem(string oldName, string newName) => m_Items.Rename(oldName, newName);

        private bool TrySearchFolder(string path, [NotNullWhen(true)] out HierarchyFolder? folder)
        {
            if (path == "..")
            {
                folder = Parent;
                return folder != null;
            }
            else if (path == ".")
            {
                folder = this;
                return true;
            }
            else
                return m_Folders.TryGetItem(path, out folder);
        }

        public HierarchyFolder? SearchFolder(string[] path, bool createMissingFolder = false)
        {
            if (path.Length == 0)
                return this;
            string currentPathPart = path[0];
            string[] nextPath = path.Length > 1 ? path[1..] : [];
            if (TrySearchFolder(currentPathPart, out HierarchyFolder? subDirectory))
            {
                if (nextPath.Length > 0)
                    return subDirectory.SearchFolder(nextPath, createMissingFolder);
                return subDirectory;
            }
            else if (createMissingFolder && currentPathPart != ".." && currentPathPart != ".")
            {
                HierarchyFolder newDirectory = new(currentPathPart);
                m_Folders.Add(newDirectory);
                return newDirectory.SearchFolder(nextPath, createMissingFolder);
            }
            else
                return null;
        }

        public void AddFolder(HierarchyFolder folder)
        {
            folder.SetParent(this);
            m_Folders.Add(folder);
        }
        public void AddFolder(string[] path, HierarchyFolder folder) => SearchFolder(path, true)?.AddFolder(folder);

        public void AddItem(HierarchyItem item)
        {
            item.SetParent(this);
            m_Items.Add(item);
        }
        public void AddItem(string[] path, HierarchyItem item) => SearchFolder(path, true)?.AddItem(item);

        public bool RemoveFolder(string name) => m_Folders.Remove(name);
        public void RemoveFolder(string[] path, string name) => SearchFolder(path, false)?.RemoveFolder(name);

        public bool RemoveItem(HierarchyItem item) => m_Items.Remove(item.Metadata.Name);
        public void RemoveItem(string[] path, HierarchyItem item) => SearchFolder(path, false)?.RemoveItem(item);

        public bool ContainsFolder(string name) => m_Folders.ContainsItem(name);
        public bool ContainsItem(Func<HierarchyItem, bool> predicate) => m_Items.ContainsItem(predicate);

        public bool IsHierarchizedToItem(Func<HierarchyItem, bool> predicate)
        {
            if (m_Items.ContainsItem(predicate))
                return true;
            foreach (KeyValuePair<string, HierarchyFolder> pair in m_Folders)
            {
                if (pair.Value.IsHierarchizedToItem(predicate))
                    return true;
            }
            return false;
        }

        public override HierarchyItem? Duplicate()
        {
            HierarchyFolder newFolder = new(Metadata.Name);
            foreach (HierarchyFolder folder in m_Folders.Items)
            {
                if (folder.Duplicate() is HierarchyFolder duplicatedFolder)
                    newFolder.AddFolder(duplicatedFolder);
            }
            foreach (HierarchyItem item in m_Items.Items)
            {
                if (item.Duplicate() is HierarchyItem duplicatedItem)
                    newFolder.AddItem(duplicatedItem);
            }
            return newFolder;
        }
    }
}