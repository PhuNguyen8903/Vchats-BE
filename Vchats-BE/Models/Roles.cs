namespace Vchats_BE.Models
{
    public class Roles
    {
        public int RoleId { get; set; }
        public string Rolename { get; set; }

        public List<User>? Users { get; set; }
        public List<Rolepermission>? RolePermissions { get; set; }
    }
}
