namespace RemoteControl.Common.Exceptions
{
    public class UnauthorizedException : BusinessException
    {
        public UnauthorizedException(string message)
            : base(ErrorCode.Unauthorized, message)
        {
        }
    }
}
