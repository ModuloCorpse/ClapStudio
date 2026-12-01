using ClapStudio.Interface.Bundles;
using Microsoft.UI.Xaml;

namespace ClapStudio.Core.HierarchyBrowserModule
{
    public sealed class HierarchyViewModule(ProjectSession session) : AViewModule("18974e65-49d5-4ee2-81d5-2c99b64b0a14", "Hierarchy browser", "Display and manage project resources")
    {
        public override FrameworkElement CreateView() => new HierarchyView(session);
    }
}
