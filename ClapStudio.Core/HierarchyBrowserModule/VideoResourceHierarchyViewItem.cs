using ClapStudio.Interface;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Storage;
using Windows.Storage.FileProperties;

namespace ClapStudio.Core.HierarchyBrowserModule
{
    public class VideoResourceHierarchyViewItem : ProjectResourceHierarchyViewItem
    {
        public VideoResourceHierarchyViewItem(HierarchyView resourceView, ProjectResource resource) : base(resourceView, resource)
        {
            switch (resource.Metadata.ItemType)
            {
                case HierarchyItemMetadata.EItemType.Video:
                {
                    SetThumbnailGlyph("\uE714");
                    break;
                }
                case HierarchyItemMetadata.EItemType.Audio:
                {
                    SetThumbnailGlyph("\uE8D6");
                    break;
                }
                case HierarchyItemMetadata.EItemType.Image:
                {
                    SetThumbnailGlyph("\uEB9F");
                    break;
                }
                default:
                {
                    SetThumbnailGlyph("\uE7C3");
                    break;
                }
            }
            _ = LoadThumbnailAsync();
        }

        private async Task LoadThumbnailAsync()
        {
            try
            {
                StorageFile file = await StorageFile.GetFileFromPathAsync(Resource.Path);
                ThumbnailMode mode = Resource.Metadata.ItemType switch
                {
                    HierarchyItemMetadata.EItemType.Video => ThumbnailMode.VideosView,
                    HierarchyItemMetadata.EItemType.Audio => ThumbnailMode.MusicView,
                    HierarchyItemMetadata.EItemType.Image => ThumbnailMode.PicturesView,
                    _ => ThumbnailMode.DocumentsView
                };

                StorageItemThumbnail? thumbnail = await file.GetThumbnailAsync(mode, 256);
                if (thumbnail == null)
                    return;
                BitmapImage image = new();
                await image.SetSourceAsync(thumbnail);
                SetThumbnailImage(image);
            }
            catch (FileNotFoundException)
            {
                DispatcherQueue.TryEnqueue(() => SetThumbnailGlyph("\uE7BA"));
            }
            catch { }
        }

        protected override void OnDoubleTapped() => m_HierarchyView.OnVideoFileDoubleTapped(this);

        protected override void FillMenu(ref MenuFlyout menu)
        {
            //TODO
        }
    }
}
