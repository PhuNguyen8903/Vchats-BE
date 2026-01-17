namespace Vchats_BE.ViewModels
{
    public class RoleViewModel
    {
        public class RoleDto
        {
            public int RoleId { get; set; }
            public string Rolename { get; set; }
        }
        public class CreateDto
        {
            public string Rolename { get; set; }
        }
        public class UpdateDto
        {
            public string Rolename { get; set; }
        }
    }
}
