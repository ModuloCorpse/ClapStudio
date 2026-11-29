using ClapStudio.Interface;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media.Imaging;
using System.ComponentModel;
using Windows.Storage;
using Windows.Storage.FileProperties;

namespace ClapStudio.Core.ResourceViewModule
{
    public sealed partial class VideoFileResourceItemView : Grid
    {
        private readonly ResourceView m_ResourceView;
        private readonly ProjectResource m_Resource;
        private BitmapImage? m_Thumbnail;

        public ProjectResource Resource => m_Resource;

        public VideoFileResourceItemView(ResourceView resourceView, ProjectResource resource)
        {
            InitializeComponent();
            m_ResourceView = resourceView;
            m_Resource = resource;
            ToolTipService.SetToolTip(this, resource.Path);
            ResourceName.Text = resource.DisplayName;
            ThumbnailImage.Visibility = Visibility.Collapsed;
            ThumbnailGlyph.Visibility = Visibility.Visible;
            ThumbnailGlyph.Glyph = resource.ResourceType switch
            {
                ProjectResource.EResourceType.Video => "\uE714",
                ProjectResource.EResourceType.Audio => "\uE8D6",
                ProjectResource.EResourceType.Image => "\uEB9F",
                _ => "\uE7C3"
            };
            _ = LoadThumbnailAsync();
        }

        private async Task LoadThumbnailAsync()
        {
            try
            {
                StorageFile file = await StorageFile.GetFileFromPathAsync(m_Resource.Path);
                ThumbnailMode mode = m_Resource.ResourceType switch
                {
                    ProjectResource.EResourceType.Video => ThumbnailMode.VideosView,
                    ProjectResource.EResourceType.Audio => ThumbnailMode.MusicView,
                    ProjectResource.EResourceType.Image => ThumbnailMode.PicturesView,
                    _ => ThumbnailMode.DocumentsView
                };

                StorageItemThumbnail? thumbnail = await file.GetThumbnailAsync(mode, 256);
                if (thumbnail is null)
                    return;

                BitmapImage image = new();
                await image.SetSourceAsync(thumbnail);
                m_Thumbnail = image;
                DispatcherQueue.TryEnqueue(() =>
                {
                    ThumbnailImage.Source = m_Thumbnail;
                    ThumbnailImage.Visibility = Visibility.Visible;
                    ThumbnailGlyph.Visibility = Visibility.Collapsed;
                });
            }
            catch (FileNotFoundException)
            {
                DispatcherQueue.TryEnqueue(() =>
                {
                    ThumbnailGlyph.Glyph = "\uE7BA";
                    ThumbnailGlyph.Visibility = Visibility.Visible;
                    ThumbnailImage.Visibility = Visibility.Collapsed;
                });
            }
            catch { }
        }

        private void OnItemDoubleTapped(object _, DoubleTappedRoutedEventArgs __) => m_ResourceView.OnVideoFileDoubleTapped(this);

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
