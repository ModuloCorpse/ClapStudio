using ClapStudio.Interface;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.ApplicationModel.DataTransfer;

namespace ClapStudio.Core.HierarchyBrowserModule
{
    public class FolderHierarchyViewItem : HierarchyViewItem
    {
        private readonly HierarchyFolder m_Folder;

        public HierarchyFolder Folder => m_Folder;

        public FolderHierarchyViewItem(HierarchyView resourceView, HierarchyFolder folder) : base(resourceView, folder.Metadata.Name, folder.Metadata.Description, folder.ID)
        {
            m_Folder = folder;
            AllowDrop = true;
            DragOver += OnItemDragOver;
            DragLeave += (_, _) => SetDropHighlight(false);
            Drop += OnItemDrop;
            SetThumbnailGlyph("\uE8B7");
        }

        protected override void FillMenu(ref MenuFlyout menu) { }

        protected override void OnDoubleTapped() => m_HierarchyView.OnFolderDoubleTapped(this);

        protected override bool IsNameValid(string name) => true;

        protected override void OnRename(string newName) => m_HierarchyView.RenameFolder(m_Folder, newName);

        protected override void OnDelete()
        {
            HierarchyFolder? currentFolder = m_HierarchyView.GetCurrentFolder();
            if (currentFolder != null && currentFolder.RemoveFolder(m_Folder.Metadata.Name))
                m_HierarchyView.Refresh();
        }

        public override bool TryMoveTo(HierarchyFolder target)
        {
            if (ReferenceEquals(target, m_Folder) || ReferenceEquals(m_Folder.Parent, target))
                return false;
            if ((m_Folder.Parent?.RemoveFolder(m_Folder.Metadata.Name) ?? false) == false)
                return false;
            target.AddFolder(m_Folder);
            return true;
        }

        public override bool TryCopyTo(HierarchyFolder target)
        {
            if (ReferenceEquals(target, m_Folder) || ReferenceEquals(m_Folder.Parent, target))
                return false;
            if (m_Folder.Duplicate() is HierarchyFolder duplicatedFolder)
            {
                target.AddFolder(duplicatedFolder);
                return true;
            }
            return false;
        }

        private void OnItemDragOver(object _, DragEventArgs dragEventArgs)
        {
            if (!m_HierarchyView.CanDropOn(this))
                return;
            dragEventArgs.AcceptedOperation = DataPackageOperation.Move;
            dragEventArgs.DragUIOverride.Caption = $"Move to {m_Folder.Metadata.Name}";
            SetDropHighlight(true);
            dragEventArgs.Handled = true;
        }

        private void OnItemDrop(object _, DragEventArgs dragEventArgs)
        {
            SetDropHighlight(false);
            if (!m_HierarchyView.CanDropOn(this))
                return;
            m_HierarchyView.MoveDraggedItemsInto(this);
            dragEventArgs.Handled = true;
        }
    }
}
