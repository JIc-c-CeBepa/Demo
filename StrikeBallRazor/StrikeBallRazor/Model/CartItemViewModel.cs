namespace StrikeBallRazor.Model
{
    public class CartItemViewModel
    {
        public string Article { get; set; }
        public int Amount { get; set; }

        public Good Good { get; set; }

        public decimal? ItemTotalPrice { get; set; }
    }
}
