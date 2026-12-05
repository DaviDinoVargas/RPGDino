using Nexus.Application.Abstractions;

namespace Nexus.Api.Hosting;

internal sealed record ServerRuntime(int Port, bool ListeningOnLan) : IServerRuntime;
