namespace Mogul.Editor.Buildings
{
    /// <summary>Batch entry point: rebuild the apartment prefabs and atlas, then the gallery and its screenshots.</summary>
    public static class ApartmentRebuild
    {
        public static void All()
        {
            ApartmentPrefabBuilder.BuildAll();
            ApartmentGallery.BuildAndCapture();
        }
    }
}
