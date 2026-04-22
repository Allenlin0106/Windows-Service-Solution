namespace RemoteControl.Common.Exceptions
{
    public class NotFoundException : BusinessException
    {
        public NotFoundException(string message)
            : base(ErrorCode.NotFound, message)
        {
        }
    }
}
