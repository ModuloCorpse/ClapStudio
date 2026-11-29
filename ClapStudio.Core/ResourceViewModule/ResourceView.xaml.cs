using ClapStudio.Interface;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage;
using static ClapStudio.Interface.ProjectResource;

namespace ClapStudio.Core.ResourceViewModule
{
    public sealed partial class ResourceView : UserControl
    {
        private readonly ProjectSession m_Session;
        private readonly Dictionary<string, Grid> m_ItemCache = new(ReferenceEqualityComparer.Instance);
        // TODO Rework this, not a fan of the List, maybe add a get full path in resource folder
        // Maybe a ResourceFolderNavigator to encapsulate this ?
        private readonly List<ResourcesFolder<ProjectResource>> m_FolderPath = [];
        private readonly Stack<string> m_Path = new();

        internal ResourcesFolder<ProjectResource>? GetCurrentFolder() => m_FolderPath.Count > 0 ? m_FolderPath[^1] : null;

        public ResourceView(ProjectSession session)
        {
            m_Session = session;
            InitializeComponent();

            m_Session.CurrentChanged += OnProjectChanged;
            OnProjectChanged();
        }

        private void OnProjectChanged()
        {
            m_FolderPath.Clear();
            m_ItemCache.Clear();
            if (m_Session.Current is Project project)
                m_FolderPath.Add(project.Resources);
            Refresh();
        }

        public void Refresh()
        {
            DispatcherQueue.TryEnqueue(() =>
            {
                ItemsGrid.Items.Clear();
                ResourcesFolder<ProjectResource>? folder = GetCurrentFolder();
                Dictionary<string, Grid> cache = new(m_ItemCache);
                m_ItemCache.Clear();
                string currentPath = string.Join(" / ", m_Path);
                if (folder != null)
                {
                    //TODO Maybe add a sort order option in ResourceFolder for subfolder storage
                    IEnumerable<ResourcesFolder<ProjectResource>> alphabeticallyOrderedSubFolders = folder.SubFolders.Values.OrderBy(f => f.Name, StringComparer.CurrentCultureIgnoreCase);
                    foreach (ResourcesFolder<ProjectResource> subFolder in alphabeticallyOrderedSubFolders)
                    {
                        string subFolderKey = $"fo:{currentPath}/{subFolder.Name}";
                        if (cache.TryGetValue(subFolderKey, out Grid? cachedItem) == false)
                            cachedItem = new FolderResourceItemView(this, subFolder);
                        m_ItemCache[subFolderKey] = cachedItem;
                        ItemsGrid.Items.Add(cachedItem);
                    }

                    //TODO Maybe add a sort order option in ResourceFolder for resources storage
                    IEnumerable<ProjectResource> alphabeticallyOrderedResources = folder.Resources.OrderBy(r => r.DisplayName, StringComparer.CurrentCultureIgnoreCase);
                    foreach (ProjectResource resource in alphabeticallyOrderedResources)
                    {
                        string subFolderKey = $"fi:{currentPath}/{resource.Path}";
                        if (cache.TryGetValue(subFolderKey, out Grid? cachedItem) == false)
                        {
                            cachedItem = resource.ResourceType switch
                            {
                                EResourceType.Video => new VideoFileResourceItemView(this, resource),
                                _ => new FileResourceItemView(this, resource)
                            };
                        }
                        m_ItemCache[subFolderKey] = cachedItem;
                        ItemsGrid.Items.Add(cachedItem);
                    }
                }

                EmptyHint.Visibility = ItemsGrid.Items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
                BackButton.IsEnabled = m_Path.Count > 1;
                PathText.Text = currentPath;
            });
        }

        private void OnDragOver(object sender, DragEventArgs dragEventArgs)
        {
            if (GetCurrentFolder() is not null && dragEventArgs.DataView.Contains(StandardDataFormats.StorageItems))
            {
                dragEventArgs.AcceptedOperation = DataPackageOperation.Copy;
                dragEventArgs.DragUIOverride.Caption = "Add to resources";
            }
        }

        private static async Task ImportAsync(IStorageItem item, ResourcesFolder<ProjectResource> target, Project project)
        {
            switch (item)
            {
                case StorageFile file when file.Path.Length > 0 && !project.ContainsResource(file.Path):
                {
                    target.AddResource(new ProjectResource(file.Path));
                    break;
                }
                case StorageFolder folder:
                {
                    if (!target.SubFolders.TryGetValue(folder.DisplayName, out ResourcesFolder<ProjectResource>? subFolder))
                    {
                        subFolder = new ResourcesFolder<ProjectResource>(folder.DisplayName);
                        target.AddFolder(subFolder);
                    }
                    foreach (IStorageItem child in await folder.GetItemsAsync())
                        await ImportAsync(child, subFolder, project);
                    break;
                }
            }
        }

        private async void OnDrop(object sender, DragEventArgs dragEventArgs)
        {
            ResourcesFolder<ProjectResource>? target = GetCurrentFolder();
            if (target == null || m_Session.Current == null || !dragEventArgs.DataView.Contains(StandardDataFormats.StorageItems))
                return;

            DragOperationDeferral deferral = dragEventArgs.GetDeferral();
            try
            {
                foreach (IStorageItem item in await dragEventArgs.DataView.GetStorageItemsAsync())
                    await ImportAsync(item, target, m_Session.Current);
            }
            finally
            {
                Refresh();
                deferral.Complete();
            }
        }

        private void OnBackButtonClick(object _, RoutedEventArgs __)
        {
            if (m_FolderPath.Count <= 1)
                return;
            m_Path.Pop();
            m_FolderPath.RemoveAt(m_FolderPath.Count - 1);
            Refresh();
        }

        internal void OnFolderDoubleTapped(FolderResourceItemView view)
        {
            m_Path.Push(view.Folder.Name);
            m_FolderPath.Add(view.Folder);
            Refresh();
        }

        internal void OnVideoFileDoubleTapped(VideoFileResourceItemView view)
        {
            // TODO: Implement video file double-tap behavior
        }

        internal void OnFileDoubleTapped(FileResourceItemView view)
        {
            // TODO: Implement file double-tap behavior
        }

        private void OnNewFolderClick(object sender, RoutedEventArgs e)
        {
            if (GetCurrentFolder() is not ResourcesFolder<ProjectResource> current)
                return;
            string name = "New folder";
            for (int index = 1; current.SubFolders.ContainsKey(name); index++)
                name = $"New folder ({index})";
            current.AddFolder(new ResourcesFolder<ProjectResource>(name));
            Refresh();
        }

        private bool IsNameValid(string oldName, string newName)
        {
            return !string.IsNullOrWhiteSpace(newName) && (oldName == newName || GetCurrentFolder()?.SubFolders.ContainsKey(newName) == false);
        }

        internal async Task<string?> PromptForNameAsync(string oldName)
        {
            TextBox box = new() { Text = oldName };
            box.Loaded += (_, _) =>
            {
                box.Focus(FocusState.Programmatic);
                box.SelectAll();
            };
            ContentDialog dialog = new()
            {
                XamlRoot = XamlRoot,
                Title = "Rename",
                Content = box,
                PrimaryButtonText = "OK",
                CloseButtonText = "Annuler",
                DefaultButton = ContentDialogButton.Primary
            };
            box.TextChanged += (_, _) => dialog.IsPrimaryButtonEnabled = IsNameValid(oldName, box.Text);
            if (await dialog.ShowAsync() == ContentDialogResult.Primary)
                return box.Text.Trim();
            return null;
        }
    }
}
