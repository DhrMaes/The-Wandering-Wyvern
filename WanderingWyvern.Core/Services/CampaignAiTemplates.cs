using System.Reflection;
using System.Text;

namespace DhrMaes.WanderingWyvern.Core.Services;

/// <summary>
/// Built-in AI skills, agents, and configuration templates embedded from <c>campaign-template/</c>
/// and synced to opened campaign folders.
/// </summary>
public static class CampaignAiTemplates
{
    private const string ResourcePrefix = "campaign-template/";

    public static readonly IReadOnlyDictionary<string, string> Files = LoadEmbeddedTemplates();

    private static IReadOnlyDictionary<string, string> LoadEmbeddedTemplates()
    {
        var assembly = typeof(CampaignAiTemplates).Assembly;
        var files = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var resourceName in assembly.GetManifestResourceNames())
        {
            if (!resourceName.StartsWith(ResourcePrefix, StringComparison.Ordinal))
                continue;

            var relativePath = resourceName[ResourcePrefix.Length..].Replace('\\', '/');
            using var stream = assembly.GetManifestResourceStream(resourceName)
                ?? throw new InvalidOperationException($"Missing embedded template resource: {resourceName}");
            using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
            files[relativePath] = reader.ReadToEnd();
        }

        return files;
    }

    /// <summary>
    /// Ensures all AI templates exist in the target campaign content store. Missing or modified templates are written.
    /// </summary>
    public static async Task<int> SyncAsync(ICampaignContentStore contentStore, CancellationToken cancellationToken = default)
    {
        var syncedCount = 0;
        foreach (var (relativePath, content) in Files)
        {
            var exists = await contentStore.ExistsAsync(relativePath, cancellationToken);
            if (!exists)
            {
                await contentStore.WriteTextAsync(relativePath, content, cancellationToken);
                syncedCount++;
            }
            else
            {
                var existing = await contentStore.ReadTextAsync(relativePath, cancellationToken);
                if (!string.Equals(existing, content, StringComparison.Ordinal))
                {
                    await contentStore.WriteTextAsync(relativePath, content, cancellationToken);
                    syncedCount++;
                }
            }
        }
        return syncedCount;
    }
}
