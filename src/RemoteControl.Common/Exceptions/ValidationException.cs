namespace RemoteControl.Common.Exceptions
{
    public class ValidationException : BusinessException
    {
        public ValidationException(string message)
            : base(ErrorCode.ValidationFailed, message)
        {
        }
    }
}
