using GoogleReportBuy.Models;

namespace GoogleReportBuy.Services
{
    public class ProductService
    {
        // 商品資料（使用 Google 雲端圖片連結）
        // 圖片連結格式：https://drive.google.com/uc?export=view&id=檔案ID
        private readonly List<Product> _products = new()
        {
            new Product
            {
                Id = 1,
                Name = "日本限定餅乾禮盒",
                Description = "日本東京限定版，精美包裝，送禮自用兩相宜",
                Price = 580,
                ImageUrl = "https://drive.google.com/uc?export=view&id=YOUR_FILE_ID_1",
                Category = "零食",
                IsAvailable = true
            },
            new Product
            {
                Id = 2,
                Name = "韓國面膜組合包",
                Description = "韓國熱銷面膜，保濕美白一次滿足，10片裝",
                Price = 450,
                ImageUrl = "https://drive.google.com/uc?export=view&id=YOUR_FILE_ID_2",
                Category = "美妝",
                IsAvailable = true
            },
            new Product
            {
                Id = 3,
                Name = "美國維他命軟糖",
                Description = "美國原裝進口，兒童成人皆適用，60顆裝",
                Price = 680,
                ImageUrl = "https://drive.google.com/uc?export=view&id=YOUR_FILE_ID_3",
                Category = "保健",
                IsAvailable = true
            },
            new Product
            {
                Id = 4,
                Name = "法國香水小樣組",
                Description = "法國知名品牌香水小樣，5ml x 5瓶",
                Price = 1200,
                ImageUrl = "https://drive.google.com/uc?export=view&id=YOUR_FILE_ID_4",
                Category = "美妝",
                IsAvailable = true
            },
            new Product
            {
                Id = 5,
                Name = "泰國乳膠枕",
                Description = "100%天然乳膠，護頸設計，附枕套",
                Price = 1580,
                ImageUrl = "https://drive.google.com/uc?export=view&id=YOUR_FILE_ID_5",
                Category = "生活",
                IsAvailable = false
            },
            new Product
            {
                Id = 6,
                Name = "澳洲綿羊油護手霜",
                Description = "澳洲製造，天然配方，75ml",
                Price = 320,
                ImageUrl = "https://drive.google.com/uc?export=view&id=YOUR_FILE_ID_6",
                Category = "美妝",
                IsAvailable = true
            }
        };

        public List<Product> GetAllProducts()
        {
            return _products;
        }

        public List<Product> GetAvailableProducts()
        {
            return _products.Where(p => p.IsAvailable).ToList();
        }

        public Product? GetProductById(int id)
        {
            return _products.FirstOrDefault(p => p.Id == id);
        }

        public List<Product> GetProductsByCategory(string category)
        {
            return _products.Where(p => p.Category == category && p.IsAvailable).ToList();
        }

        public List<string> GetCategories()
        {
            return _products.Select(p => p.Category).Distinct().ToList();
        }
    }
}