using ClapStudio.Interface;
using Microsoft.UI.Xaml.Controls;

namespace ClapStudio.Core.HierarchyBrowserModule
{
    public class ProjectResourceHierarchyViewItem : HierarchyViewItem
    {
        private readonly ProjectResource m_Resource;

        public ProjectResource Resource => m_Resource;

        public ProjectResourceHierarchyViewItem(HierarchyView resourceView, ProjectResource resource) : base(resourceView, resource.Metadata.Name, resource.Metadata.Description, resource.ID)
        {
            m_Resource = resource;
            SetThumbnailGlyph("\uE7C3");
        }

        protected override void FillMenu(ref MenuFlyout menu)
        {
            //TODO
        }

        protected override void OnDoubleTapped() => m_HierarchyView.OnFileDoubleTapped(this);

        protected override bool IsNameValid(string name) => true;

        protected override void OnRename(string newName) => m_HierarchyView.RenameResource(m_Resource, newName);

        protected override void OnDelete()
        {
            HierarchyFolder? currentFolder = m_HierarchyView.GetCurrentFolder();
            if (currentFolder != null && currentFolder.RemoveItem(m_Resource))
                m_HierarchyView.Refresh();
        }

        public override bool TryMoveTo(HierarchyFolder target)
        {
            if (ReferenceEquals(m_Resource.Parent, target))
                return false;
            if ((m_Resource.Parent?.RemoveItem(m_Resource) ?? false) == false)
                return false;
            target.AddItem(m_Resource);
            return true;
        }

        public override bool TryCopyTo(HierarchyFolder target)
        {
            if (ReferenceEquals(m_Resource.Parent, target))
                return false;
            if (m_Resource.Duplicate() is ProjectResource duplicatedResource)
            {
                target.AddItem(duplicatedResource);
                return true;
            }
            return false;
        }
    }
}
