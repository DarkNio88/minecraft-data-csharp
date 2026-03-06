namespace MinecraftData
{
    public static class SupportsFeature
    {
        // Minimal placeholder: the JS lib exposes feature checks; replicate basic pattern.
        public static bool Has(string featureName)
        {
            if (string.IsNullOrEmpty(featureName)) return false;
            return featureName switch
            {
                "1.13" => true,
                _ => false
            };
        }
    }
}
