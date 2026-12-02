namespace ClapStudio.Interface
{
    public class Project(string name)
    {
        private readonly HierarchyFolder m_Resources = new(name);
        private string m_Name = name;

        public HierarchyFolder Resources => m_Resources;
        public string Name => m_Name;

        public void SetName(string name) => m_Name = name;
        public bool ContainsResource(string path) => m_Resources.IsHierarchizedToItem(item => item is ProjectResource resource && string.Equals(resource.Path, path, StringComparison.OrdinalIgnoreCase));
    }
}
