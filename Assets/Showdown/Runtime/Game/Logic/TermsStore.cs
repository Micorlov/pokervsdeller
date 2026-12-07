#nullable enable
namespace Showdown.Game
{
    /// <summary>Whether this device has tapped ACCEPT on the first-launch screen.</summary>
    public static class TermsStore
    {
        public static bool IsAccepted(IKeyValueStore storage) => storage.Get(StorageKeys.TermsAccepted) == "1";

        public static void Accept(IKeyValueStore storage) => storage.Set(StorageKeys.TermsAccepted, "1");
    }
}
