namespace RemoteControl.Common.Exceptions
{
    public class ForbiddenException : BusinessException
    {
        public ForbiddenException(string message)
            : base(ErrorCode.Forbidden, message)
        {
        }
    }
}
