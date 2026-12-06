using Nexus.Application.Abstractions;
using Nexus.Domain;

namespace Nexus.Infrastructure.Storage;

/// <summary>Arquivos em Campaigns/{id}/. Os caminhos gravados no banco são relativos a Campaigns.</summary>
internal sealed class CampaignFileStore(NexusPaths paths) : ICampaignFileStore
{
    public async Task<string> SaveCoverAsync(CampaignId campaignId, byte[] content, string extension, CancellationToken cancellationToken = default)
    {
        var folder = Path.Combine(paths.Campaigns, campaignId.ToString());
        Directory.CreateDirectory(folder);
        foreach (var old in Directory.EnumerateFiles(folder, "capa.*"))
        {
            File.Delete(old);
        }

        var relative = Path.Combine(campaignId.ToString(), "capa" + extension);
        var target = NexusPaths.SafeCombine(paths.Campaigns, relative);
        var temp = target + ".tmp";
        await File.WriteAllBytesAsync(temp, content, cancellationToken);
        File.Move(temp, target, overwrite: true);
        return relative.Replace('\\', '/');
    }

    public Stream? OpenRead(string relativePath)
    {
        var full = NexusPaths.SafeCombine(paths.Campaigns, relativePath);
        return File.Exists(full) ? File.OpenRead(full) : null;
    }

    public void CopyCampaignFiles(CampaignId source, CampaignId target)
    {
        var from = Path.Combine(paths.Campaigns, source.ToString());
        if (!Directory.Exists(from))
        {
            return;
        }

        var to = Path.Combine(paths.Campaigns, target.ToString());
        foreach (var file in Directory.EnumerateFiles(from, "*", SearchOption.AllDirectories))
        {
            var destination = Path.Combine(to, Path.GetRelativePath(from, file));
            Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
            File.Copy(file, destination, overwrite: true);
        }
    }
}
