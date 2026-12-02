using ClapStudio.Interface;
using Microsoft.UI;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;

namespace ClapStudio.Core.HierarchyBrowserModule
{
    public abstract class HierarchyViewItem : Grid
    {
        protected readonly HierarchyView m_HierarchyView;
        protected readonly Border m_ThumbnailBorder;
        protected readonly TextBlock m_ItemName;
        private readonly Border m_RenameBorder;
        private readonly TextBox m_RenameBox;
        private readonly Guid m_ID;
        private bool m_IsRenaming = false;

        public string DisplayName => m_ItemName.Text;
        public Guid ID => m_ID;

        protected HierarchyViewItem(HierarchyView hierarchyView, string name, string tooltip, Guid id)
        {
            m_HierarchyView = hierarchyView;
            m_ID = id;

            Width = 128;
            Padding = new Thickness(4);
            RowDefinitions.Add(new RowDefinition { Height = new GridLength(96) });
            RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            m_ThumbnailBorder = new Border { CornerRadius = new CornerRadius(4) };
            SetRow(m_ThumbnailBorder, 0);
            ApplyThemeResources();
            ActualThemeChanged += (_, _) => ApplyThemeResources();

            m_ItemName = new TextBlock
            {
                Text = name,
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
                MaxLines = 2,
                TextTrimming = TextTrimming.CharacterEllipsis,
                Margin = new Thickness(0, 4, 0, 0)
            };
            SetRow(m_ItemName, 1);

            m_RenameBox = new TextBox
            {
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.NoWrap,
                AcceptsReturn = false,
                MinHeight = 0,
                Padding = new Thickness(4, 2, 4, 2)
            };
            m_RenameBox.TextChanged += (_, __) => UpdateRenameValidity();
            m_RenameBox.KeyDown += OnRenameKeyDown;
            m_RenameBox.LostFocus += (_, __) => EndRename();

            m_RenameBorder = new Border
            {
                Child = m_RenameBox,
                BorderThickness = new Thickness(2),
                BorderBrush = new SolidColorBrush(Colors.Transparent),
                CornerRadius = new CornerRadius(4),
                Margin = new Thickness(0, 4, 0, 0),
                Visibility = Visibility.Collapsed
            };
            SetRow(m_RenameBorder, 1);

            Children.Add(m_ThumbnailBorder);
            Children.Add(m_ItemName);
            Children.Add(m_RenameBorder);

            Background = new SolidColorBrush(Colors.Transparent);
            DoubleTapped += OnItemDoubleTapped;
            Unloaded += (_, _) => EndRename();
            CreateMenu();
            ToolTipService.SetToolTip(this, tooltip);
        }

        private void ApplyThemeResources()
        {
            if (Application.Current.Resources.TryGetValue("SubtleFillColorSecondaryBrush", out object brush) && brush is Brush subtleFillColorSecondaryBrush)
                m_ThumbnailBorder.Background = subtleFillColorSecondaryBrush;
        }

        private void CreateMenu()
        {
            MenuFlyoutItem renameMenuItem = new() { Text = "Rename" };
            renameMenuItem.Click += (_, __) => BeginRename();
            MenuFlyoutItem deleteMenuItem = new() { Text = "Delete" };
            deleteMenuItem.Click += (_, __) => Delete();
            MenuFlyout menu = new();
            menu.Items.Add(renameMenuItem);
            menu.Items.Add(deleteMenuItem);
            FillMenu(ref menu);
            ContextFlyout = menu;
        }

        protected void SetThumbnailGlyph(string glyph)
        {
            DispatcherQueue.TryEnqueue(() =>
            {
                m_ThumbnailBorder.Child = new FontIcon()
                {
                    Glyph = glyph,
                    FontSize = 32
                };
            });
        }

        protected void SetThumbnailImage(ImageSource image)
        {
            DispatcherQueue.TryEnqueue(() =>
            {
                m_ThumbnailBorder.Child = new Image()
                {
                    Source = image,
                    Stretch = Stretch.Uniform //TODO Make the image fill the border while keeping its aspect ratio
                };
            });
        }

        private void OnItemDoubleTapped(object _, DoubleTappedRoutedEventArgs doubleTappedRoutedEventArgs)
        {
            if (doubleTappedRoutedEventArgs.OriginalSource is TextBlock textBlock && textBlock == m_ItemName)
                BeginRename();
            else
                OnDoubleTapped();
        }

        private bool IsNameValid(string oldName, string newName)
        {
            if (string.IsNullOrWhiteSpace(newName))
                return false;
            if (oldName == newName)
                return true;
            if (m_HierarchyView.ContainsItem(newName))
                return false;
            return IsNameValid(newName);
        }

        public void BeginRename()
        {
            if (m_IsRenaming)
                return;
            m_HierarchyView.NotifyRenameStarted(this);
            m_IsRenaming = true;
            m_RenameBox.Text = m_ItemName.Text;
            UpdateRenameValidity();
            m_ItemName.Visibility = Visibility.Collapsed;
            m_RenameBorder.Visibility = Visibility.Visible;
            DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Low, () =>
            {
                if (!m_IsRenaming)
                    return;
                m_RenameBox.Focus(FocusState.Programmatic);
                m_RenameBox.SelectAll();
            });
        }

        public bool ValidateRename()
        {
            if (!m_IsRenaming)
                return false;
            string oldName = m_ItemName.Text;
            string newName = m_RenameBox.Text.Trim();
            if (!IsNameValid(oldName, newName))
                return false;
            EndRename();
            if (newName != oldName)
            {
                m_ItemName.Text = newName;
                OnRename(newName);
            }
            return true;
        }

        public void EndRename()
        {
            if (m_IsRenaming)
            {
                m_IsRenaming = false;
                m_RenameBorder.Visibility = Visibility.Collapsed;
                m_ItemName.Visibility = Visibility.Visible;
                m_HierarchyView.NotifyRenameEnded(this);
            }
        }

        private void UpdateRenameValidity()
        {
            if (IsNameValid(m_ItemName.Text, m_RenameBox.Text.Trim()))
                m_RenameBorder.BorderBrush = new SolidColorBrush(Colors.Transparent);
            else
                m_RenameBorder.BorderBrush = new SolidColorBrush(Colors.IndianRed);
        }

        private void OnRenameKeyDown(object sender, KeyRoutedEventArgs e)
        {
            switch (e.Key)
            {
                case Windows.System.VirtualKey.Enter:
                    ValidateRename();
                    e.Handled = true;
                    break;
                case Windows.System.VirtualKey.Escape:
                    EndRename();
                    e.Handled = true;
                    break;
            }
        }

        protected void SetDropHighlight(bool highlighted)
        {
            m_ThumbnailBorder.BorderThickness = new Thickness(highlighted ? 2 : 0);
            m_ThumbnailBorder.BorderBrush = highlighted ? new SolidColorBrush(Colors.DodgerBlue) : null;
        }

        public void Delete() => OnDelete();

        protected abstract void FillMenu(ref MenuFlyout menu);
        protected abstract void OnDelete();
        protected abstract void OnDoubleTapped();
        protected abstract bool IsNameValid(string name);
        protected abstract void OnRename(string newName);
        public abstract bool TryMoveTo(HierarchyFolder target);
        public abstract bool TryCopyTo(HierarchyFolder target);
    }
}
