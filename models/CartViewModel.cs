
namespace CartService.models
{
    
        public class CartItem
        {
            public int ProduitId { get; set; }
            public string? Nom { get; set; }
            public float Prix { get; set; }
            public int Quantite { get; set; }
            public float SousTotal => Prix * Quantite;
        }

        public class CartViewModel
        {
            public List<CartItem> Items { get; set; } = new List<CartItem>();
            public float Total => Items.Sum(i => i.SousTotal);

        public DateTime LastUpdated { get; internal set; }
    }
    

}
