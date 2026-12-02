namespace ClapStudio.Interface
{
    public class HierarchyItemMetadata(string name, string description, DateTime creationDate, HierarchyItemMetadata.EItemType itemType)
    {
        public enum EItemType
        {
            Folder,
            Video,
            Audio,
            Image,
            Other
        }

        private string m_Name = name;
        private string m_Description = description;
        private DateTime m_CreationDate = creationDate;
        private DateTime m_LastUpdatedDate = DateTime.Now;
        private EItemType m_ItemType = itemType;

        public string Name => m_Name;
        public string Description => m_Description;
        public DateTime CreationDate => m_CreationDate;
        public DateTime LastUpdatedDate => m_LastUpdatedDate;
        public EItemType ItemType => m_ItemType;

        public void UpdateLastUpdatedDate() => m_LastUpdatedDate = DateTime.Now;

        public void SetName(string name)
        {
            m_Name = name;
            UpdateLastUpdatedDate();
        }
        public void SetDescription(string description)
        {
            m_Description = description;
            UpdateLastUpdatedDate();
        }

        public void SetCreationDate(DateTime creationDate)
        {
            m_CreationDate = creationDate;
            UpdateLastUpdatedDate();
        }

        public void SetItemType(EItemType itemType)
        {
            m_ItemType = itemType;
            UpdateLastUpdatedDate();
        }

        public HierarchyItemMetadata Duplicate() => new(m_Name, m_Description, m_CreationDate, m_ItemType);
    }
}
