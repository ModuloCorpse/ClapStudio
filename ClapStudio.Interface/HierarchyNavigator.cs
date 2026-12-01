namespace ClapStudio.Interface
{
    public class HierarchyNavigator
    {
        private HierarchyFolder? m_CurrentFolder;

        public HierarchyFolder? Current => m_CurrentFolder;

        public event Action? CurrentChanged;

        public void SetCurrentFolder(HierarchyFolder? newCurrent)
        {
            m_CurrentFolder = newCurrent;
            CurrentChanged?.Invoke();
        }

        public string GetCurrentPath() => m_CurrentFolder?.GetFullPath() ?? string.Empty;

        public bool CanBack() => (m_CurrentFolder != null && m_CurrentFolder.Parent != null);
        public bool Back()
        {
            if (CanBack())
            {
                SetCurrentFolder(m_CurrentFolder!.Parent);
                return true;
            }
            return false;
        }

        public bool MoveTo(string[] path)
        {
            if (m_CurrentFolder == null)
                return false;
            HierarchyFolder? target = m_CurrentFolder.SearchFolder(path, false);
            if (target != null)
            {
                SetCurrentFolder(target);
                return true;
            }
            return false;
        }

        public bool MoveTo(string path)
        {
            if (m_CurrentFolder == null)
                return false;
            string[] splittedPath = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
            return MoveTo(splittedPath);
        }
    }
}
