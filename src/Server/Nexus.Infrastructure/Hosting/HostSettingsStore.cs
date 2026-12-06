using System.Text.Json;
using Nexus.Application.Abstractions;
using Nexus.Infrastructure.Storage;

namespace Nexus.Infrastructure.Hosting;

/// <summary>Lê e grava Settings/host.json de forma atômica (arquivo temporário + substituição).</summary>
public sealed class HostSettingsStore : IHostSettingsStore, IDisposable
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { WriteIndented = true };
    private readonly string _file;
    private readonly SemaphoreSlim _lock = new(1, 1);

    public HostSettingsStore(NexusPaths paths)
    {
        _file = Path.Combine(paths.Settings, "host.json");
        Current = Load(_file);
    }

    public HostSettings Current { get; private set; }

    public static HostSettings Load(string file)
    {
        if (!File.Exists(file))
        {
            return new HostSettings();
        }

        try
        {
            return JsonSerializer.Deserialize<HostSettings>(File.ReadAllText(file), Json) ?? new HostSettings();
        }
        catch (JsonException)
        {
            // Arquivo corrompido: preserva uma cópia e volta aos padrões.
            File.Copy(file, file + ".corrompido", overwrite: true);
            return new HostSettings();
        }
    }

    public async Task SaveAsync(HostSettings settings, CancellationToken cancellationToken = default)
    {
        await _lock.WaitAsync(cancellationToken);
        try
        {
            var temp = _file + ".tmp";
            await File.WriteAllTextAsync(temp, JsonSerializer.Serialize(settings, Json), cancellationToken);
            File.Move(temp, _file, overwrite: true);
            Current = settings;
        }
        finally
        {
            _lock.Release();
        }
    }

    public void Dispose() => _lock.Dispose();
}
