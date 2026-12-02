using ClapStudio.Interface;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using System.Diagnostics;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage;
using Windows.System;

namespace ClapStudio.Core.HierarchyBrowserModule
{
    public sealed partial class HierarchyView : UserControl
    {
        private static readonly Brush ms_BackHighlightBrush = new SolidColorBrush(Colors.DodgerBlue);
        private static readonly string ms_MoveFormat = "ClapStudio.HierarchyItems";

        private readonly ProjectSession m_Session;
        private readonly HierarchyNavigator m_Navigator = new();
        private HierarchyViewItem? m_RenamingItem;
        private readonly List<HierarchyViewItem> m_DraggedItems = [];
        private readonly List<HierarchyViewItem> m_ItemsToPaste = [];
        private bool m_IsCut = false;

        internal HierarchyFolder? GetCurrentFolder() => m_Navigator.Current;

        public HierarchyView(ProjectSession session)
        {
            m_Session = session;
            InitializeComponent();

            AddControlAccelerator(VirtualKey.C, OnCopyInvoked);
            AddControlAccelerator(VirtualKey.X, OnCutInvoked);
            AddControlAccelerator(VirtualKey.V, OnPasteInvoked);
            AddControlAccelerator(VirtualKey.Delete, OnDeleteInvoked, VirtualKeyModifiers.None);

            m_Session.CurrentChanged += OnProjectChanged;
            m_Navigator.CurrentChanged += OnCurrentFolderChanged;
            OnProjectChanged();
        }

        private void AddControlAccelerator(VirtualKey key, Windows.Foundation.TypedEventHandler<KeyboardAccelerator, KeyboardAcceleratorInvokedEventArgs> handler, VirtualKeyModifiers modifiers = VirtualKeyModifiers.Control)
        {
            KeyboardAccelerator accelerator = new() { Key = key, Modifiers = modifiers };
            accelerator.Invoked += handler;
            KeyboardAccelerators.Add(accelerator);
        }

        private void OnProjectChanged()
        {
            m_DraggedItems.Clear();
            if (m_Session.Current is Project project)
                m_Navigator.SetCurrentFolder(project.Resources);
            else
                m_Navigator.SetCurrentFolder(null);
        }

        private void OnCurrentFolderChanged()
        {
            DispatcherQueue.TryEnqueue(() =>
            {
                ItemsGrid.Items.Clear();
                HierarchyFolder? folder = m_Navigator.Current;
                string currentPath = m_Navigator.GetCurrentPath();
                if (folder != null)
                {
                    IEnumerable<HierarchyFolder> alphabeticallyOrderedSubFolders = folder.GetFolderOrderedByName();
                    foreach (HierarchyFolder subFolder in alphabeticallyOrderedSubFolders)
                        ItemsGrid.Items.Add(new FolderHierarchyViewItem(this, subFolder));

                    IEnumerable<ProjectResource> alphabeticallyOrderedResources = folder.GetItemsOrderedByName<ProjectResource>();
                    foreach (ProjectResource resource in alphabeticallyOrderedResources)
                    {
                        ItemsGrid.Items.Add(resource.Metadata.ItemType switch
                        {
                            HierarchyItemMetadata.EItemType.Video => new VideoResourceHierarchyViewItem(this, resource),
                            _ => new ProjectResourceHierarchyViewItem(this, resource)
                        });
                    }
                }

                EmptyHint.Visibility = ItemsGrid.Items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
                BackButton.IsEnabled = m_Navigator.CanBack();
                PathText.Text = currentPath;
            });
        }



