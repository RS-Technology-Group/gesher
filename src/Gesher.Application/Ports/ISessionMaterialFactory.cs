using Gesher.Core.Enrollment;

namespace Gesher.Application.Ports;

public interface ISessionMaterialFactory
{
    SessionCode CreateSessionCode();

    TemporaryAdapterName CreateTemporaryAdapterName();
}
