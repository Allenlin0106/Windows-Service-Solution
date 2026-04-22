using System;

namespace RemoteControl.Common.Exceptions
{
    public class BusinessException : Exception
    {
        public ErrorCode ErrorCode { get; private set; }

        public BusinessException(ErrorCode errorCode, string message)
            : base(message)
        {
            ErrorCode = errorCode;
        }

        public BusinessException(ErrorCode errorCode, string message, Exception inner)
            : base(message, inner)
        {
            ErrorCode = errorCode;
        }
    }
}
