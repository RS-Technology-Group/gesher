using Gesher.Application.Ports;
using Gesher.Core.Enrollment;

namespace Gesher.TestSupport;

public sealed class FakeSessionMaterialFactory : ISessionMaterialFactory
{
    private readonly Queue<SessionCode> _codes = new();
    private readonly Queue<TemporaryAdapterName> _names = new();

    public void Enqueue(SessionCode code, TemporaryAdapterName name)
    {
        _codes.Enqueue(code);
        _names.Enqueue(name);
    }

    public SessionCode CreateSessionCode() => _codes.Dequeue();

    public TemporaryAdapterName CreateTemporaryAdapterName() => _names.Dequeue();
}
