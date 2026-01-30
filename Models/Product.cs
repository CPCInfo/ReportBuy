namespace GoogleReportBuy.Models
{
    public class Product
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public string ImageUrl { get; set; } = string.Empty;  // Google 雲端圖片連結
        public string Category { get; set; } = string.Empty;
        public bool IsAvailable { get; set; } = true;
    }
}