        public void Refresh()
        {
            DispatcherQueue.TryEnqueue(() =>
            {
                try
                {
                    IEnumerable<HierarchyViewItem> itemsEnumerable = ItemsGrid.Items.OfType<HierarchyViewItem>();
                    Dictionary<Guid, HierarchyViewItem> items = itemsEnumerable.ToDictionary(item => item.ID);
                    List<HierarchyViewItem> newItems = [];
                    HierarchyFolder? folder = m_Navigator.Current;
                    string currentPath = m_Navigator.GetCurrentPath();
                    if (folder != null)
                    {
                        IEnumerable<HierarchyFolder> alphabeticallyOrderedSubFolders = folder.GetFolderOrderedByName();
                        foreach (HierarchyFolder subFolder in alphabeticallyOrderedSubFolders)
                        {
                            if (items.TryGetValue(subFolder.ID, out HierarchyViewItem? cachedItem) == false)
                                cachedItem = new FolderHierarchyViewItem(this, subFolder);
                            else
                                items.Remove(subFolder.ID);
                            newItems.Add(cachedItem);
                        }

                        IEnumerable<ProjectResource> alphabeticallyOrderedResources = folder.GetItemsOrderedByName<ProjectResource>();
                        foreach (ProjectResource resource in alphabeticallyOrderedResources)
                        {
                            if (items.TryGetValue(resource.ID, out HierarchyViewItem? cachedItem) == false)
                            {
                                cachedItem = resource.Metadata.ItemType switch
                                {
                                    HierarchyItemMetadata.EItemType.Video => new VideoResourceHierarchyViewItem(this, resource),
                                    _ => new ProjectResourceHierarchyViewItem(this, resource)
                                };
                            }
                            else
                                items.Remove(resource.ID);
                            newItems.Add(cachedItem);
                        }
                    }

                    //Removing items that are no longer present in the folder
                    foreach (HierarchyViewItem item in items.Values)
                        ItemsGrid.Items.Remove(item);

                    //Adding new items that are not present in the current display and sort already present items
                    for (int index = 0; index < newItems.Count; index++)
                    {
                        HierarchyViewItem desiredItem = newItems[index];

                        if (index >= ItemsGrid.Items.Count)
                            ItemsGrid.Items.Add(newItems[index]);
                        else
                        {
                            int currentIndex = ItemsGrid.Items.IndexOf(desiredItem);
                            if (currentIndex == -1)
                            {
                                ItemsGrid.Items.Insert(index, desiredItem);
                            }
                            else if (currentIndex != index)
                            {
                                ItemsGrid.Items.RemoveAt(currentIndex);
                                ItemsGrid.Items.Insert(index, desiredItem);
                            }
                        }
                    }

                    EmptyHint.Visibility = ItemsGrid.Items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
                    BackButton.IsEnabled = m_Navigator.CanBack();
                    PathText.Text = currentPath;
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"Error refreshing HierarchyView: {ex}");
                }
            });
        }

        private void OnDragOver(object sender, DragEventArgs dragEventArgs)
        {
            if (m_Navigator.Current != null && dragEventArgs.DataView.Contains(StandardDataFormats.StorageItems))
            {
                dragEventArgs.AcceptedOperation = DataPackageOperation.Copy;
                dragEventArgs.DragUIOverride.Caption = "Add to resources";
            }
        }

