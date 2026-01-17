using System.Data;
using System.Security;

namespace Vchats_BE.Models
{
    public class Rolepermission
    {

        public int Id { get; set; }

        public int? RoleId { get; set; }
        public int? PermissionId { get; set; }

        public Roles? Role { get; set; }
        public Permissions? Permission { get; set; }
    }
}
