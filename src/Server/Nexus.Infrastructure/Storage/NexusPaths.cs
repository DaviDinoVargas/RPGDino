namespace Nexus.Infrastructure.Storage;

/// <summary>
/// Estrutura de pastas local do mestre. Todos os dados da campanha permanecem neste diretório.
/// </summary>
public sealed class NexusPaths
{
    public const string EnvironmentVariable = "NEXUS_DATA_DIR";

    private static readonly string[] Folders =
    [
        "Campaigns", "Maps", "Characters", "Creatures", "Systems",
        "Assets", "Sessions", "Backups", "Logs", "Settings",
    ];

    public NexusPaths(string root)
    {
        Root = Path.GetFullPath(root);
    }

    public string Root { get; }

    public string Database => Path.Combine(Root, "nexus.db");

    public string Campaigns => Path.Combine(Root, "Campaigns");

    public string Assets => Path.Combine(Root, "Assets");

    public string Backups => Path.Combine(Root, "Backups");

    public string Logs => Path.Combine(Root, "Logs");

    public string Settings => Path.Combine(Root, "Settings");

    /// <summary>Resolve o diretório: configuração explícita, variável de ambiente ou pasta do usuário.</summary>
    public static NexusPaths Resolve(string? configured)
    {
        var root = configured;
        if (string.IsNullOrWhiteSpace(root))
        {
            root = Environment.GetEnvironmentVariable(EnvironmentVariable);
        }

        if (string.IsNullOrWhiteSpace(root))
        {
            root = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "NexusTabletop");
        }

        return new NexusPaths(root);
    }

    public void EnsureCreated()
    {
        Directory.CreateDirectory(Root);
        foreach (var folder in Folders)
        {
            Directory.CreateDirectory(Path.Combine(Root, folder));
        }
    }

    /// <summary>
    /// Combina um caminho relativo garantindo que o resultado continue dentro da pasta base
    /// (proteção contra path traversal).
    /// </summary>
    public static string SafeCombine(string baseDirectory, string relativePath)
    {
        var basePath = Path.GetFullPath(baseDirectory);
        var combined = Path.GetFullPath(Path.Combine(basePath, relativePath));
        var prefix = basePath.EndsWith(Path.DirectorySeparatorChar) ? basePath : basePath + Path.DirectorySeparatorChar;
        if (!combined.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            throw new UnauthorizedAccessException("Caminho fora da pasta permitida.");
        }

        return combined;
    }
}
