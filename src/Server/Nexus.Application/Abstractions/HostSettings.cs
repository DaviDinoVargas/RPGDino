namespace Nexus.Application.Abstractions;

/// <summary>Configurações da instalação do mestre, gravadas em Settings/host.json.</summary>
public sealed record HostSettings
{
    public const int DefaultPort = 47110;

    /// <summary>Porta HTTP do servidor local.</summary>
    public int Port { get; init; } = DefaultPort;

    /// <summary>
    /// Quando verdadeiro, o servidor aceita conexões de outros computadores da rede.
    /// Desligado por padrão: o mestre libera a rede quando for receber jogadores.
    /// </summary>
    public bool ListenOnLan { get; init; }

    /// <summary>Endereço público opcional (IP ou domínio) para conexão direta pela internet.</summary>
    public string? PublicAddress { get; init; }

    /// <summary>Idioma padrão da interface (pt-BR ou en).</summary>
    public string Language { get; init; } = "pt-BR";

    /// <summary>Nome exibido do produto, configurável pela identidade visual.</summary>
    public string ProductName { get; init; } = "Nexus Tabletop";
}

public interface IHostSettingsStore
{
    HostSettings Current { get; }

    Task SaveAsync(HostSettings settings, CancellationToken cancellationToken = default);
}
