namespace Atlas.Template.Core.Enums
{
    /// <summary>
    /// A configured storage vendor. The vendor is chosen explicitly at coding
    /// time through <c>IStorageResolver.Get(vendor, visibility)</c>.
    /// <para>
    /// Vendors are configured under <c>Storage:Vendors</c>. The resolver also
    /// accepts a string vendor name, so a deployment can add another
    /// S3-compatible vendor without changing this enum.
    /// </para>
    /// </summary>
    public enum StorageVendor
    {
        Local,
        Backblaze,
        Idrive
    }
}
