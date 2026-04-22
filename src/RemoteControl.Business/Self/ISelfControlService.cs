using RemoteControl.Common.Dtos;

namespace RemoteControl.Business.Self
{
    public interface ISelfControlService
    {
        SelfStatus GetStatus();
        void ReloadConfiguration();
    }
}
