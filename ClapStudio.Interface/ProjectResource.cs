namespace ClapStudio.Interface
{
    public class ProjectResource : HierarchyItem
    {
        private static readonly string[] ms_VideoExtensions = [".mp4", ".mov", ".mkv", ".avi", ".webm", ".wmv", ".m4v"];
        private static readonly string[] ms_AudioExtensions = [".mp3", ".wav", ".flac", ".aac", ".ogg", ".m4a"];
        private static readonly string[] ms_ImageExtensions = [".png", ".jpg", ".jpeg", ".bmp", ".gif", ".webp", ".tif", ".tiff"];

        private static HierarchyItemMetadata GetFileMetadata(string path)
        {

            HierarchyItemMetadata.EItemType itemType = HierarchyItemMetadata.EItemType.Other;
            string extension = System.IO.Path.GetExtension(path).ToLowerInvariant();
            if (Array.Exists(ms_VideoExtensions, ext => ext == extension))
                itemType = HierarchyItemMetadata.EItemType.Video;
            else if (Array.Exists(ms_AudioExtensions, ext => ext == extension))
                itemType = HierarchyItemMetadata.EItemType.Audio;
            else if (Array.Exists(ms_ImageExtensions, ext => ext == extension))
                itemType = HierarchyItemMetadata.EItemType.Image;

            DateTime creationDate = DateTime.Now;
            try
            {
                FileInfo fileInfo = new(path);
                creationDate = fileInfo.CreationTime;
            } catch { }

            return new(System.IO.Path.GetFileNameWithoutExtension(path), path, creationDate, itemType);
        }

        private readonly string m_Path;

        public string Path => m_Path;

        public ProjectResource(string path) : base(GetFileMetadata(path)) => m_Path = path;
        public ProjectResource(HierarchyItemMetadata metadata, string path) : base(metadata) => m_Path = path;

        public override HierarchyItem? Duplicate() => new ProjectResource(Metadata.Duplicate(), m_Path);
    }
}
