using ClapStudio.Interface;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;

namespace ClapStudio.Core.ResourceViewModule
{
    public sealed partial class FolderResourceItemView : Grid
    {
        private readonly ResourceView m_ResourceView;
        private ResourcesFolder<ProjectResource> m_Folder;

        public ResourcesFolder<ProjectResource> Folder => m_Folder;

        public FolderResourceItemView(ResourceView resourceView, ResourcesFolder<ProjectResource> folder)
        {
            InitializeComponent();
            m_ResourceView = resourceView;
            m_Folder = folder;
            ResourceName.Text = folder.Name;
            ToolTipService.SetToolTip(this, folder.Name);
        }

        private void OnItemDoubleTapped(object _, DoubleTappedRoutedEventArgs __) => m_ResourceView.OnFolderDoubleTapped(this);

        private async void OnRenameClick(object sender, RoutedEventArgs e)
        {
            string? newName = await m_ResourceView.PromptForNameAsync(m_Folder.Name);
            if (newName != null && m_ResourceView.GetCurrentFolder()?.RenameFolder(m_Folder.Name, newName) == true)
                m_ResourceView.Refresh();
        }

        private void OnDeleteClick(object sender, RoutedEventArgs e)
        {
            ResourcesFolder<ProjectResource>? currentFolder = m_ResourceView.GetCurrentFolder();
            if (currentFolder != null && currentFolder.RemoveFolder(m_Folder.Name))
                m_ResourceView.Refresh();
        }
    }
}
