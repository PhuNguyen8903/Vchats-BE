namespace Vchats_BE.Models
{
    public class Permissions
    {
        public int Id { get; set; }
        public string Permissionname { get; set; } 

        public List<Rolepermission>? RolePermissions { get; set; }
    }
}