        private static async Task ImportAsync(IStorageItem item, HierarchyFolder target, Project project)
        {
            switch (item)
            {
                case StorageFile file when file.Path.Length > 0 && !target.ContainsItem(item => item is ProjectResource resource && string.Equals(resource.Path, file.Path, StringComparison.OrdinalIgnoreCase)):
                {
                    target.AddItem(new ProjectResource(file.Path));
                    break;
                }
                case StorageFolder folder:
                {
                    if (!target.TryGetFolder(folder.DisplayName, out HierarchyFolder? subFolder))
                    {
                        subFolder = new HierarchyFolder(folder.DisplayName);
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
            HierarchyFolder? target = m_Navigator.Current;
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

        private void OnBackButtonClick(object _, RoutedEventArgs __) => m_Navigator.Back();

        internal void RenameFolder(HierarchyFolder folder, string newName)
        {
            string oldName = folder.Metadata.Name;
            if (m_Navigator.Current != null && m_Navigator.Current.RenameFolder(oldName, newName))
                Refresh();
        }

        internal void RenameResource(ProjectResource resource, string newName)
        {
            string oldName = resource.Metadata.Name;
            if (m_Navigator.Current != null && m_Navigator.Current.RenameItem(oldName, newName))
                Refresh();
        }

        internal void OnFolderDoubleTapped(FolderHierarchyViewItem view) => m_Navigator.MoveTo([view.Folder.Metadata.Name]);

        private static void TemporaryDoubleTappedOnResource(ProjectResource resource)
        {
            Process.Start(new ProcessStartInfo()
            {
                FileName = resource.Path,
                UseShellExecute = true
            });
        }

        internal void OnVideoFileDoubleTapped(ProjectResourceHierarchyViewItem view)
        {
            TemporaryDoubleTappedOnResource(view.Resource);
            // TODO: Implement video file double-tap behavior
        }

        internal void OnFileDoubleTapped(ProjectResourceHierarchyViewItem view)
        {
            TemporaryDoubleTappedOnResource(view.Resource);
            // TODO: Implement file double-tap behavior
        }

        private void OnNewFolderClick(object sender, RoutedEventArgs e)
        {
            HierarchyFolder? current = m_Navigator.Current;
            if (current == null)
                return;
            string name = "New folder";
            for (int index = 1; current.ContainsFolder(name); index++)
                name = $"New folder ({index})";
            current.AddFolder(new HierarchyFolder(name));
            Refresh();
        }

        public bool ContainsItem(string name)
        {
            if (m_Navigator.Current is HierarchyFolder currentFolder)
                return currentFolder.ContainsFolder(name) || currentFolder.ContainsItem(item => item.Metadata.Name == name);
            return false;
        }

        internal void NotifyRenameStarted(HierarchyViewItem item)
        {
            if (m_RenamingItem != null && m_RenamingItem != item)
                m_RenamingItem.EndRename();
            m_RenamingItem = item;
        }

        internal void NotifyRenameEnded(HierarchyViewItem item)
        {
            if (m_RenamingItem == item)
                m_RenamingItem = null;
        }

        private void OnCopyInvoked(KeyboardAccelerator _, KeyboardAcceleratorInvokedEventArgs args)
        {
            if (FocusManager.GetFocusedElement(XamlRoot) is TextBox)
                return;
            FillClipboard(false);
            args.Handled = true;
        }

        private void OnCutInvoked(KeyboardAccelerator _, KeyboardAcceleratorInvokedEventArgs args)
        {
            if (FocusManager.GetFocusedElement(XamlRoot) is TextBox)
                return;
            FillClipboard(true);
            args.Handled = true;
        }

        private void OnPasteInvoked(KeyboardAccelerator _, KeyboardAcceleratorInvokedEventArgs args)
        {
            if (FocusManager.GetFocusedElement(XamlRoot) is TextBox)
                return;
            HandlePaste();
            args.Handled = true;
        }

        private void FillClipboard(bool isCut)
        {
            HierarchyViewItem[] selectedItems = [.. ItemsGrid.SelectedItems.OfType<HierarchyViewItem>()];
            if (selectedItems.Length == 0)
                return;
            m_ItemsToPaste.Clear();
            m_ItemsToPaste.AddRange(selectedItems);
            m_IsCut = isCut;
        }

        private void DeleteSelectedItems()
        {
            HierarchyViewItem[] selectedItems = [.. ItemsGrid.SelectedItems.OfType<HierarchyViewItem>()];
            if (selectedItems.Length == 0)
                return;
            foreach (HierarchyViewItem item in selectedItems)
                item.Delete();
        }

        private void OnDeleteInvoked(KeyboardAccelerator _, KeyboardAcceleratorInvokedEventArgs args)
        {
            if (FocusManager.GetFocusedElement(XamlRoot) is TextBox)
                return;
            DeleteSelectedItems();
            args.Handled = true;
        }

        private void OnDragItemsStarting(object _, DragItemsStartingEventArgs dragItemsStartingEventArgs)
        {
            m_DraggedItems.Clear();
            m_DraggedItems.AddRange(dragItemsStartingEventArgs.Items.OfType<HierarchyViewItem>());
            if (m_DraggedItems.Count == 0)
            {
                dragItemsStartingEventArgs.Cancel = true;
                return;
            }

            dragItemsStartingEventArgs.Data.RequestedOperation = DataPackageOperation.Move;
            dragItemsStartingEventArgs.Data.SetData(ms_MoveFormat, "move");
        }

        private void OnDragItemsCompleted(ListViewBase _, DragItemsCompletedEventArgs __) => m_DraggedItems.Clear();

        internal bool CanDropOn(FolderHierarchyViewItem target) => m_DraggedItems.Any(item => !ReferenceEquals(item, target));

        internal void MoveDraggedItemsInto(FolderHierarchyViewItem target) => MoveDraggedItems(target.Folder, target);

        private void MoveDraggedItems(HierarchyFolder destination, HierarchyViewItem? excluded)
        {
            HierarchyViewItem[] draggedItemsArray = [..m_DraggedItems];
            m_DraggedItems.Clear();
            MoveHierarchyViewItems(draggedItemsArray, destination, excluded);
        }

        private void HandlePaste()
        {
            HierarchyFolder? destination = m_Navigator.Current;
            if (destination != null)
            {
                HierarchyViewItem[] itemsToPasteArray = [.. m_ItemsToPaste];
                if (m_IsCut)
                {
                    m_ItemsToPaste.Clear();
                    MoveHierarchyViewItems(itemsToPasteArray, destination, null);
                }
                else
                    CopyHierarchyViewItems(itemsToPasteArray, destination, null);
            }
        }

        private void MoveHierarchyViewItems(HierarchyViewItem[] viewItems, HierarchyFolder destination, HierarchyViewItem? excluded)
        {
            foreach (HierarchyViewItem viewItem in viewItems)
            {
                if (ReferenceEquals(viewItem, excluded) || destination.ContainsFolder(viewItem.DisplayName) || destination.ContainsItem(i => i.Metadata.Name == viewItem.DisplayName))
                    continue;
                viewItem.TryMoveTo(destination);
            }
            Refresh();
        }

        private void CopyHierarchyViewItems(HierarchyViewItem[] viewItems, HierarchyFolder destination, HierarchyViewItem? excluded)
        {
            foreach (HierarchyViewItem viewItem in viewItems)
            {
                if (ReferenceEquals(viewItem, excluded) || destination.ContainsFolder(viewItem.DisplayName) || destination.ContainsItem(i => i.Metadata.Name == viewItem.DisplayName))
                    continue;
                viewItem.TryCopyTo(destination);
            }
            Refresh();
        }

        private void OnBackButtonDragOver(object sender, DragEventArgs dragEventArgs)
        {
            if (m_DraggedItems.Count == 0)
                return;

            HierarchyFolder? current = m_Navigator.Current;
            if (current == null)
                return;

            HierarchyFolder? parent = current.Parent;
            if (parent == null)
                return;

            dragEventArgs.AcceptedOperation = DataPackageOperation.Move;
            dragEventArgs.DragUIOverride.Caption = $"Move to {parent.Metadata.Name}";
            BackButton.Background = ms_BackHighlightBrush;
            dragEventArgs.Handled = true;
        }

        private void OnBackButtonDragLeave(object _, DragEventArgs __) => BackButton.ClearValue(BackgroundProperty);

        private void OnBackButtonDrop(object _, DragEventArgs dragEventArgs)
        {
            BackButton.ClearValue(BackgroundProperty);
            if (m_DraggedItems.Count == 0)
                return;

            HierarchyFolder? current = m_Navigator.Current;
            if (current == null)
                return;

            HierarchyFolder? parent = current.Parent;
            if (parent == null)
                return;

            MoveDraggedItems(parent, null);
            dragEventArgs.Handled = true;
        }
    }
}
