using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using RemoteControl.Common.Exceptions;

namespace RemoteControl.Api.Validation
{
    public static class ModelValidator
    {
        public static void Validate(object instance)
        {
            if (instance == null)
            {
                throw new ValidationException("Request body is required.");
            }

            ValidationContext ctx = new ValidationContext(instance);
            List<System.ComponentModel.DataAnnotations.ValidationResult> results =
                new List<System.ComponentModel.DataAnnotations.ValidationResult>();

            bool ok = Validator.TryValidateObject(instance, ctx, results, validateAllProperties: true);
            if (ok) return;

            StringBuilder sb = new StringBuilder();
            foreach (var r in results.Where(r => !string.IsNullOrEmpty(r.ErrorMessage)))
            {
                if (sb.Length > 0) sb.Append("; ");
                sb.Append(r.ErrorMessage);
            }
            throw new ValidationException(sb.ToString());
        }
    }
}
