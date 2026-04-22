using RemoteControl.DataAccess.Config;

namespace RemoteControl.DataAccess
{
    public interface IConfigurationProvider
    {
        RemoteControlSettings Current { get; }
        void Reload();
    }
}
