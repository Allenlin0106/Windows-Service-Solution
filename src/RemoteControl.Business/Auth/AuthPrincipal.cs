using System;

namespace RemoteControl.Business.Auth
{
    public class AuthPrincipal
    {
        public int UserId { get; set; }
        public string UserName { get; set; }
        public string DisplayName { get; set; }
        public DateTime AuthenticatedAtUtc { get; set; }

        public bool IsAuthenticated
        {
            get { return UserId > 0; }
        }
    }
}
