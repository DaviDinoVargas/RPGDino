using Nexus.Domain;

namespace Nexus.Application.Abstractions;

/// <summary>Arquivos de mídia da campanha guardados na pasta local do mestre.</summary>
public interface ICampaignFileStore
{
    /// <summary>Grava a capa e devolve o caminho relativo à pasta Campaigns.</summary>
    Task<string> SaveCoverAsync(CampaignId campaignId, byte[] content, string extension, CancellationToken cancellationToken = default);

    Stream? OpenRead(string relativePath);

    void CopyCampaignFiles(CampaignId source, CampaignId target);
}
