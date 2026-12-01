namespace ClapStudio.Interface.Bundles
{
    public class AModule(string name, string description) : HierarchyItem(new(name, description, DateTime.Now, HierarchyItemMetadata.EItemType.Other)) { }
}
