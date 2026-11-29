using ClapStudio.Interface;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;

namespace ClapStudio.Core.ResourceViewModule
{
    public sealed partial class FileResourceItemView : Grid
    {
        private readonly ResourceView m_ResourceView;
        private readonly ProjectResource m_Resource;

        public ProjectResource Resource => m_Resource;

        public FileResourceItemView(ResourceView resourceView, ProjectResource resource)
        {
            InitializeComponent();
            m_ResourceView = resourceView;
            m_Resource = resource;
            ResourceName.Text = resource.DisplayName;
            ToolTipService.SetToolTip(this, resource.Path);
        }

        private void OnItemDoubleTapped(object _, DoubleTappedRoutedEventArgs __) => m_ResourceView.OnFileDoubleTapped(this);

        private async void OnRenameClick(object sender, RoutedEventArgs e)
        {
            string? newName = await m_ResourceView.PromptForNameAsync(m_Resource.DisplayName);
            if (newName != null)
            {
                m_Resource.SetDisplayName(newName);
                ResourceName.Text = m_Resource.DisplayName;
            }
        }

        private void OnDeleteClick(object sender, RoutedEventArgs e)
        {
            ResourcesFolder<ProjectResource>? currentFolder = m_ResourceView.GetCurrentFolder();
            if (currentFolder != null && currentFolder.RemoveResource(m_Resource))
                m_ResourceView.Refresh();
        }
    }
}
