using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace StrikeBallRazor.Model
{
    [Table("cartItems")]
    public class CartItemcs
    {
        [Key]
        public int idcarts { get; set; }

        public int userId { get; set; }

        public string Article { get; set; }

        public int Amount { get; set; }
    }
}
