using static ClapStudio.Interface.HierarchyItemMetadata;

namespace ClapStudio.Interface
{
    public abstract class HierarchyItem(HierarchyItemMetadata metadata)
    {
        private readonly HierarchyItemMetadata m_Metadata = metadata;
        private HierarchyFolder? m_Parent;
        private readonly Guid m_ID = Guid.NewGuid();

        public HierarchyItemMetadata Metadata => m_Metadata;
        public HierarchyFolder? Parent => m_Parent;
        public string MetadataName => m_Metadata.Name;
        public Guid ID => m_ID;

        internal void SetParent(HierarchyFolder parent) => m_Parent = parent;
        public void SetName(string name) => m_Metadata.SetName(name);

        public string GetFullPath()
        {
            if (m_Parent == null)
                return m_Metadata.Name;
            return $"{m_Parent.GetFullPath()}/{m_Metadata.Name}";
        }
    }
}
