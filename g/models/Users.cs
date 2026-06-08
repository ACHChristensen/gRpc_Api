using System.ComponentModel.DataAnnotations;

namespace g.models
{
    public class User
    {
        [Key]
        public string IdUsers { get; set; }
        public string Username { get; set; }
    }
}